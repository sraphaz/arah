import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/territory_features_repository.dart';

/// Um recurso do território na tela: nome na API, ícone e textos.
class TerritoryFeature {
  const TerritoryFeature(this.flag, this.symbol, this.tone, this.label, this.detail);

  final String flag;
  final String symbol;
  final ArahTone tone;
  final String Function(AppLocalizations) label;
  final String Function(AppLocalizations) detail;
}

/// Recursos que fazem sentido para a curadoria decidir, na ordem da tela. Território novo nasce com o
/// básico ligado (avisos, eventos, mercado, fotos e conexões); o resto a curadoria liga aqui.
final territoryFeatureList = <TerritoryFeature>[
  TerritoryFeature('MARKETPLACEENABLED', 'storefront', ArahTone.water,
      (l) => l.featureMarketplace, (l) => l.featureMarketplaceDetail),
  TerritoryFeature('CHATENABLED', 'forum', ArahTone.canopy, (l) => l.featureChat, (l) => l.featureChatDetail),
  TerritoryFeature('CHATTERRITORYPUBLICCHANNEL', 'campaign', ArahTone.canopy,
      (l) => l.featureChatPublicChannel, (l) => l.featureChatPublicChannelDetail),
  TerritoryFeature('CHATTERRITORYRESIDENTSCHANNEL', 'groups', ArahTone.canopy,
      (l) => l.featureChatResidentsChannel, (l) => l.featureChatResidentsChannelDetail),
  TerritoryFeature('CHATGROUPS', 'group_add', ArahTone.canopy, (l) => l.featureChatGroups, (l) => l.featureChatGroupsDetail),
  TerritoryFeature('CHATDMENABLED', 'chat', ArahTone.canopy, (l) => l.featureChatDm, (l) => l.featureChatDmDetail),
  TerritoryFeature('CONNECTIONSENABLED', 'group', ArahTone.event,
      (l) => l.featureConnections, (l) => l.featureConnectionsDetail),
  TerritoryFeature('ALERTPOSTS', 'warning', ArahTone.alert, (l) => l.featureAlertPosts, (l) => l.featureAlertPostsDetail),
  TerritoryFeature('INTELLIGENCEENABLED', 'verified', ArahTone.alert,
      (l) => l.featureIntelligence, (l) => l.featureIntelligenceDetail),
  TerritoryFeature('EVENTPOSTS', 'event', ArahTone.event, (l) => l.featureEventPosts, (l) => l.featureEventPostsDetail),
  TerritoryFeature('MEDIAIMAGESENABLED', 'photo_camera', ArahTone.neutral,
      (l) => l.featureImages, (l) => l.featureImagesDetail),
  TerritoryFeature('POSTEDITINGDISABLED', 'lock', ArahTone.neutral,
      (l) => l.featurePostEditingDisabled, (l) => l.featurePostEditingDisabledDetail),
];


/// Curadoria: liga e desliga os recursos do território selecionado.
class TerritoryFeaturesScreen extends ConsumerStatefulWidget {
  const TerritoryFeaturesScreen({super.key});

  @override
  ConsumerState<TerritoryFeaturesScreen> createState() => _TerritoryFeaturesScreenState();
}

class _TerritoryFeaturesScreenState extends ConsumerState<TerritoryFeaturesScreen> {
  Set<String>? _enabled;
  String? _saving;

  Future<void> _toggle(String territoryId, String flag, bool on) async {
    final l10n = AppLocalizations.of(context)!;
    final current = _enabled ?? ref.read(territoryFeaturesProvider(territoryId)).valueOrNull ?? <String>{};
    final next = {...current};
    on ? next.add(flag) : next.remove(flag);
    setState(() {
      _enabled = next;
      _saving = flag;
    });
    try {
      final saved = await ref.read(territoryFeaturesRepositoryProvider).save(territoryId, next);
      if (!mounted) return;
      setState(() {
        _enabled = saved;
        _saving = null;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _enabled = current;
        _saving = null;
      });
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.featuresSaveError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.featuresTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritoryFirst)),
      );
    }

    final async = ref.watch(territoryFeaturesProvider(territoryId));
    final Widget body = async.when(
      loading: () => const ArahPageMessage(child: ArahLoadingIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'warning',
          tone: ArahTone.alert,
          title: e is ApiException ? e.userMessage : l10n.featuresLoadError,
          actionLabel: l10n.tryAgain,
          onAction: () => ref.invalidate(territoryFeaturesProvider(territoryId)),
        ),
      ),
      data: (loaded) {
        final enabled = _enabled ?? loaded;
        return ListView(
          padding: const EdgeInsets.all(ArahSpace.page),
          children: [
            Text(l10n.featuresLead, style: context.type.bodySm),
            const SizedBox(height: ArahSpace.lg),
            ArahSettingsGroup(
              title: l10n.featuresTitle,
              children: [
                for (final feature in territoryFeatureList)
                  ArahSettingsRow(
                    symbol: feature.symbol,
                    tone: feature.tone,
                    label: feature.label(l10n),
                    detail: feature.detail(l10n),
                    trailing: Switch(
                      key: ValueKey('feature-${feature.flag}'),
                      value: enabled.contains(feature.flag),
                      onChanged: _saving != null ? null : (on) => _toggle(territoryId, feature.flag, on),
                    ),
                  ),
              ],
            ),
            // Inteligência ligada: a política (o que entra, prazo, quem é avisado) fica a um toque.
            if (enabled.contains('INTELLIGENCEENABLED')) ...[
              const SizedBox(height: ArahSpace.lg),
              ArahSettingsGroup(
                title: l10n.featureIntelligence,
                children: [
                  ArahSettingsRow(
                    key: const ValueKey('open-intelligence-policy'),
                    symbol: 'tune',
                    tone: ArahTone.alert,
                    label: l10n.intelligencePolicyTitle,
                    detail: l10n.featureIntelligencePolicyDetail,
                    onTap: () => context.push('/intelligence/policy'),
                  ),
                ],
              ),
            ],
          ],
        );
      },
    );

    return ArahPage(title: l10n.featuresTitle, body: body);
  }
}
