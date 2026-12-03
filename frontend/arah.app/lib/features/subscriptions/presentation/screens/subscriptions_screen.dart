import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/utils/money.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/subscription_models.dart';
import '../providers/subscriptions_provider.dart';

/// Assinaturas (`SubscriptionsScreen` do UI kit): a assinatura atual, os
/// planos em cards para escolher e "Apoiar o território".
class SubscriptionsScreen extends ConsumerStatefulWidget {
  const SubscriptionsScreen({super.key});

  @override
  ConsumerState<SubscriptionsScreen> createState() => _SubscriptionsScreenState();
}

class _SubscriptionsScreenState extends ConsumerState<SubscriptionsScreen> {
  String? _selectedPlanId;
  bool _busy = false;

  bool _isActive(MySubscription? sub) {
    if (sub == null || sub.id.isEmpty) return false;
    final status = sub.status.toUpperCase();
    return status != 'FREE' && status != 'CANCELED' && status != 'CANCELLED';
  }

  Future<void> _run(Future<void> Function() action, String ok, String fail) async {
    setState(() => _busy = true);
    try {
      await action();
      if (mounted) showSuccessSnackBar(context, ok);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : fail);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final state = ref.watch(subscriptionsProvider);
    final notifier = ref.read(subscriptionsProvider.notifier);

    return ArahPage(
      title: l10n.subscriptions,
      body: RefreshIndicator(
        onRefresh: notifier.refresh,
        child: ListView(
          physics: const AlwaysScrollableScrollPhysics(),
          padding: const EdgeInsets.fromLTRB(
              ArahSpace.page, 0, ArahSpace.page, ArahSpace.xxl),
          children: _content(context, state, notifier),
        ),
      ),
    );
  }

  List<Widget> _content(
    BuildContext context,
    SubscriptionsState state,
    SubscriptionsNotifier notifier,
  ) {
    final l10n = AppLocalizations.of(context)!;
    if (state.isLoading && state.plans.isEmpty) {
      return const [
        Padding(
          padding: EdgeInsets.all(ArahSpace.xl),
          child: Center(child: CircularProgressIndicator()),
        ),
      ];
    }
    if (state.error != null && state.plans.isEmpty) {
      final error = state.error;
      return [
        ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoadPlans,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      ];
    }

    final mine = state.mySubscription;
    final active = _isActive(mine);
    final currentPlanId = active ? mine!.planId : null;
    SubscriptionPlan? currentPlan;
    for (final p in state.plans) {
      if (p.id == currentPlanId) currentPlan = p;
    }
    // A escolha só vale se o plano ainda está na lista (um refresh pode tirá-lo).
    final listed = state.plans.any((p) => p.id == _selectedPlanId);
    final selected = listed ? _selectedPlanId : currentPlanId;
    // Plano a assinar ao tocar o botão (nulo = botão desligado).
    final String? planToBuy =
        selected == null || selected == currentPlanId || _busy ? null : selected;
    final locale = moneyLocaleOf(context);

    return [
      Text(l10n.subscriptionsLead,
          style: context.type.body.copyWith(color: context.appColors.onSurfaceVariant)),
      const SizedBox(height: ArahSpace.lg),
      if (active) ...[
        ArahListItem(
          tone: ArahCardTone.highlight,
          leading: const ArahIconTile(symbol: 'verified', size: 40),
          title: l10n.mySubscription,
          subtitle: currentPlan?.name ?? l10n.statusLabel(mine!.status),
          trailing: ArahButton(
            label: l10n.cancelSubscription,
            kind: ArahButtonKind.ghost,
            size: ArahButtonSize.sm,
            onPressed: _busy
                ? null
                : () => _run(notifier.cancelMySubscription, l10n.subscriptionCancelled,
                    l10n.errorCancelSubscription),
          ),
        ),
        const SizedBox(height: ArahSpace.xl),
      ],
      ArahSectionLabel(l10n.availablePlans, symbol: 'card_membership'),
      const SizedBox(height: ArahSpace.md),
      if (state.plans.isEmpty)
        ArahCard(
          tone: ArahCardTone.outline,
          child: Text(l10n.noPlans, style: context.type.bodySm),
        ),
      for (final plan in state.plans) ...[
        _PlanCard(
          plan: plan,
          price: formatMoney(plan.priceAmount, currency: plan.currency, locale: locale),
          selected: plan.id == selected,
          onTap: () => setState(() => _selectedPlanId = plan.id),
        ),
        const SizedBox(height: ArahSpace.md),
      ],
      if (state.plans.isNotEmpty) ...[
        const SizedBox(height: ArahSpace.sm),
        ArahButton(
          label: selected == null
              ? l10n.choosePlan
              : selected == currentPlanId
                  ? l10n.currentPlan
                  : l10n.supportTerritory,
          symbol: 'favorite',
          size: ArahButtonSize.lg,
          expand: true,
          loading: _busy,
          onPressed: planToBuy == null
              ? null
              : () => _run(() => notifier.subscribeToPlan(planToBuy),
                  l10n.subscriptionActivated, l10n.errorSubscribe),
        ),
      ],
    ];
  }
}

/// Plano em card do UI kit: nome, preço grande (verde quando escolhido) e a
/// descrição com o check.
class _PlanCard extends StatelessWidget {
  const _PlanCard({
    required this.plan,
    required this.price,
    required this.selected,
    required this.onTap,
  });

  final SubscriptionPlan plan;
  final String price;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return Semantics(
      button: true,
      selected: selected,
      inMutuallyExclusiveGroup: true,
      child: ArahCard(
        glow: selected,
        onTap: onTap,
        padding: const EdgeInsets.all(ArahSpace.lg),
        borderColor: selected ? ArahColors.canopy : null,
        borderWidth: selected ? 1.5 : 1,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              crossAxisAlignment: CrossAxisAlignment.baseline,
              textBaseline: TextBaseline.alphabetic,
              children: [
                Expanded(
                  child: Text(plan.name,
                      style: context.type.cardTitle.copyWith(color: colors.onSurface)),
                ),
                Text(
                  price,
                  style: context.type.stat.copyWith(
                    color: selected ? ArahColors.canopy : colors.onSurface,
                  ),
                ),
              ],
            ),
            if (plan.description.isNotEmpty) ...[
              const SizedBox(height: ArahSpace.md),
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const ArahMaterialSymbol('check_circle',
                      size: 17, color: ArahColors.canopy, fill: 1),
                  const SizedBox(width: ArahSpace.sm),
                  Expanded(child: Text(plan.description, style: context.type.bodySm)),
                ],
              ),
            ],
          ],
        ),
      ),
    );
  }
}
