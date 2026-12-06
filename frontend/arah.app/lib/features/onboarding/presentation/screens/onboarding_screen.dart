import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/geo/geo_location_provider.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../data/models/onboarding_models.dart';
import '../providers/onboarding_providers.dart';

enum _EntryStage { locating, welcome, entering, search }

/// Entrada no território (F14-entrada-por-bairro), logo depois do login quando não há território salvo.
///
/// A pessoa não escolhe numa lista: o app pega a localização e entra direto no território do bairro
/// onde ela está (que passa a existir na hora se ainda não existe, sem aprovação). Se ninguém mais
/// está ali, mostra isso antes de entrar: ela é a primeira pessoa e ninguém se cadastrou como morador.
/// Sem localização (negada ou falhou), busca o bairro ou a cidade pelo nome. Nada trava o feed.
class OnboardingScreen extends ConsumerStatefulWidget {
  const OnboardingScreen({super.key});

  @override
  ConsumerState<OnboardingScreen> createState() => _OnboardingScreenState();
}

class _OnboardingScreenState extends ConsumerState<OnboardingScreen> {
  _EntryStage _stage = _EntryStage.locating;
  TerritoryLocation? _location;
  String? _enteringName;

  /// A busca veio porque a localização não deu (muda o texto de abertura).
  bool _noLocation = false;

  /// Um resultado da busca está sendo aberto: outros toques esperam (evita entrar em dois lugares).
  bool _busy = false;

  final _searchController = TextEditingController();
  Timer? _debounce;
  String _query = '';

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => _locate());
  }

  @override
  void dispose() {
    _debounce?.cancel();
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _locate() async {
    setState(() {
      _stage = _EntryStage.locating;
      _noLocation = false;
    });
    final position = await ref.read(geoLocationStateProvider.notifier).fetch();
    if (!mounted) return;
    if (position == null) {
      setState(() {
        _stage = _EntryStage.search;
        _noLocation = true;
      });
      return;
    }
    try {
      final location = await ref
          .read(onboardingRepositoryProvider)
          .locate(latitude: position.latitude, longitude: position.longitude);
      if (!mounted) return;
      if (location.territoryId.isEmpty) throw ApiException('Resposta inválida');
      if (location.isFirstPerson) {
        // Reflete o que acontece: ela é a primeira pessoa ali. Mostra antes de entrar.
        setState(() {
          _location = location;
          _stage = _EntryStage.welcome;
        });
        return;
      }
      await _enter(location.territoryId, location.name);
    } catch (_) {
      // Sem território para o ponto (ou falha de rede): a busca pelo nome resolve.
      if (!mounted) return;
      setState(() {
        _stage = _EntryStage.search;
        _noLocation = true;
      });
    }
  }

  Future<void> _enter(String territoryId, String name) async {
    final previous = _stage;
    setState(() {
      _stage = _EntryStage.entering;
      _enteringName = name;
    });
    try {
      await ref.read(onboardingRepositoryProvider).completeOnboarding(territoryId);
      if (!mounted) return;
      await ref.read(selectedTerritoryIdProvider.notifier).setTerritoryId(territoryId);
      if (!mounted) return;
      context.go('/home');
    } catch (e) {
      if (!mounted) return;
      final l10n = AppLocalizations.of(context)!;
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.entryError);
      setState(() => _stage = previous == _EntryStage.welcome ? _EntryStage.welcome : _EntryStage.search);
    }
  }

  Future<void> _enterPlace(TerritoryPlace place) async {
    if (_busy) return;
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      final id = await ref.read(onboardingRepositoryProvider).territoryIdFor(place);
      if (!mounted) return;
      await _enter(id, place.name);
    } catch (e) {
      if (!mounted) return;
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.entryError);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  void _onSearchChanged(String value) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 350), () {
      if (mounted) setState(() => _query = value.trim());
    });
  }

  /// Volta para o login (sai da conta). O router manda para /login quando o token some.
  Future<void> _backToLogin() async {
    try {
      await ref.read(selectedTerritoryIdProvider.notifier).setTerritoryId(null);
    } catch (_) {
      // A escolha de território é só preferência local: falhar aqui não impede sair.
    }
    try {
      await ref.read(authStateProvider.notifier).logout();
    } catch (_) {
      if (mounted) showErrorSnackBar(context, AppLocalizations.of(context)!.entryError);
      return;
    }
    if (!mounted) return;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) context.go('/login');
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) _backToLogin();
      },
      child: ArahScaffold(
        showWatermark: false,
        body: SafeArea(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (_stage == _EntryStage.search || _stage == _EntryStage.welcome)
                Padding(
                  padding: const EdgeInsets.fromLTRB(ArahSpace.sm, ArahSpace.xs, ArahSpace.sm, 0),
                  child: Align(
                    alignment: Alignment.centerLeft,
                    // Sair da conta e voltar ao login (trocar de conta, por exemplo).
                    child: ArahIconButton(
                      key: const ValueKey('entry-back'),
                      symbol: 'arrow_back',
                      tooltip: l10n.back,
                      onPressed: _backToLogin,
                    ),
                  ),
                ),
              Expanded(
                child: switch (_stage) {
            _EntryStage.locating => _Status(text: l10n.entryLocating),
            _EntryStage.entering => _Status(text: l10n.entryEntering(_enteringName ?? '')),
            _EntryStage.welcome => _Welcome(
                location: _location!,
                onEnter: () => _enter(_location!.territoryId, _location!.name),
                onSearch: () => setState(() {
                  _stage = _EntryStage.search;
                  _noLocation = false;
                }),
              ),
            _EntryStage.search => _buildSearch(context, l10n),
                },
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildSearch(BuildContext context, AppLocalizations l10n) {
    final results = _query.length >= 2 ? ref.watch(placesSearchProvider(_query)) : null;
    return ListView(
      padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
      children: [
        Text(l10n.entrySearchTitle, style: context.type.displayLg),
        const SizedBox(height: ArahSpace.sm),
        Text(_noLocation ? l10n.entrySearchLeadNoLocation : l10n.entrySearchLead, style: context.type.bodyLg),
        const SizedBox(height: ArahSpace.lg),
        TextField(
          key: const ValueKey('entry-search'),
          controller: _searchController,
          autofocus: true,
          onChanged: _onSearchChanged,
          textInputAction: TextInputAction.search,
          decoration: InputDecoration(
            hintText: l10n.entrySearchHint,
            prefixIcon: const Icon(Icons.search),
            border: const OutlineInputBorder(),
          ),
        ),
        const SizedBox(height: ArahSpace.md),
        if (results != null)
          results.when(
            loading: () => const Padding(
              padding: EdgeInsets.all(ArahSpace.lg),
              child: Center(child: ArahLoadingIndicator()),
            ),
            error: (_, __) => Padding(
              padding: const EdgeInsets.symmetric(vertical: ArahSpace.md),
              child: Text(l10n.entryError, style: context.type.bodyLg),
            ),
            data: (places) => places.isEmpty
                ? Padding(
                    padding: const EdgeInsets.symmetric(vertical: ArahSpace.md),
                    child: Text(l10n.entrySearchEmpty, style: context.type.bodyLg),
                  )
                : Column(
                    children: [
                      for (final place in places)
                        Padding(
                          padding: const EdgeInsets.only(bottom: ArahSpace.sm),
                          child: ArahListItem(
                            key: ValueKey('place-${place.territoryId ?? 'ibge-${place.ibgeCode}'}'),
                            leading: ArahIconTile(
                              symbol: place.isNeighborhood ? 'home' : 'map',
                              tone: place.existsOnArah ? ArahTone.canopy : ArahTone.neutral,
                              size: 38,
                            ),
                            title: place.name,
                            subtitle: _placeSubtitle(l10n, place),
                            trailing: const ArahChevron(),
                            onTap: _busy ? null : () => _enterPlace(place),
                          ),
                        ),
                    ],
                  ),
          ),
        const SizedBox(height: ArahSpace.lg),
        ArahButton(
          label: l10n.entryUseLocation,
          symbol: 'my_location',
          variant: ArahButtonVariant.secondary,
          onPressed: _locate,
        ),
      ],
    );
  }

  String _placeSubtitle(AppLocalizations l10n, TerritoryPlace place) {
    if (!place.existsOnArah) {
      return '${place.state ?? ''} · ${l10n.entryNewPlace}';
    }
    final where = [place.city, place.state].where((s) => s != null && s.isNotEmpty).join(' · ');
    return place.isNeighborhood ? l10n.entryNeighborhoodOf(where) : '${l10n.entryCity} · $where';
  }
}

class _Status extends StatelessWidget {
  const _Status({required this.text});

  final String text;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          const ArahLoadingIndicator(),
          const SizedBox(height: ArahSpace.md),
          Text(text, key: const ValueKey('entry-status'), style: context.type.bodyLg, textAlign: TextAlign.center),
        ],
      ),
    );
  }
}

class _Welcome extends StatelessWidget {
  const _Welcome({required this.location, required this.onEnter, required this.onSearch});

  final TerritoryLocation location;
  final VoidCallback onEnter;
  final VoidCallback onSearch;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final where = [location.city, location.state].where((s) => s.isNotEmpty).join(' · ');
    return ListView(
      padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.xl, ArahSpace.page, ArahSpace.xl),
      children: [
        const Align(
          alignment: Alignment.centerLeft,
          child: ArahIconTile(symbol: 'explore', tone: ArahTone.canopy, size: 56),
        ),
        const SizedBox(height: ArahSpace.lg),
        Text(l10n.entryFirstTitle(location.name), key: const ValueKey('entry-first'), style: context.type.displayLg),
        if (where.isNotEmpty) ...[
          const SizedBox(height: ArahSpace.xs),
          Text(location.isNeighborhood ? l10n.entryNeighborhoodOf(where) : where, style: context.type.caption),
        ],
        const SizedBox(height: ArahSpace.md),
        Text(l10n.entryFirstBody, style: context.type.bodyLg),
        const SizedBox(height: ArahSpace.xl),
        ArahButton(
          label: l10n.entryEnterButton(location.name),
          expand: true,
          onPressed: onEnter,
        ),
        const SizedBox(height: ArahSpace.sm),
        ArahButton(
          label: l10n.entryNotHere,
          variant: ArahButtonVariant.text,
          expand: true,
          onPressed: onSearch,
        ),
      ],
    );
  }
}
