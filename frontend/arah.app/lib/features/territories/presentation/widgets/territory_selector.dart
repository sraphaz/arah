import 'dart:async';
import 'package:intl/intl.dart';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/geo/geo_location_provider.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/widgets/arah_material_symbol.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/shimmer_skeleton.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../onboarding/data/models/onboarding_models.dart';
import '../../../onboarding/presentation/providers/onboarding_providers.dart';
import '../providers/territories_list_provider.dart';

class TerritorySelector extends ConsumerStatefulWidget {
  const TerritorySelector({super.key, this.onSelected, this.embedded = false});
  final VoidCallback? onSelected;

  /// Dentro de outra lista (Explorar): sem rolagem própria nem margem lateral.
  final bool embedded;

  @override
  ConsumerState<TerritorySelector> createState() => _TerritorySelectorState();
}

class _TerritorySelectorState extends ConsumerState<TerritorySelector> {
  final _searchController = TextEditingController();
  Timer? _debounce;
  String _query = '';

  /// Resultados da busca pela chave do item (cidade do IBGE ainda sem território: "ibge:<código>").
  Map<String, TerritoryPlace> _places = const {};

  static String _placeKey(TerritoryPlace p) =>
      p.existsOnArah ? p.territoryId! : 'ibge:${p.ibgeCode ?? p.name}';

  /// Id do território do item; cidade nova passa a existir agora (sem aprovação).
  Future<String> _territoryIdFor(TerritoryItem t) async {
    final place = _places[t.id];
    if (place == null || place.existsOnArah) return t.id;
    return ref.read(onboardingRepositoryProvider).territoryIdFor(place);
  }

  @override
  void dispose() {
    _debounce?.cancel();
    _searchController.dispose();
    super.dispose();
  }

  void _onSearchChanged(String value) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 400), () {
      if (mounted) setState(() => _query = value.trim());
    });
  }

  void _clearSearch() {
    _debounce?.cancel();
    _searchController.clear();
    setState(() => _query = '');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final isSearching = _query.isNotEmpty;
    // Busca: bairros e cidades (inclui cidade do IBGE que ainda não está no Arah).
    // Sem busca: perto de você quando há localização; senão a lista geral.
    final geo = ref.watch(geoLocationStateProvider);
    final AsyncValue<List<TerritoryItem>> async;
    if (isSearching) {
      async = ref.watch(placesSearchProvider(_query)).whenData((places) {
        _places = {for (final p in places) _placeKey(p): p};
        return [
          for (final p in places)
            TerritoryItem(
              id: _placeKey(p),
              name: p.name,
              region: [p.city, p.state].where((v) => v != null && v.isNotEmpty).join(' · '),
              description: p.existsOnArah ? null : l10n.entryNewPlace,
            ),
        ];
      });
    } else if (geo != null) {
      async = ref
          .watch(suggestedTerritoriesProvider((lat: geo.latitude, lng: geo.longitude)))
          .whenData((list) => [
                for (final t in list)
                  TerritoryItem(id: t.id, name: t.name, description: t.description),
              ]);
    } else {
      async = ref.watch(territoriesListProvider);
    }
    final selectedId = ref.watch(selectedTerritoryIdValueProvider);

    final side = widget.embedded ? 0.0 : AppConstants.spacingMd;
    return Column(
      mainAxisSize: widget.embedded ? MainAxisSize.min : MainAxisSize.max,
      children: [
        Padding(
          padding: EdgeInsets.fromLTRB(side, AppConstants.spacingSm, side, 0),
          child: TextField(
            controller: _searchController,
            onChanged: _onSearchChanged,
            textInputAction: TextInputAction.search,
            decoration: InputDecoration(
              hintText: l10n.searchTerritoriesHint,
              prefixIcon: const Icon(Icons.search),
              suffixIcon: isSearching
                  ? IconButton(
                      icon: const Icon(Icons.clear),
                      tooltip: l10n.clear,
                      onPressed: _clearSearch,
                    )
                  : null,
              border: const OutlineInputBorder(),
              isDense: true,
            ),
          ),
        ),
        if (widget.embedded)
          _buildList(context, async, selectedId, isSearching)
        else
          Expanded(child: _buildList(context, async, selectedId, isSearching)),
      ],
    );
  }

  Widget _buildList(
    BuildContext context,
    AsyncValue<List<TerritoryItem>> async,
    String? selectedId,
    bool isSearching,
  ) {
    return async.when(
      data: (list) {
        if (list.isEmpty) {
          return Center(
            child: Padding(
              padding: const EdgeInsets.all(AppConstants.spacingLg),
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  Icon(isSearching ? Icons.search_off : Icons.terrain_outlined,
                      size: AppConstants.iconSizeLg,
                      color: Theme.of(context).colorScheme.onSurfaceVariant),
                  const SizedBox(height: AppConstants.spacingMd),
                  Text(
                      isSearching
                          ? AppLocalizations.of(context)!.noSearchResults
                          : AppLocalizations.of(context)!.noTerritoryAvailable,
                      style: Theme.of(context).textTheme.titleMedium,
                      textAlign: TextAlign.center),
                ],
              ),
            ),
          );
        }
        return ListView.builder(
          shrinkWrap: widget.embedded,
          physics:
              widget.embedded ? const NeverScrollableScrollPhysics() : null,
          padding: EdgeInsets.symmetric(
              horizontal: widget.embedded ? 0 : AppConstants.spacingMd,
              vertical: AppConstants.spacingSm),
          itemCount: list.length,
          itemBuilder: (context, index) {
            final t = list[index];
            final isSelected = selectedId == t.id;
            return Padding(
              padding:
                  const EdgeInsets.only(bottom: AppConstants.spacingSm + 2),
              child: _TerritoryCard(
                territory: t,
                isSelected: isSelected,
                onTap: () async {
                  try {
                    final territoryId = await _territoryIdFor(t);
                    await ref
                        .read(territoriesRepositoryProvider)
                        .enterTerritory(territoryId);
                    await ref
                        .read(selectedTerritoryIdProvider.notifier)
                        .setTerritoryId(territoryId);
                    if (context.mounted) widget.onSelected?.call();
                  } catch (e) {
                    if (!context.mounted) return;
                    final msg = e is ApiException
                        ? e.userMessage
                        : 'Não foi possível entrar no território.';
                    showErrorSnackBar(context, msg);
                  }
                },
              ),
            );
          },
        );
      },
      loading: () => ListView.builder(
        shrinkWrap: widget.embedded,
        physics: widget.embedded ? const NeverScrollableScrollPhysics() : null,
        padding: EdgeInsets.symmetric(
            horizontal: widget.embedded ? 0 : AppConstants.spacingMd,
            vertical: AppConstants.spacingSm),
        itemCount: 4,
        itemBuilder: (_, __) => Padding(
          padding: const EdgeInsets.only(bottom: AppConstants.spacingSm + 2),
          child: Card(
            child: Padding(
              padding: const EdgeInsets.all(AppConstants.spacingMd),
              child: Row(
                children: [
                  ShimmerBox(
                    width: AppConstants.avatarSizeSm,
                    height: AppConstants.avatarSizeSm,
                    borderRadius: BorderRadius.circular(12),
                  ),
                  const SizedBox(width: AppConstants.spacingMd),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        ShimmerBox(
                            width: double.infinity,
                            height: 16,
                            borderRadius: BorderRadius.circular(4)),
                        const SizedBox(height: 6),
                        ShimmerBox(
                            width: 120,
                            height: 12,
                            borderRadius: BorderRadius.circular(4)),
                        const SizedBox(height: 8),
                        ShimmerBox(
                            width: 180,
                            height: 12,
                            borderRadius: BorderRadius.circular(4)),
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
      error: (err, _) => Center(
        child: Padding(
          padding: const EdgeInsets.all(AppConstants.spacingLg),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Icon(Icons.wifi_off,
                  size: AppConstants.iconSizeLg,
                  color: Theme.of(context).colorScheme.error),
              const SizedBox(height: AppConstants.spacingMd),
              Text(
                  err is ApiException
                      ? err.userMessage
                      : err.toString().replaceFirst('ApiException: ', ''),
                  textAlign: TextAlign.center,
                  style: Theme.of(context).textTheme.bodyMedium),
            ],
          ),
        ),
      ),
    );
  }
}

class _TerritoryCard extends StatelessWidget {
  const _TerritoryCard({
    required this.territory,
    required this.isSelected,
    required this.onTap,
  });

  final TerritoryItem territory;
  final bool isSelected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final region = territory.region;
    final description = territory.description;
    final metaParts = <String>[
      if (region != null && region.isNotEmpty) region,
      if (territory.memberCount != null)
        AppLocalizations.of(context)!.territoryResidentsCount(
          NumberFormat.decimalPattern(
            Localizations.localeOf(context).toLanguageTag(),
          ).format(territory.memberCount),
        ),
    ];

    return Material(
      color: Colors.transparent,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(AppConstants.radiusCard),
        child: Ink(
          decoration: BoxDecoration(
            color: Theme.of(context)
                .colorScheme
                .surfaceContainerHighest
                .withValues(alpha: 0.18),
            borderRadius: BorderRadius.circular(AppConstants.radiusCard),
            border: Border.all(
              color: isSelected ? colors.accentBorder : colors.outlineSubtle,
              width: isSelected ? 1.5 : 1,
            ),
          ),
          child: Padding(
            padding: const EdgeInsets.all(13),
            child: Row(
              children: [
                Container(
                  width: 40,
                  height: 40,
                  decoration: BoxDecoration(
                    borderRadius: BorderRadius.circular(12),
                    gradient: isSelected
                        ? const LinearGradient(
                            begin: Alignment.topCenter,
                            end: Alignment.bottomCenter,
                            colors: [
                              AppDesignTokens.loginButtonGradientStart,
                              AppDesignTokens.loginButtonGradientEnd,
                            ],
                          )
                        : null,
                    color: isSelected
                        ? null
                        : Theme.of(context).colorScheme.surfaceContainerHighest,
                  ),
                  child: Center(
                    child: ArahMaterialSymbol(
                      isSelected ? 'location_on' : 'forest',
                      size: 20,
                      fill: 1,
                      color: isSelected
                          ? AppDesignTokens.textOnAccent
                          : colors.primary,
                    ),
                  ),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        territory.name,
                        style: context.type.name,
                      ),
                      if (metaParts.isNotEmpty) ...[
                        const SizedBox(height: 2),
                        Text(
                          metaParts.join(' · '),
                          style:
                              Theme.of(context).textTheme.bodySmall?.copyWith(
                                    color: colors.onSurfaceSubtle,
                                  ),
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                        ),
                      ],
                      if (description != null && description.isNotEmpty) ...[
                        const SizedBox(height: 5),
                        Text(
                          description,
                          style:
                              Theme.of(context).textTheme.bodyMedium?.copyWith(
                                    color: colors.onSurfaceVariant,
                                  ),
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                        ),
                      ],
                    ],
                  ),
                ),
                const SizedBox(width: AppConstants.spacingSm),
                if (isSelected)
                  ArahMaterialSymbol(
                    'check_circle',
                    size: 21,
                    fill: 1,
                    color: colors.primary,
                  )
                else
                  ArahMaterialSymbol(
                    'chevron_right',
                    size: 20,
                    color: colors.onSurfaceSubtle,
                  ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
