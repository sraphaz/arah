import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/widgets/arah_loading_indicator.dart';
import '../../../l10n/app_localizations.dart';
import '../../moderation/presentation/widgets/signal_decision_sheet.dart';
import '../data/intelligence_policy_repository.dart';

String _healthLabel(AppLocalizations l10n, String? health) => switch (health) {
      'Healthy' => l10n.intelligenceHealthHealthy,
      'Degraded' => l10n.intelligenceHealthDegraded,
      'Unhealthy' => l10n.intelligenceHealthUnhealthy,
      _ => l10n.intelligenceHealthUnknown,
    };

/// Prazos oferecidos para a curadoria decidir (minutos).
const _slaPresets = <int>[30, 60, 120, 360, 1440];

/// Nome da categoria na tela.
String intelligenceCategoryLabel(AppLocalizations l10n, String key) => switch (key) {
      'clima' => l10n.intelligenceCategoryClima,
      'desastre' => l10n.intelligenceCategoryDesastre,
      'infraestrutura' => l10n.intelligenceCategoryInfraestrutura,
      'deslocamento' => l10n.intelligenceCategoryDeslocamento,
      'saude' => l10n.intelligenceCategorySaude,
      'noticias' => l10n.intelligenceCategoryNoticias,
      'outros' => l10n.intelligenceCategoryOutros,
      _ => key,
    };

String _categorySymbol(String key) => switch (key) {
      'clima' => 'water_drop',
      'desastre' => 'warning',
      'infraestrutura' => 'construction',
      'deslocamento' => 'directions_car',
      'saude' => 'favorite',
      'noticias' => 'article',
      _ => 'category',
    };

String _slaLabel(AppLocalizations l10n, int minutes) =>
    minutes < 60 || minutes % 60 != 0 ? l10n.intelligencePolicyMinutes('$minutes') : l10n.intelligencePolicyHours('${minutes ~/ 60}');

/// Política de inteligência do território (TI-202): curadoria ajusta, todo mundo vê. A administração
/// também vê a situação dos provedores (quebra de contrato, TI-701), o botão de emergência e o
/// cenário de demonstração.
class IntelligencePolicyScreen extends ConsumerStatefulWidget {
  const IntelligencePolicyScreen({super.key});

  @override
  ConsumerState<IntelligencePolicyScreen> createState() => _IntelligencePolicyScreenState();
}

class _IntelligencePolicyScreenState extends ConsumerState<IntelligencePolicyScreen> {
  IntelligencePolicy? _draft;
  bool _saving = false;
  bool _running = false;

  Future<void> _save(String territoryId, IntelligencePolicy draft) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _saving = true);
    try {
      await ref.read(intelligencePolicyRepositoryProvider).save(territoryId, draft);
      ref.invalidate(intelligencePolicyProvider(territoryId));
      if (!mounted) return;
      setState(() => _draft = null);
      showSuccessSnackBar(context, l10n.intelligencePolicySaved);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.intelligencePolicySaveError);
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Future<void> _runScenario(String territoryId) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _running = true);
    try {
      final outcome = await ref.read(intelligencePolicyRepositoryProvider).runScenario(territoryId);
      if (mounted) showSuccessSnackBar(context, l10n.intelligenceScenarioDone('${outcome.reviewsOpened}'));
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.intelligencePolicySaveError);
    } finally {
      if (mounted) setState(() => _running = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.intelligencePolicyTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritoryFirst)),
      );
    }

    final async = ref.watch(intelligencePolicyProvider(territoryId));
    final Widget body = async.when(
      loading: () => const ArahPageMessage(child: ArahLoadingIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'warning',
          tone: ArahTone.alert,
          title: e is ApiException ? e.userMessage : l10n.intelligencePolicyLoadError,
          actionLabel: l10n.tryAgain,
          onAction: () => ref.invalidate(intelligencePolicyProvider(territoryId)),
        ),
      ),
      data: (saved) => _PolicyForm(
        saved: saved,
        draft: _draft ?? saved,
        saving: _saving,
        running: _running,
        onChanged: (p) => setState(() => _draft = p),
        onSave: (p) => _save(territoryId, p),
        onRunScenario: () => _runScenario(territoryId),
      ),
    );

    return ArahPage(title: l10n.intelligencePolicyTitle, body: body);
  }
}

class _PolicyForm extends StatelessWidget {
  const _PolicyForm({
    required this.saved,
    required this.draft,
    required this.saving,
    required this.running,
    required this.onChanged,
    required this.onSave,
    required this.onRunScenario,
  });

  final IntelligencePolicy saved;
  final IntelligencePolicy draft;
  final bool saving;
  final bool running;
  final ValueChanged<IntelligencePolicy> onChanged;
  final ValueChanged<IntelligencePolicy> onSave;
  final VoidCallback onRunScenario;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final edit = draft.viewerCanEdit;
    final dirty = !draft.sameValues(saved);
    final slaOptions = {..._slaPresets, draft.reviewSlaMinutes}.where((m) => m >= draft.minSlaMinutes && m <= draft.maxSlaMinutes).toList()
      ..sort();
    final autoCandidates =
        draft.categories.where((c) => !c.neverAutoPublish && draft.enabledCategories.contains(c.key)).toList();

    void toggleCategory(String key, bool on) {
      final enabled = {...draft.enabledCategories};
      final auto = {...draft.autoPublishCategories};
      if (on) {
        enabled.add(key);
      } else {
        enabled.remove(key);
        auto.remove(key); // desligada não publica sozinha
      }
      onChanged(draft.copyWith(enabledCategories: enabled, autoPublishCategories: auto));
    }

    void toggleAuto(String key, bool on) {
      final auto = {...draft.autoPublishCategories};
      on ? auto.add(key) : auto.remove(key);
      onChanged(draft.copyWith(autoPublishCategories: auto));
    }

    // Quem não é da curadoria: a política em frases (os interruptores parados confundiam).
    if (!edit) {
      return ListView(
        padding: const EdgeInsets.all(ArahSpace.page),
        children: [
          Text(l10n.intelligencePolicyLead, style: context.type.bodySm),
          const SizedBox(height: ArahSpace.lg),
          _PolicySummary(policy: saved),
          const SizedBox(height: ArahSpace.lg),
          _History(changes: saved.changes),
          const SizedBox(height: ArahSpace.xl),
        ],
      );
    }

    final list = ListView(
      padding: const EdgeInsets.all(ArahSpace.page),
      children: [
        Text(l10n.intelligencePolicyLead, style: context.type.bodySm),
        const SizedBox(height: ArahSpace.md),
        if (saved.isDefault)
          ArahNotice(
            symbol: 'tune',
            tone: ArahTone.water,
            child: Text(l10n.intelligencePolicyDefault, style: context.type.small),
          ),
        const SizedBox(height: ArahSpace.lg),

        // O que entra.
        ArahSettingsGroup(
          title: l10n.intelligencePolicyCategories,
          children: [
            for (final c in draft.categories)
              ArahSettingsRow(
                key: ValueKey('policy-category-${c.key}'),
                symbol: _categorySymbol(c.key),
                tone: draft.enabledCategories.contains(c.key) ? ArahTone.alert : ArahTone.neutral,
                label: intelligenceCategoryLabel(l10n, c.key),
                detail: c.neverAutoPublish ? l10n.intelligenceCategorySensitive : null,
                trailing: Switch(
                  key: ValueKey('policy-category-switch-${c.key}'),
                  value: draft.enabledCategories.contains(c.key),
                  onChanged: edit && !saving ? (on) => toggleCategory(c.key, on) : null,
                ),
              ),
          ],
        ),
        const SizedBox(height: ArahSpace.xs),
        Text(l10n.intelligencePolicyCategoriesHint, style: context.type.small),
        const SizedBox(height: ArahSpace.lg),

        // Fila da curadoria: nota mínima e prazo.
        ArahCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(l10n.intelligencePolicyQueue, style: context.type.title),
              const SizedBox(height: ArahSpace.sm),
              Text(l10n.intelligencePolicyThreshold('${draft.reviewThreshold}'),
                  key: const Key('policy-threshold-label'), style: context.type.body),
              Slider(
                key: const Key('policy-threshold'),
                value: draft.reviewThreshold.toDouble(),
                min: 0,
                max: 100,
                divisions: 20,
                label: '${draft.reviewThreshold}',
                onChanged: edit && !saving ? (v) => onChanged(draft.copyWith(reviewThreshold: v.round())) : null,
              ),
              Text(l10n.intelligencePolicyThresholdHint, style: context.type.small),
              const SizedBox(height: ArahSpace.md),
              Text(l10n.intelligencePolicySla, style: context.type.body),
              const SizedBox(height: ArahSpace.xs),
              Wrap(
                spacing: ArahSpace.xs,
                runSpacing: ArahSpace.xs,
                children: [
                  for (final m in slaOptions)
                    ArahChip(
                      key: ValueKey('policy-sla-$m'),
                      label: _slaLabel(l10n, m),
                      symbol: 'schedule',
                      active: draft.reviewSlaMinutes == m,
                      onTap: edit && !saving ? () => onChanged(draft.copyWith(reviewSlaMinutes: m)) : null,
                    ),
                ],
              ),
            ],
          ),
        ),
        const SizedBox(height: ArahSpace.lg),

        // Quem é avisado.
        ArahCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(l10n.intelligencePolicyNotify, style: context.type.title),
              const SizedBox(height: ArahSpace.sm),
              Wrap(
                spacing: ArahSpace.xs,
                runSpacing: ArahSpace.xs,
                children: [
                  for (final s in draft.severities)
                    ArahChip(
                      key: ValueKey('policy-notify-$s'),
                      label: signalSeverityLabel(l10n, s),
                      symbol: 'notifications',
                      tone: ArahTone.alert,
                      active: draft.minNotifySeverity == s,
                      onTap: edit && !saving ? () => onChanged(draft.copyWith(minNotifySeverity: s)) : null,
                    ),
                ],
              ),
              const SizedBox(height: ArahSpace.sm),
              Text(l10n.intelligencePolicyNotifyHint, style: context.type.small),
            ],
          ),
        ),
        const SizedBox(height: ArahSpace.lg),

        // Publicação sem revisão (allowlist objetiva).
        ArahSettingsGroup(
          title: l10n.intelligencePolicyAuto,
          children: [
            if (autoCandidates.isEmpty)
              ArahSettingsRow(symbol: 'block', tone: ArahTone.neutral, label: l10n.intelligencePolicyAutoEmpty)
            else
              for (final c in autoCandidates)
                ArahSettingsRow(
                  key: ValueKey('policy-auto-${c.key}'),
                  symbol: 'auto_awesome',
                  tone: draft.autoPublishCategories.contains(c.key) ? ArahTone.alert : ArahTone.neutral,
                  label: intelligenceCategoryLabel(l10n, c.key),
                  trailing: Switch(
                    key: ValueKey('policy-auto-switch-${c.key}'),
                    value: draft.autoPublishCategories.contains(c.key),
                    onChanged: edit && !saving ? (on) => toggleAuto(c.key, on) : null,
                  ),
                ),
          ],
        ),
        const SizedBox(height: ArahSpace.xs),
        ArahNotice(
          symbol: 'warning',
          tone: ArahTone.alert,
          child: Text(l10n.intelligencePolicyAutoHint, style: context.type.small),
        ),

        const SizedBox(height: ArahSpace.lg),
        _History(changes: saved.changes),

        if (saved.viewerCanRunScenario) ...[
          const SizedBox(height: ArahSpace.lg),
          _Operations(running: running, onRunScenario: onRunScenario),
        ],
        const SizedBox(height: ArahSpace.xl),
      ],
    );

    // Salvar aparece só quando há mudança, preso embaixo (com Descartar).
    return Column(
      children: [
        Expanded(child: list),
        if (dirty)
          ArahCard(
            key: const Key('policy-save-bar'),
            padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.sm, ArahSpace.page, ArahSpace.md),
            child: SafeArea(
              top: false,
              child: Row(
                children: [
                  Expanded(child: Text(l10n.intelligencePolicyUnsaved, style: context.type.small)),
                  ArahButton(
                    key: const Key('policy-discard'),
                    label: l10n.intelligencePolicyDiscard,
                    kind: ArahButtonKind.ghost,
                    size: ArahButtonSize.sm,
                    onPressed: saving ? null : () => onChanged(saved),
                  ),
                  const SizedBox(width: ArahSpace.sm),
                  ArahButton(
                    key: const Key('policy-save'),
                    label: l10n.intelligencePolicySave,
                    symbol: 'check',
                    size: ArahButtonSize.sm,
                    loading: saving,
                    onPressed: saving ? null : () => onSave(draft),
                  ),
                ],
              ),
            ),
          ),
      ],
    );
  }
}

/// A política em frases, para quem não é da curadoria.
class _PolicySummary extends StatelessWidget {
  const _PolicySummary({required this.policy});

  final IntelligencePolicy policy;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    String names(Iterable<String> keys) => keys.map((k) => intelligenceCategoryLabel(l10n, k)).join(', ');
    final enabled = policy.categories.where((c) => policy.enabledCategories.contains(c.key)).map((c) => c.key);
    final auto = policy.categories.where((c) => policy.autoPublishCategories.contains(c.key)).map((c) => c.key).toList();
    final lines = [
      ('category', l10n.intelligencePolicySummaryCategories(enabled.isEmpty ? '—' : names(enabled))),
      ('rule', l10n.intelligencePolicySummaryThreshold('${policy.reviewThreshold}')),
      ('schedule', l10n.intelligencePolicySummaryQueue(_slaLabel(l10n, policy.reviewSlaMinutes))),
      ('notifications', l10n.intelligencePolicySummaryNotify(signalSeverityLabel(l10n, policy.minNotifySeverity))),
      ('auto_awesome', auto.isEmpty ? l10n.intelligencePolicySummaryNoAuto : l10n.intelligencePolicySummaryAuto(names(auto))),
    ];
    return ArahCard(
      key: const Key('policy-read-only'),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(l10n.intelligencePolicySummaryTitle, style: context.type.title),
          const SizedBox(height: ArahSpace.sm),
          for (final (symbol, text) in lines)
            Padding(
              padding: const EdgeInsets.only(bottom: ArahSpace.sm),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  ArahIconTile(symbol: symbol, tone: ArahTone.neutral, size: 30),
                  const SizedBox(width: ArahSpace.md),
                  Expanded(child: Text(text, style: context.type.bodySm)),
                ],
              ),
            ),
          Text(l10n.intelligencePolicyReadOnly, style: context.type.small),
        ],
      ),
    );
  }
}

/// Histórico das mudanças da política (o que mudou e quando).
class _History extends StatelessWidget {
  const _History({required this.changes});

  final List<IntelligencePolicyChange> changes;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    String list(Object? v) => (v as List? ?? const []).map((e) => intelligenceCategoryLabel(l10n, '$e')).join(', ');
    String summary(IntelligencePolicyChange c) {
      final b = c.before, a = c.after;
      final parts = <String>[
        if (b['reviewThreshold'] != a['reviewThreshold']) l10n.intelligenceChangeThreshold('${b['reviewThreshold']} → ${a['reviewThreshold']}'),
        if (b['reviewSlaMinutes'] != a['reviewSlaMinutes'])
          l10n.intelligenceChangeSla(
              '${_slaLabel(l10n, (b['reviewSlaMinutes'] as num? ?? 0).toInt())} → ${_slaLabel(l10n, (a['reviewSlaMinutes'] as num? ?? 0).toInt())}'),
        if (b['minNotifySeverity'] != a['minNotifySeverity'])
          l10n.intelligenceChangeNotify(
              '${signalSeverityLabel(l10n, '${b['minNotifySeverity']}')} → ${signalSeverityLabel(l10n, '${a['minNotifySeverity']}')}'),
        if (list(b['enabledCategories']) != list(a['enabledCategories'])) l10n.intelligenceChangeCategories(list(a['enabledCategories'])),
        if (list(b['autoPublishCategories']) != list(a['autoPublishCategories']))
          l10n.intelligenceChangeAuto(list(a['autoPublishCategories']).isEmpty ? '—' : list(a['autoPublishCategories'])),
      ];
      return parts.isEmpty ? '—' : parts.join(' · ');
    }

    return ArahSettingsGroup(
      title: l10n.intelligencePolicyHistory,
      children: [
        if (changes.isEmpty)
          ArahSettingsRow(symbol: 'pending_actions', tone: ArahTone.neutral, label: l10n.intelligencePolicyNoChanges)
        else
          for (final (i, c) in changes.indexed)
            _DetailRow(
              key: ValueKey('policy-change-$i'),
              symbol: 'pending_actions',
              tone: ArahTone.neutral,
              label: relativeAgoLabel(context, c.changedAt),
              detail: summary(c),
            ),
      ],
    );
  }
}

/// Administração: situação dos provedores (quebra de contrato), emergência e cenário de demonstração.
class _Operations extends ConsumerWidget {
  const _Operations({required this.running, required this.onRunScenario});

  final bool running;
  final VoidCallback onRunScenario;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final ops = ref.watch(intelligenceOpsProvider);

    Future<void> setEmergency(bool off) async {
      try {
        await ref.read(intelligencePolicyRepositoryProvider).setEmergencyOff(off);
        ref.invalidate(intelligenceOpsProvider);
      } catch (e) {
        if (context.mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.intelligencePolicySaveError);
      }
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahSettingsGroup(
          title: l10n.intelligenceOpsTitle,
          children: [
            ...ops.when(
              loading: () => [const Padding(padding: EdgeInsets.all(ArahSpace.md), child: ArahLoadingIndicator())],
              error: (e, _) => [
                ArahSettingsRow(
                  symbol: 'warning',
                  tone: ArahTone.alert,
                  label: e is ApiException ? e.userMessage : l10n.intelligenceOpsLoadError,
                  onTap: () => ref.invalidate(intelligenceOpsProvider),
                ),
              ],
              data: (status) => [
                if (!status.enabled)
                  ArahSettingsRow(symbol: 'block', tone: ArahTone.neutral, label: l10n.intelligenceOpsIngestOff),
                for (final p in status.providers)
                  _DetailRow(
                    key: ValueKey('ops-provider-${p.key}'),
                    symbol: p.contractDrift ? 'warning' : 'sync',
                    tone: p.contractDrift || p.health == 'Unhealthy' ? ArahTone.alert : ArahTone.canopy,
                    label: '${p.key} · ${_healthLabel(l10n, p.health)}',
                    detail: [
                      l10n.intelligenceOpsQuota('${p.quotaUsedToday}/${p.dailyQuota}'),
                      p.lastRunAt == null
                          ? l10n.intelligenceOpsNeverRun
                          : l10n.intelligenceOpsLastRun('${relativeAgoLabel(context, p.lastRunAt)} (${p.lastStored}/${p.lastFetched})'),
                    ].join(' · '),
                  ),
                // Formato da resposta mudou: aviso em destaque, não perdido no meio do texto.
                for (final p in status.providers.where((p) => p.contractDrift))
                  Padding(
                    key: ValueKey('ops-drift-${p.key}'),
                    padding: const EdgeInsets.fromLTRB(ArahSpace.md, 0, ArahSpace.md, ArahSpace.sm),
                    child: ArahNotice(
                      symbol: 'warning',
                      tone: ArahTone.alert,
                      child: Text('${p.key}: ${l10n.intelligenceOpsDrift(p.driftDetail ?? '—')}', style: context.type.small),
                    ),
                  ),
                ArahSettingsRow(
                  symbol: 'shield',
                  tone: status.emergencyOff ? ArahTone.alert : ArahTone.neutral,
                  label: l10n.intelligenceOpsEmergency,
                  detail: l10n.intelligenceOpsEmergencyDetail,
                  trailing: Switch(
                    key: const ValueKey('ops-emergency'),
                    value: status.emergencyOff,
                    onChanged: setEmergency,
                  ),
                ),
              ],
            ),
          ],
        ),
        const SizedBox(height: ArahSpace.md),
        Text(l10n.intelligenceScenarioDetail, style: context.type.small),
        const SizedBox(height: ArahSpace.sm),
        ArahButton(
          key: const Key('run-scenario'),
          label: l10n.intelligenceScenario,
          symbol: 'play_lesson',
          kind: ArahButtonKind.ghost,
          expand: true,
          loading: running,
          onPressed: running ? null : onRunScenario,
        ),
      ],
    );
  }
}

/// Linha com o texto inteiro (várias linhas): histórico e situação dos provedores não cabem em uma.
class _DetailRow extends StatelessWidget {
  const _DetailRow({super.key, required this.symbol, required this.tone, required this.label, required this.detail});

  final String symbol;
  final ArahTone tone;
  final String label;
  final String detail;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: ArahSpace.md, vertical: ArahSpace.sm),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          ArahIconTile(symbol: symbol, tone: tone, size: 34),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(label, style: context.type.body),
                const SizedBox(height: ArahSpace.xxs),
                Text(detail, style: context.type.small),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
