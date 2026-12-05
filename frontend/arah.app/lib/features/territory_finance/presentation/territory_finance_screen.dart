import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/app_providers.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/money.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/territory_finance.dart';

final territoryFinanceRepositoryProvider = Provider<TerritoryFinanceRepository>(
  (ref) => TerritoryFinanceRepository(client: ref.watch(bffClientProvider)),
);

/// Gestão financeira do território (null = a pessoa não é curadoria nem gestão).
final territoryFinanceTeamProvider = FutureProvider.autoDispose.family<FinanceTeam?, String>(
  (ref, territoryId) => ref.watch(territoryFinanceRepositoryProvider).team(territoryId),
);

/// Resumo do período (dias) para a gestão financeira.
final territoryFinanceOverviewProvider =
    FutureProvider.autoDispose.family<FinanceOverview, (String, int)>(
  (ref, key) => ref.watch(territoryFinanceRepositoryProvider).overview(key.$1, days: key.$2),
);

/// Finanças do território: os números para a gestão financeira e quem faz parte dela (a curadoria nomeia).
class TerritoryFinanceScreen extends ConsumerStatefulWidget {
  const TerritoryFinanceScreen({super.key});

  @override
  ConsumerState<TerritoryFinanceScreen> createState() => _TerritoryFinanceScreenState();
}

class _TerritoryFinanceScreenState extends ConsumerState<TerritoryFinanceScreen> {
  int _days = 30;
  bool _busy = false;

  Future<void> _change(Future<FinanceTeam> Function() action, String done) async {
    setState(() => _busy = true);
    try {
      await action();
      if (!mounted) return;
      showSuccessSnackBar(context, done);
    } catch (e) {
      if (!mounted) return;
      showErrorSnackBar(context, e is ApiException ? e.userMessage : AppLocalizations.of(context)!.errorLoad);
    } finally {
      // A tela pode ter fechado enquanto o pedido ia: sem ela, nada a recarregar.
      if (mounted) {
        setState(() => _busy = false);
        ref.invalidate(territoryFinanceTeamProvider);
        ref.invalidate(territoryFinanceOverviewProvider);
      }
    }
  }

  Future<void> _appoint(String territoryId) async {
    final l10n = AppLocalizations.of(context)!;
    final picked = await showModalBottomSheet<FinanceCandidate>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => _CandidateSheet(territoryId: territoryId),
    );
    if (picked == null || !mounted) return;
    await _change(
      () => ref.read(territoryFinanceRepositoryProvider).appoint(territoryId, picked.userId),
      l10n.territoryFinanceAppointed(picked.displayName),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.territoryFinance,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }

    final teamAsync = ref.watch(territoryFinanceTeamProvider(territoryId));
    Future<void> refresh() async {
      ref.invalidate(territoryFinanceOverviewProvider);
      ref.invalidate(territoryFinanceTeamProvider(territoryId));
      await ref.read(territoryFinanceTeamProvider(territoryId).future);
    }

    final body = teamAsync.when(
      loading: () => const Center(child: CircularProgressIndicator()),
      error: (error, _) => ArahPageMessage(
        onRefresh: refresh,
        child: ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(territoryFinanceTeamProvider(territoryId)),
        ),
      ),
      data: (team) => team == null
          ? ArahPageMessage(
              onRefresh: refresh,
              child: ArahEmptyState(symbol: 'lock', title: l10n.territoryFinanceOnlyCurators),
            )
          : ArahPageList(
              onRefresh: refresh,
              gap: ArahSpace.md,
              children: [
                if (team.canViewFinance) ..._overview(context, l10n, territoryId),
                ..._team(context, l10n, territoryId, team),
              ],
            ),
    );

    return ArahPage(title: l10n.territoryFinance, body: body);
  }

  List<Widget> _overview(BuildContext context, AppLocalizations l10n, String territoryId) {
    final async = ref.watch(territoryFinanceOverviewProvider((territoryId, _days)));
    final locale = moneyLocaleOf(context);
    return [
      Text(l10n.territoryFinanceLead('$_days'), style: context.type.bodySm),
      ArahSegmented<int>(
        options: const [(7, '7', 'schedule', ArahTone.canopy), (30, '30', 'calendar_month', ArahTone.canopy), (90, '90', 'event', ArahTone.canopy)]
            .map((o) => (o.$1, '${o.$2} d', o.$3, o.$4))
            .toList(),
        value: _days,
        onChanged: (d) => setState(() => _days = d),
      ),
      async.when(
        loading: () => const Padding(
          padding: EdgeInsets.all(ArahSpace.lg),
          child: Center(child: CircularProgressIndicator()),
        ),
        error: (error, _) => ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(territoryFinanceOverviewProvider),
        ),
        data: (o) => Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                Expanded(child: ArahStatCard(value: '${o.salesCount}', label: l10n.territoryFinanceSales)),
                const SizedBox(width: 10),
                Expanded(child: ArahStatCard(value: _compactMoney(o.grossAmount, o.currency, locale), label: l10n.territoryFinanceGross)),
                const SizedBox(width: 10),
                Expanded(child: ArahStatCard(value: _compactMoney(o.feeAmount, o.currency, locale), label: l10n.territoryFinanceFee)),
              ],
            ),
            const SizedBox(height: ArahSpace.md),
            ArahCard(
              padding: const EdgeInsets.all(15),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  for (final (label, value) in [(l10n.territoryFinanceGross, o.grossAmount), (l10n.territoryFinanceFee, o.feeAmount)])
                    Padding(
                      padding: const EdgeInsets.symmetric(vertical: 3),
                      child: Row(
                        children: [
                          Expanded(child: Text(label, style: context.type.bodySm)),
                          Text(formatMoney(value, currency: o.currency, locale: locale), style: context.type.bodySm),
                        ],
                      ),
                    ),
                  const SizedBox(height: ArahSpace.md),
                  Text(l10n.territoryFinanceSplit, style: context.type.cardTitle),
                  const SizedBox(height: ArahSpace.sm),
                  if (o.lines.isEmpty)
                    Text(l10n.territoryFinanceNoSales, style: context.type.bodySm)
                  else
                    for (final line in o.lines)
                      Padding(
                        padding: const EdgeInsets.symmetric(vertical: 3),
                        child: Row(
                          children: [
                            Expanded(child: Text(_recipient(l10n, line.recipient), style: context.type.bodySm)),
                            Text(formatMoney(line.amount, currency: o.currency, locale: locale), style: context.type.bodySm),
                          ],
                        ),
                      ),
                  if (o.balanceNetCents != null) ...[
                    const SizedBox(height: ArahSpace.sm),
                    Row(
                      children: [
                        Expanded(child: Text(l10n.territoryFinanceNet, style: context.type.caption)),
                        Text(formatMoney(o.balanceNetCents! / 100, currency: o.currency, locale: locale), style: context.type.caption),
                      ],
                    ),
                  ],
                ],
              ),
            ),
          ],
        ),
      ),
    ];
  }

  List<Widget> _team(BuildContext context, AppLocalizations l10n, String territoryId, FinanceTeam team) {
    final dateFormat = DateFormat.yMMMd(Localizations.localeOf(context).toLanguageTag());
    return [
      const SizedBox(height: ArahSpace.sm),
      ArahSectionHeader(title: l10n.territoryFinanceTeam),
      Text(l10n.territoryFinanceTeamLead('${team.maxManagers}'), style: context.type.bodySm),
      if (team.managers.isEmpty)
        ArahNotice(symbol: 'group', child: Text(l10n.territoryFinanceTeamEmpty))
      else
        for (final m in team.managers)
          ArahListItem(
            leading: ArahAvatar(name: m.displayName, resident: true),
            title: m.isMe ? '${m.displayName} (${l10n.territoryFinanceYou})' : m.displayName,
            subtitle: m.since == null ? null : l10n.territoryFinanceSince(dateFormat.format(m.since!.toLocal())),
            trailing: (m.isMe || team.canManageTeam)
                ? TextButton(
                    onPressed: _busy
                        ? null
                        : () => _change(
                              () => ref.read(territoryFinanceRepositoryProvider).remove(territoryId, m.userId),
                              l10n.territoryFinanceRemoved,
                            ),
                    child: Text(m.isMe ? l10n.territoryFinanceLeave : l10n.territoryFinanceRemove),
                  )
                : null,
          ),
      if (team.canManageTeam)
        team.isFull
            ? ArahNotice(symbol: 'groups', child: Text(l10n.territoryFinanceFull))
            : ArahButton(
                label: l10n.territoryFinanceAppoint,
                symbol: 'group_add',
                kind: ArahButtonKind.secondary,
                loading: _busy,
                expand: true,
                onPressed: _busy ? null : () => _appoint(territoryId),
              ),
    ];
  }

  /// Valor curto para o cartão (R$ 1,8 mil); o valor inteiro aparece na divisão da taxa.
  String _compactMoney(double amount, String currency, String locale) =>
      NumberFormat.compactSimpleCurrency(locale: locale, name: currency).format(amount);

  String _recipient(AppLocalizations l10n, String recipient) => switch (recipient) {
        'implementer' => l10n.territoryFinanceImplementer,
        'territory_fund' => l10n.territoryFinanceFund,
        'platform' => l10n.territoryFinancePlatform,
        _ => recipient,
      };
}

/// Busca de moradores para a curadoria nomear.
class _CandidateSheet extends ConsumerStatefulWidget {
  const _CandidateSheet({required this.territoryId});

  final String territoryId;

  @override
  ConsumerState<_CandidateSheet> createState() => _CandidateSheetState();
}

class _CandidateSheetState extends ConsumerState<_CandidateSheet> {
  final _query = TextEditingController();
  List<FinanceCandidate>? _results;
  bool _loading = false;

  @override
  void initState() {
    super.initState();
    _search();
  }

  @override
  void dispose() {
    _query.dispose();
    super.dispose();
  }

  Future<void> _search() async {
    setState(() => _loading = true);
    try {
      final found = await ref.read(territoryFinanceRepositoryProvider).candidates(widget.territoryId, _query.text.trim());
      if (mounted) setState(() => _results = found);
    } catch (_) {
      if (mounted) setState(() => _results = const []);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final results = _results ?? const <FinanceCandidate>[];
    return Padding(
      padding: EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page,
          MediaQuery.viewInsetsOf(context).bottom + ArahSpace.lg),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.territoryFinanceAppoint, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.md),
          TextField(
            controller: _query,
            autofocus: true,
            textInputAction: TextInputAction.search,
            onSubmitted: (_) => _search(),
            decoration: InputDecoration(
              hintText: l10n.territoryFinanceAppointSearch,
              prefixIcon: const Icon(Icons.search),
              border: const OutlineInputBorder(),
            ),
          ),
          const SizedBox(height: ArahSpace.md),
          if (_loading)
            const Padding(padding: EdgeInsets.all(ArahSpace.lg), child: Center(child: CircularProgressIndicator()))
          else if (results.isEmpty)
            Padding(
              padding: const EdgeInsets.symmetric(vertical: ArahSpace.lg),
              child: Text(l10n.territoryFinanceAppointNone, style: context.type.bodySm, textAlign: TextAlign.center),
            )
          else
            ConstrainedBox(
              constraints: const BoxConstraints(maxHeight: 360),
              child: ListView(
                shrinkWrap: true,
                children: [
                  for (final c in results)
                    ArahListItem(
                      leading: ArahAvatar(name: c.displayName, resident: true),
                      title: c.displayName,
                      onTap: () => Navigator.of(context).pop(c),
                    ),
                ],
              ),
            ),
        ],
      ),
    );
  }
}
