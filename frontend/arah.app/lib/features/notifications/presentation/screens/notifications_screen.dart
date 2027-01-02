import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/notification_item.dart';
import '../providers/notifications_provider.dart';

/// Lista de notificações in-app (BFF notifications), como a tela de
/// notificações do UI kit: hora relativa, "marcar todas como lidas" no
/// cabeçalho e toque que marca como lida e abre o assunto (post, evento…).
class NotificationsScreen extends ConsumerWidget {
  const NotificationsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final state = ref.watch(notificationsProvider);
    final notifier = ref.read(notificationsProvider.notifier);

    final hasUnread = state.items.any((item) => !item.isRead);

    Future<void> markAll() async {
      try {
        await notifier.markAllAsRead();
      } catch (_) {
        if (context.mounted) showErrorSnackBar(context, l10n.markAllReadError);
      }
    }

    Future<void> open(NotificationItem item) async {
      notifier.markAsRead(item);
      final route = item.route;
      if (route == null) return;
      // Telas do território (curadoria, eventos, alertas…) leem o território
      // selecionado: uma notificação de outro território troca para ele antes.
      final territoryId = item.territoryId;
      if (territoryId != null &&
          territoryId != ref.read(selectedTerritoryIdValueProvider)) {
        try {
          await ref
              .read(selectedTerritoryIdProvider.notifier)
              .setTerritoryId(territoryId);
        } catch (_) {
          // Sem gravar a troca, abre assim mesmo (o post leva o território).
        }
      }
      if (context.mounted) context.push(route);
    }

    return ArahPage(
      title: l10n.notifications,
      actions: [
        if (hasUnread)
          IconButton(
            tooltip: l10n.markAllRead,
            onPressed: markAll,
            icon: ArahMaterialSymbol('done_all',
                size: 22, color: context.appColors.primary),
          ),
      ],
      body: _body(l10n, state, notifier, open),
    );
  }

  Widget _body(
    AppLocalizations l10n,
    NotificationsState state,
    NotificationsNotifier notifier,
    void Function(NotificationItem) open,
  ) {
    if (state.error != null && state.items.isEmpty) {
      final error = state.error;
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      );
    }
    if (state.isLoading && state.items.isEmpty) {
      return const ArahListSkeleton();
    }
    if (state.items.isEmpty) {
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(
          symbol: 'notifications',
          title: l10n.noNotifications,
        ),
      );
    }

    return ArahPageList(
      onRefresh: notifier.refresh,
      children: [
        for (final item in state.items)
          _NotificationRow(item: item, onTap: () => open(item)),
        if (state.hasMore)
          Center(
            child: state.isLoading
                ? const Padding(
                    padding: EdgeInsets.all(ArahSpace.lg),
                    child: CircularProgressIndicator(),
                  )
                : TextButton(
                    onPressed: notifier.loadMore,
                    child: Text(l10n.loadMore),
                  ),
          ),
      ],
    );
  }
}

class _NotificationRow extends StatelessWidget {
  const _NotificationRow({required this.item, required this.onTap});

  final NotificationItem item;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final (symbol, tone) = switch (item.family) {
      'alert' => ('warning', ArahTone.alert),
      'event' => ('event', ArahTone.event),
      'map' || 'entity' => ('map', ArahTone.water),
      'connection' => ('group', ArahTone.canopy),
      'report' => ('flag', ArahTone.alert),
      'terms' || 'privacy' => ('article', ArahTone.neutral),
      'subscription' || 'payment' => ('verified_user', ArahTone.canopy),
      'demand' => ('volunteer_activism', ArahTone.event),
      'project' => ('forest', ArahTone.canopy),
      'delivery' => ('local_shipping', ArahTone.water),
      'groupbuy' => ('groups', ArahTone.canopy),
      'stay' => ('cottage', ArahTone.event),
      'wellness' => ('self_improvement', ArahTone.water),
      _ => ('article', ArahTone.canopy),
    };
    return ArahListItem(
      leading: ArahIconTile(symbol: symbol, tone: tone),
      title: item.title,
      subtitle: item.body,
      meta: relativeTimeLabel(context, item.createdAtUtc),
      unread: !item.isRead,
      tone: item.isRead ? ArahCardTone.outline : null,
      onTap: onTap,
    );
  }
}
