import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/notification_item.dart';
import '../providers/notifications_provider.dart';

/// Lista de notificações in-app (BFF notifications), como a tela de
/// notificações do UI kit. Puxar para atualizar; tocar marca como lida.
class NotificationsScreen extends ConsumerWidget {
  const NotificationsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final state = ref.watch(notificationsProvider);
    final notifier = ref.read(notificationsProvider.notifier);

    return ArahPage(
      title: l10n.notifications,
      body: _body(l10n, state, notifier),
    );
  }

  Widget _body(
    AppLocalizations l10n,
    NotificationsState state,
    NotificationsNotifier notifier,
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
          _NotificationRow(item: item, onTap: () => notifier.markAsRead(item)),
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
    final (symbol, tone) = switch (item.kind.toLowerCase()) {
      'alert' => ('warning', ArahTone.alert),
      'event' => ('event', ArahTone.event),
      'map' || 'entity' => ('map', ArahTone.water),
      'connection' => ('group', ArahTone.canopy),
      'post' || 'feed' => ('article', ArahTone.canopy),
      _ => ('notifications', ArahTone.canopy),
    };
    return ArahListItem(
      leading: ArahIconTile(symbol: symbol, tone: tone),
      title: item.title,
      subtitle: item.body,
      meta: DateFormat.yMMMd().add_Hm().format(item.createdAtUtc.toLocal()),
      unread: !item.isRead,
      tone: item.isRead ? ArahCardTone.outline : null,
      onTap: onTap,
    );
  }
}
