import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../intelligence/data/intelligence_repository.dart';
import '../../../membership/presentation/providers/membership_provider.dart';
import '../../../moderation/presentation/widgets/signal_decision_sheet.dart';
import '../../data/models/official_alert.dart';
import '../providers/alerts_provider.dart';
import '../widgets/official_alert_panel.dart';

/// Alertas de saúde/comunidade do território (requer morador ou curador na API).
class AlertsScreen extends ConsumerStatefulWidget {
  const AlertsScreen({super.key, this.openCreate = false});

  /// Aberto por Criar → Avisar de um perigo: quem mora aqui já vê o formulário.
  final bool openCreate;

  @override
  ConsumerState<AlertsScreen> createState() => _AlertsScreenState();
}

class _AlertsScreenState extends ConsumerState<AlertsScreen> {
  bool _createOpened = false;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final state = ref.watch(alertsProvider);
    final notifier = ref.read(alertsProvider.notifier);

    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.alertsTitle,
        body: ArahEmptyState(symbol: 'warning', title: l10n.chooseTerritoryForAlerts),
      );
    }

    if (widget.openCreate &&
        !_createOpened &&
        (ref.watch(membershipProvider).membership?.isResident ?? false)) {
      _createOpened = true;
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (context.mounted) _showCreateDialog(context);
      });
    }

    return ArahPage(
      title: l10n.alertsTitle,
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _showCreateDialog(context),
        icon: const Icon(Icons.add),
        label: Text(l10n.reportAlert),
      ),
      body: _buildBody(context, state, notifier, territoryId),
    );
  }

  Future<void> _showCreateDialog(BuildContext context) async {
    final l10n = AppLocalizations.of(context)!;
    final titleController = TextEditingController();
    final descController = TextEditingController();
    await showDialog<void>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.reportAlert),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(
              controller: titleController,
              decoration: InputDecoration(labelText: l10n.title),
            ),
            TextField(
              controller: descController,
              decoration: InputDecoration(labelText: l10n.descriptionLabel),
              maxLines: 3,
            ),
          ],
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: Text(l10n.cancel)),
          FilledButton(
            onPressed: () async {
              try {
                await ref.read(alertsProvider.notifier).createAlert(
                      title: titleController.text.trim(),
                      description: descController.text.trim(),
                    );
                if (ctx.mounted) {
                  Navigator.pop(ctx);
                  showSuccessSnackBar(ctx, l10n.alertCreated);
                }
              } catch (e) {
                if (ctx.mounted) {
                  showErrorSnackBar(
                    ctx,
                    e is ApiException ? e.userMessage : l10n.errorCreateAlert,
                  );
                }
              }
            },
            child: Text(l10n.send),
          ),
        ],
      ),
    );
  }

  Widget _buildBody(BuildContext context, AlertsState state, AlertsNotifier notifier, String territoryId) {
    final l10n = AppLocalizations.of(context)!;
    Future<void> refresh() async {
      ref.invalidate(territoryIntelligenceAlertsProvider(territoryId));
      ref.invalidate(officialAlertsProvider(territoryId));
      await notifier.refresh();
    }

    // "Nenhum alerta ativo" só quando nenhuma fonte tem alerta e todas responderam.
    final officialAsync = ref.watch(officialAlertsProvider(territoryId));
    final verifiedAsync = ref.watch(territoryIntelligenceAlertsProvider(territoryId));
    final official = officialAsync.valueOrNull ?? const OfficialAlerts();
    final hasOthers = official.items.isNotEmpty ||
        (verifiedAsync.valueOrNull ?? const <TerritorialAlert>[]).any((a) => a.isActive);
    final checking = (officialAsync.isLoading && !officialAsync.hasValue) || (verifiedAsync.isLoading && !verifiedAsync.hasValue);
    // A atualização que falhou conta como não conferida, mesmo com o resultado anterior na tela.
    final unchecked = officialAsync.hasError ||
        verifiedAsync.hasError ||
        official.uncheckedSources.isNotEmpty;

    final dateFormat = DateFormat.yMd(Localizations.localeOf(context).toLanguageTag()).add_Hm();
    final Widget community;
    if ((state.isLoading || checking) && state.items.isEmpty) {
      community = const Padding(padding: EdgeInsets.all(ArahSpace.lg), child: Center(child: ArahLoadingIndicator()));
    } else if (state.error != null && state.items.isEmpty) {
      final error = state.error;
      // Só fala de residência quando a API recusou por permissão; com o servidor fora é um erro comum.
      final forbidden = error is ApiException && error.isForbidden;
      community = ArahEmptyState(
        symbol: forbidden ? 'lock' : 'warning',
        tone: ArahTone.alert,
        title: forbidden ? l10n.alertsRequireResidency : (error is ApiException ? error.userMessage : l10n.errorLoadAlerts),
        actionLabel: l10n.tryAgain,
        onAction: notifier.refresh,
      );
    } else if (state.items.isEmpty && (hasOthers || unchecked)) {
      community = Text(l10n.communityAlertsEmpty, key: const Key('community-alerts-empty'), style: context.type.bodySm);
    } else if (state.items.isEmpty) {
      community = ArahEmptyState(symbol: 'notifications', title: l10n.noAlertsActive, description: l10n.noAlertsActiveHint);
    } else {
      community = Column(
        children: [
          for (final alert in state.items)
            ArahListItem(
              leading: const ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
              title: alert.title,
              subtitle: alert.description,
              meta: dateFormat.format(alert.createdAtUtc.toLocal()),
            ),
        ],
      );
    }

    return ArahPageList(
      onRefresh: refresh,
      children: [
        _OfficialAlerts(territoryId: territoryId),
        // Alertas verificados (inteligência territorial): aparecem para todo mundo, mesmo quem não é morador.
        _VerifiedAlerts(territoryId: territoryId),
        if (hasOthers || unchecked) ...[
          Text(l10n.communityAlertsSection, style: context.type.title),
          const SizedBox(height: ArahSpace.sm),
        ],
        community,
      ],
    );
  }
}

/// Alertas oficiais em vigor, os mesmos do feed. Quando alguma fonte não respondeu, diz isso em vez de
/// deixar parecer que não há perigo.
class _OfficialAlerts extends ConsumerWidget {
  const _OfficialAlerts({required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(officialAlertsProvider(territoryId));
    final failed = async.hasError;
    final official = async.valueOrNull ?? const OfficialAlerts();
    if (!failed && official.items.isEmpty && official.uncheckedSources.isEmpty) return const SizedBox.shrink();
    return Column(
      key: const Key('official-alerts'),
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.officialAlertsSection, style: context.type.title),
        Text(l10n.officialAlertsSectionHint, style: context.type.small),
        const SizedBox(height: ArahSpace.sm),
        for (final a in official.items)
          Padding(
            padding: const EdgeInsets.only(bottom: ArahSpace.sm),
            child: ArahListItem(
              key: ValueKey('official-alert-${a.postId}'),
              leading: const ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
              title: a.title,
              subtitle: officialAlertStatus(context, a),
              meta: a.attribution,
              trailing: const ArahChevron(),
              onTap: () => context.push(Uri(
                path: '/post',
                queryParameters: {'territoryId': territoryId, 'postId': a.postId},
              ).toString()),
            ),
          ),
        if (official.items.any((a) => a.isHighRisk)) const EmergencyPhones(),
        if (failed || official.uncheckedSources.isNotEmpty)
          ArahListItem(
            key: const Key('official-alerts-unchecked'),
            leading: const ArahIconTile(symbol: 'warning', tone: ArahTone.neutral),
            title: l10n.alertsUncheckedTitle,
            subtitle: failed ? l10n.alertsUncheckedOffline : l10n.alertsUncheckedBody(official.uncheckedSources.join(', ')),
            onTap: () => ref.invalidate(officialAlertsProvider(territoryId)),
          ),
        const SizedBox(height: ArahSpace.lg),
      ],
    );
  }
}

class _VerifiedAlerts extends ConsumerWidget {
  const _VerifiedAlerts({required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(territoryIntelligenceAlertsProvider(territoryId));
    // Falha ao carregar: diz e deixa tentar de novo (não confunde com "nenhum alerta").
    if (async.hasError && !async.hasValue) {
      return Padding(
        padding: const EdgeInsets.only(bottom: ArahSpace.lg),
        child: ArahListItem(
          key: const Key('verified-alerts-error'),
          leading: const ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
          title: l10n.intelligenceVerifiedAlerts,
          subtitle: l10n.intelligenceVerifiedAlertsLoadError,
          onTap: () => ref.invalidate(territoryIntelligenceAlertsProvider(territoryId)),
        ),
      );
    }

    final alerts = async.valueOrNull ?? const [];
    // Carregando, ou sem alertas verificados (ou função desligada): a seção não aparece.
    if (alerts.isEmpty) return const SizedBox.shrink();
    return Column(
      key: const Key('verified-alerts'),
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.intelligenceVerifiedAlerts, style: context.type.title),
        Text(l10n.intelligenceVerifiedAlertsHint, style: context.type.small),
        const SizedBox(height: ArahSpace.sm),
        for (final a in alerts)
          Opacity(
            opacity: a.isActive ? 1 : 0.55,
            child: ArahListItem(
              key: ValueKey('verified-alert-${a.id}'),
              leading: ArahIconTile(symbol: 'verified', tone: a.isActive ? ArahTone.alert : ArahTone.neutral),
              title: a.title,
              subtitle: '${signalSeverityLabel(l10n, a.severity)} · ${a.isActive ? l10n.intelligenceActive : l10n.intelligenceEnded}',
              meta: a.sourceBlock,
              onTap: () => context.push(Uri(
                path: '/intelligence/alert',
                queryParameters: {'id': a.id, 'territoryId': territoryId},
              ).toString()),
            ),
          ),
        const SizedBox(height: ArahSpace.lg),
      ],
    );
  }
}
