import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/territory_data_sources_repository.dart';

/// Ordem dos grupos na tela e o ícone de cada tipo de fonte.
const _kinds = <(String kind, String symbol, ArahTone tone)>[
  ('Alerts', 'warning', ArahTone.alert),
  ('Places', 'place', ArahTone.canopy),
  ('Reference', 'public', ArahTone.water),
  ('Knowledge', 'eco', ArahTone.event),
];

/// Frequências oferecidas (minutos); a tela mostra só as que cabem nos limites da fonte.
const _refreshPresets = <int>[15, 30, 60, 180, 360, 720, 1440, 10080, 43200, 129600, 259200, 525600];

/// "A cada 7 dias", "A cada 1 h": a frequência em palavras.
String formatRefresh(AppLocalizations l10n, int minutes) {
  if (minutes < 60) return l10n.dataSourcesMinutes('$minutes');
  if (minutes < 1440) return l10n.dataSourcesHours('${minutes ~/ 60}');
  if (minutes == 1440) return l10n.dataSourcesOneDay;
  return l10n.dataSourcesDays('${minutes ~/ 1440}');
}

/// Curadoria: fontes de dados abertos do território (ligadas por padrão, frequência própria).
class TerritoryDataSourcesScreen extends ConsumerStatefulWidget {
  const TerritoryDataSourcesScreen({super.key});

  @override
  ConsumerState<TerritoryDataSourcesScreen> createState() => _TerritoryDataSourcesScreenState();
}

class _TerritoryDataSourcesScreenState extends ConsumerState<TerritoryDataSourcesScreen> {
  final Map<String, TerritoryDataSource> _changed = {};
  String? _saving;

  Future<void> _toggle(String territoryId, TerritoryDataSource source, bool on) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _saving = source.code);
    try {
      final saved = await ref.read(territoryDataSourcesRepositoryProvider).update(territoryId, source.code, enabled: on);
      if (!mounted) return;
      setState(() {
        _changed[source.code] = saved;
        _saving = null;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = null);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.dataSourcesSaveError);
    }
  }

  Future<void> _open(String territoryId, TerritoryDataSource source) async {
    final updated = await showModalBottomSheet<TerritoryDataSource>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => _DataSourceSheet(territoryId: territoryId, source: source),
    );
    if (updated != null && mounted) setState(() => _changed[updated.code] = updated);
  }

  String _status(AppLocalizations l10n, TerritoryDataSource s, String locale) {
    if (!s.available) return '${l10n.dataSourcesComingSoon} · ${l10n.dataSourcesEvery(formatRefresh(l10n, s.refreshMinutes))}';
    if (s.failed) return l10n.dataSourcesLastError;
    final every = l10n.dataSourcesEvery(formatRefresh(l10n, s.refreshMinutes));
    final last = s.lastRunAt;
    if (last == null) return '$every · ${l10n.dataSourcesNeverRun}';
    final date = DateFormat('dd/MM HH:mm', locale).format(last);
    return '$every · ${l10n.dataSourcesLastRun(date, '${s.lastItemCount}')}';
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final locale = Localizations.localeOf(context).toString();
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.dataSourcesTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritoryFirst)),
      );
    }

    final async = ref.watch(territoryDataSourcesProvider(territoryId));
    final Widget body = async.when(
      loading: () => const ArahPageMessage(child: ArahLoadingIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'warning',
          tone: ArahTone.alert,
          title: e is ApiException ? e.userMessage : l10n.dataSourcesLoadError,
          actionLabel: l10n.tryAgain,
          onAction: () => ref.invalidate(territoryDataSourcesProvider(territoryId)),
        ),
      ),
      data: (loaded) {
        final sources = loaded.map((s) => _changed[s.code] ?? s).toList();
        String kindLabel(String kind) => switch (kind) {
              'Alerts' => l10n.dataSourcesKindAlerts,
              'Places' => l10n.dataSourcesKindPlaces,
              'Reference' => l10n.dataSourcesKindReference,
              _ => l10n.dataSourcesKindKnowledge,
            };
        return RefreshIndicator(
          onRefresh: () async {
            _changed.clear();
            ref.invalidate(territoryDataSourcesProvider(territoryId));
            await ref.read(territoryDataSourcesProvider(territoryId).future);
          },
          child: ListView(
            padding: const EdgeInsets.all(ArahSpace.page),
            children: [
              Text(l10n.dataSourcesLead, style: context.type.bodySm),
              if (sources.isEmpty) ...[
                const SizedBox(height: ArahSpace.xxl),
                // Sem fonte nenhuma a tela ficava só com o parágrafo de cima.
                ArahEmptyState(symbol: 'travel_explore', title: l10n.dataSourcesEmptyTitle, description: l10n.dataSourcesEmptyHint),
              ],
              for (final (kind, symbol, tone) in _kinds)
                if (sources.any((s) => s.kind == kind)) ...[
                  const SizedBox(height: ArahSpace.lg),
                  ArahSettingsGroup(
                    title: kindLabel(kind),
                    children: [
                      for (final source in sources.where((s) => s.kind == kind))
                        ArahSettingsRow(
                          key: ValueKey('data-source-${source.code}'),
                          symbol: symbol,
                          tone: source.enabled ? tone : ArahTone.neutral,
                          label: source.name,
                          detail: _status(l10n, source, locale),
                          onTap: () => _open(territoryId, source),
                          trailing: Switch(
                            key: ValueKey('data-source-switch-${source.code}'),
                            value: source.enabled,
                            onChanged: _saving != null || !source.canToggle
                                ? null
                                : (on) => _toggle(territoryId, source, on),
                          ),
                        ),
                    ],
                  ),
                ],
            ],
          ),
        );
      },
    );

    return ArahPage(title: l10n.dataSourcesTitle, body: body);
  }
}

/// Detalhe de uma fonte: o que traz, licença, frequência e "atualizar agora".
class _DataSourceSheet extends ConsumerStatefulWidget {
  const _DataSourceSheet({required this.territoryId, required this.source});

  final String territoryId;
  final TerritoryDataSource source;

  @override
  ConsumerState<_DataSourceSheet> createState() => _DataSourceSheetState();
}

class _DataSourceSheetState extends ConsumerState<_DataSourceSheet> {
  late TerritoryDataSource _source = widget.source;
  bool _busy = false;

  Future<void> _setRefresh(int minutes) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      final saved = await ref
          .read(territoryDataSourcesRepositoryProvider)
          .update(widget.territoryId, _source.code, refreshMinutes: minutes);
      if (!mounted) return;
      setState(() => _source = saved);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.dataSourcesSaveError);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _runNow() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      final saved = await ref.read(territoryDataSourcesRepositoryProvider).runNow(widget.territoryId, _source.code);
      if (!mounted) return;
      setState(() => _source = saved);
      showSuccessSnackBar(context, l10n.dataSourcesRunDone('${saved.lastItemCount}'));
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.dataSourcesSaveError);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final s = _source;
    final presets = _refreshPresets
        .where((m) => m >= s.minRefreshMinutes && m <= s.maxRefreshMinutes && m != s.defaultRefreshMinutes)
        .toList();

    // Enquanto salva ou atualiza, a folha não fecha (o resultado volta para a lista).
    return PopScope(
      canPop: !_busy,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(s.name, style: context.type.itemTitle.copyWith(color: context.appColors.onSurface)),
            const SizedBox(height: ArahSpace.xs),
            Text(s.description, style: context.type.bodySm),
            const SizedBox(height: ArahSpace.sm),
            Text('${l10n.dataSourcesLicense(s.license)} · ${s.attribution}', style: context.type.small),
            if (!s.available) ...[
              const SizedBox(height: ArahSpace.md),
              ArahNotice(symbol: 'schedule', tone: ArahTone.neutral, child: Text(l10n.dataSourcesComingSoonDetail)),
            ],
            if (!s.canToggle) ...[
              const SizedBox(height: ArahSpace.md),
              ArahNotice(symbol: 'warning', tone: ArahTone.alert, child: Text(l10n.dataSourcesAdminOnly)),
            ],
            const SizedBox(height: ArahSpace.lg),
            ArahSectionLabel(l10n.dataSourcesFrequency, symbol: 'schedule'),
            const SizedBox(height: ArahSpace.sm),
            Wrap(
              spacing: ArahSpace.sm,
              runSpacing: ArahSpace.sm,
              children: [
                ArahChip(
                  key: const ValueKey('refresh-default'),
                  label: l10n.dataSourcesDefault(formatRefresh(l10n, s.defaultRefreshMinutes)),
                  active: s.refreshIsDefault,
                  onTap: _busy || s.refreshIsDefault ? null : () => _setRefresh(0),
                ),
                for (final minutes in presets)
                  ArahChip(
                    key: ValueKey('refresh-$minutes'),
                    label: formatRefresh(l10n, minutes),
                    active: !s.refreshIsDefault && s.refreshMinutes == minutes,
                    onTap: _busy ? null : () => _setRefresh(minutes),
                  ),
              ],
            ),
            if (s.available) ...[
              const SizedBox(height: ArahSpace.lg),
              ArahButton(
                key: const ValueKey('data-source-run-now'),
                label: l10n.dataSourcesRunNow,
                symbol: 'sync',
                kind: ArahButtonKind.secondary,
                expand: true,
                loading: _busy,
                onPressed: _busy || !s.enabled ? null : _runNow,
              ),
            ],
            const SizedBox(height: ArahSpace.sm),
            Align(
              alignment: Alignment.centerRight,
              child: TextButton(
                onPressed: _busy ? null : () => Navigator.of(context).pop(_source),
                child: Text(MaterialLocalizations.of(context).closeButtonLabel),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
