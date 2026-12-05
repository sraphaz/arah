import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/geo/geo_location_provider.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/theme/handoff_paint.dart';
import '../../../../core/widgets/arah_material_symbol.dart';
import '../../../../core/widgets/arah_scaffold.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../data/models/onboarding_models.dart';
import '../providers/onboarding_providers.dart';
import '../widgets/onboarding_body.dart';

/// Onboarding: localização → mapa + territórios próximos → seleção → Continuar → /home.
///
/// Exibida apenas após login/cadastro quando **não há preferência de território salva**.
/// Se já houvesse território selecionado, o app iria direto para o feed (sem pedir email, senha ou seleção).
/// O usuário **só se torna visitante** do território ao tocar em "Continuar" nesta tela (complete onboarding).
/// Por enquanto exibe apenas a lista de territórios próximos (suggested-territories).
class OnboardingScreen extends ConsumerStatefulWidget {
  const OnboardingScreen({super.key});

  @override
  ConsumerState<OnboardingScreen> createState() => _OnboardingScreenState();
}

class _OnboardingScreenState extends ConsumerState<OnboardingScreen> {
  bool _completing = false;
  bool _locationRequested = false;
  bool _requestingLocation = false;

  /// Território escolhido na lista; null = usar o mais próximo. Só altera mapa e botão Continuar; não completa onboarding.
  String? _selectedTerritoryId;

  /// Território cadastrado/proposto localmente (IBGE ou desenho Pending) — pode não aparecer em suggested-territories.
  TerritorySuggestion? _provisionedTerritory;

  @override
  void initState() {
    super.initState();
    _requestLocationOnce();
  }

  Future<void> _requestLocationOnce() async {
    if (_locationRequested) return;
    _locationRequested = true;
    await ref.read(geoLocationStateProvider.notifier).fetch();
    if (mounted) setState(() {});
  }

  Future<void> _requestLocationAndRefresh() async {
    if (_requestingLocation) return;
    setState(() => _requestingLocation = true);
    try {
      await ref.read(geoLocationStateProvider.notifier).fetch();
    } finally {
      if (mounted) setState(() => _requestingLocation = false);
    }
    if (!mounted) return;
    // Forçar rebuild para o ícone/estado de localização atualizar logo após a permissão (evita ter de clicar de novo).
    setState(() {});
  }

  Future<void> _completeWithId(String territoryId) async {
    if (_completing) return;
    setState(() => _completing = true);
    try {
      final repo = ref.read(onboardingRepositoryProvider);
      await repo.completeOnboarding(territoryId);
      if (!mounted) return;
      await ref
          .read(selectedTerritoryIdProvider.notifier)
          .setTerritoryId(territoryId);
      if (!mounted) return;
      context.go('/home');
    } on ApiException catch (e) {
      if (mounted) showErrorSnackBar(context, e.userMessage);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e.toString());
    } finally {
      if (mounted) setState(() => _completing = false);
    }
  }

  Future<void> _completeWith(TerritorySuggestion territory) async {
    await _completeWithId(territory.id);
  }

  /// Volta para a tela de login/cadastro (faz logout). O router observa authStateProvider;
  /// ao ficar sem token, o redirect envia para /login. Não chamar context.go para não
  /// disputar com o redirect (que poderia ainda ver token antigo).
  Future<void> _goBackToLogin(BuildContext context) async {
    try {
      await ref.read(selectedTerritoryIdProvider.notifier).setTerritoryId(null);
    } catch (_) {
      // A escolha de território é só preferência local: falhar aqui não impede sair da conta.
    }
    try {
      await ref.read(authStateProvider.notifier).logout();
    } catch (e) {
      // Sem limpar as credenciais, não finge que saiu: avisa e deixa tentar de novo.
      if (context.mounted) showErrorSnackBar(context, e.toString());
      return;
    }
    // Navega na próxima frame para o estado de auth já estar atualizado no router.
    if (!context.mounted) return;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!context.mounted) return;
      context.go('/login');
    });
  }

  @override
  Widget build(BuildContext context) {
    final geo = ref.watch(geoLocationStateProvider);
    final hasGeo = geo != null;
    final l10n = AppLocalizations.of(context)!;
    final suggestedAsync = hasGeo
        ? ref.watch(suggestedTerritoriesProvider(
            (lat: geo.latitude, lng: geo.longitude)))
        : const AsyncValue<List<TerritorySuggestion>>.data([]);
    final nearestSuggestion = suggestedAsync.valueOrNull?.isNotEmpty == true
        ? suggestedAsync.valueOrNull!.first
        : null;
    // Seleção inicial: mostrar o mais próximo como selecionado (mapa + destaque na lista)
    if (_selectedTerritoryId == null && nearestSuggestion != null) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted && _selectedTerritoryId == null) {
          setState(() => _selectedTerritoryId = nearestSuggestion.id);
        }
      });
    }

    return ArahScaffold(
      showWatermark: false,
      body: DecoratedBox(
        decoration: const BoxDecoration(
          color: AppDesignTokens.surface,
          gradient: handoffDeviceBackground,
        ),
        child: SafeArea(
          bottom: false,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              // Header "back" do handoff: padding 6/16/14, gap 12. O botão tem
              // 44px de alvo (40 visíveis): padding e gap perdem 2px.
              Padding(
                padding: const EdgeInsets.fromLTRB(14, 4, 16, 12),
                child: Row(
                  children: [
                    Tooltip(
                      message: l10n.back,
                      child: InkWell(
                        onTap: () => _goBackToLogin(context),
                        borderRadius: BorderRadius.circular(14),
                        child: SizedBox.square(
                          dimension: 44,
                          child: Center(
                            child: Container(
                          width: 40,
                          height: 40,
                          decoration: BoxDecoration(
                            borderRadius: BorderRadius.circular(12),
                            border: Border.all(color: ArahColors.line),
                          ),
                          alignment: Alignment.center,
                          child: const ArahMaterialSymbol(
                            'arrow_back',
                            size: 22,
                            color: AppDesignTokens.onSurface,
                          ),
                        ),
                          ),
                        ),
                      ),
                    ),
                    const SizedBox(width: 10),
                    Expanded(
                      child: Text(
                        l10n.onboardingHeaderTitle,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: ArahType.displayLg,
                      ),
                    ),
                  ],
                ),
              ),
              Expanded(
                child: OnboardingBody(
                  latitude: geo?.latitude,
                  longitude: geo?.longitude,
                  suggestedAsync: suggestedAsync,
                  nearestSuggestion: nearestSuggestion,
                  selectedTerritoryId: _selectedTerritoryId,
                  provisionedTerritory: _provisionedTerritory,
                  completing: _completing,
                  requestingLocation: _requestingLocation,
                  onRequestLocation: _requestLocationAndRefresh,
                  onCompleteWith: _completeWith,
                  onSelectTerritory: (t) =>
                      setState(() => _selectedTerritoryId = t.id),
                  onTerritoryProvisioned: (t) => setState(() {
                    _provisionedTerritory = t;
                    _selectedTerritoryId = t.id;
                  }),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
