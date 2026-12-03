import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../providers/chat_provider.dart';

class ChatListScreen extends ConsumerStatefulWidget {
  const ChatListScreen({super.key});

  @override
  ConsumerState<ChatListScreen> createState() => _ChatListScreenState();
}

class _ChatListScreenState extends ConsumerState<ChatListScreen> with SingleTickerProviderStateMixin {
  late final TabController _tabController;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
    _tabController.addListener(_onTabChanged);
  }

  void _onTabChanged() {
    if (_tabController.indexIsChanging) return;
    final tab = _tabController.index == 0 ? ChatListTab.channels : ChatListTab.groups;
    ref.read(chatListProvider.notifier).setTab(tab);
    setState(() {});
  }

  @override
  void dispose() {
    _tabController.removeListener(_onTabChanged);
    _tabController.dispose();
    super.dispose();
  }

  Future<void> _showCreateGroupDialog() async {
    final l10n = AppLocalizations.of(context)!;
    final nameController = TextEditingController();
    await showDialog<void>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.newGroup),
        content: TextField(
          controller: nameController,
          decoration: InputDecoration(
            labelText: l10n.groupName,
          ),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: Text(l10n.cancel)),
          FilledButton(
            onPressed: () async {
              final name = nameController.text.trim();
              if (name.isEmpty) return;
              try {
                final group = await ref.read(chatListProvider.notifier).createGroup(name);
                if (ctx.mounted) {
                  Navigator.pop(ctx);
                  showSuccessSnackBar(context, l10n.groupCreated);
                  if (mounted) {
                    context.push('/chat/${group.id}?title=${Uri.encodeComponent(group.name)}');
                  }
                }
              } catch (e) {
                if (ctx.mounted) {
                  showErrorSnackBar(
                    ctx,
                    e is ApiException ? e.userMessage : l10n.errorCreateGroup,
                  );
                }
              }
            },
            child: Text(l10n.create),
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final state = ref.watch(chatListProvider);
    final notifier = ref.read(chatListProvider.notifier);

    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.chat,
        body: ArahEmptyState(symbol: 'forum', title: l10n.chooseTerritoryFirst),
      );
    }

    return ArahPage(
      title: l10n.chat,
      bottom: TabBar(
        controller: _tabController,
        tabs: [
          Tab(text: l10n.channelsTab),
          Tab(text: l10n.groupsTab),
        ],
      ),
      floatingActionButton: _tabController.index == 1
          ? FloatingActionButton(
              onPressed: _showCreateGroupDialog,
              tooltip: l10n.newGroup,
              child: const Icon(Icons.group_add_outlined),
            )
          : null,
      body: Padding(
        padding: const EdgeInsets.only(top: ArahSpace.md),
        child: _buildBody(context, state, notifier),
      ),
    );
  }

  Widget _buildBody(
    BuildContext context,
    ChatListState state,
    ChatListNotifier notifier,
  ) {
    final l10n = AppLocalizations.of(context)!;
    final channels = state.tab == ChatListTab.channels;
    if (state.isLoading && state.activeItems.isEmpty) {
      return const ArahListSkeleton();
    }
    if (state.error != null && state.activeItems.isEmpty) {
      final error = state.error;
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahErrorState(
          message: error is ApiException
              ? error.userMessage
              : l10n.errorLoadConversations,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      );
    }
    if (state.activeItems.isEmpty) {
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(
          symbol: channels ? 'forum' : 'groups',
          title: channels ? l10n.noChannelsAvailable : l10n.noGroupsYet,
        ),
      );
    }
    return ArahPageList(
      onRefresh: notifier.refresh,
      children: [
        for (final conversation in state.activeItems)
          ArahListItem(
            leading: ArahIconTile(
              symbol: channels ? 'forum' : 'groups',
              tone: channels ? ArahTone.canopy : ArahTone.event,
            ),
            title: conversation.name,
            subtitle: _conversationMeta(
                l10n, conversation.kind, conversation.status),
            unread: conversation.unreadCount > 0,
            trailing: const ArahChevron(),
            onTap: () => context.push(
                '/chat/${conversation.id}?title=${Uri.encodeComponent(conversation.name)}'),
          ),
      ],
    );
  }
}

/// Tipo e situação da conversa em texto de gente, não o enum da API.
String _conversationMeta(AppLocalizations l10n, String kind, String status) {
  final kindLabel = switch (kind.toUpperCase()) {
    'GROUP' => l10n.chatKindGroup,
    'DIRECT' || 'DM' => l10n.chatKindDirect,
    _ => l10n.chatKindChannel,
  };
  return status.toUpperCase() == 'ARCHIVED'
      ? '$kindLabel · ${l10n.chatStatusArchived}'
      : kindLabel;
}
