import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../safety/presentation/providers/safety_providers.dart';
import '../../data/models/chat_models.dart';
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
    // A aba guardada no provider (que a top bar mantém vivo) decide onde começa.
    _tabController = TabController(
      length: 3,
      vsync: this,
      initialIndex: ref.read(chatListProvider).tab.index,
    );
    _tabController.addListener(_onTabChanged);
  }

  void _onTabChanged() {
    if (_tabController.indexIsChanging) return;
    final tab = ChatListTab.values[_tabController.index];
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
          Tab(text: l10n.directTab),
          Tab(text: l10n.channelsTab),
          Tab(text: l10n.groupsTab),
        ],
      ),
      floatingActionButton: _tabController.index == 2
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
    if (state.isLoading && state.activeIsEmpty) {
      return const ArahListSkeleton();
    }
    if (state.error != null && state.activeIsEmpty) {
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
    if (state.tab == ChatListTab.direct) {
      return _DirectInbox(state: state, notifier: notifier);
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
            onTap: () async {
              await context.push(
                  '/chat/${conversation.id}?title=${Uri.encodeComponent(conversation.name)}');
              // Na volta, prévia, hora e não lidas já refletem a conversa.
              await notifier.refresh();
            },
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

/// Conversas diretas no estilo do `ChatListScreen` do UI kit: avatar, nome,
/// hora, última mensagem e o ponto de não lida.
class _DirectInbox extends ConsumerWidget {
  const _DirectInbox({required this.state, required this.notifier});

  final ChatListState state;
  final ChatListNotifier notifier;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final blocked = ref.watch(blockedUserIdsProvider);
    final items = state.direct.where((d) => !blocked.contains(d.otherUserId)).toList();
    if (items.isEmpty && !state.directHasMore) {
      return ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(
          symbol: 'forum',
          title: l10n.noDirectMessages,
          description: l10n.noDirectMessagesHint,
        ),
      );
    }
    return ArahPageList(
      onRefresh: notifier.refresh,
      gap: 0,
      children: [
        for (final item in items)
          DirectInboxRow(
            item: item,
            onTap: () async {
              await context.push(
                  '/chat/${item.conversationId}?title=${Uri.encodeComponent(item.otherDisplayName)}');
              await notifier.refresh();
            },
          ),
        // Conversas mais antigas vêm em páginas.
        if (state.directHasMore)
          Padding(
            padding: const EdgeInsets.symmetric(vertical: ArahSpace.sm),
            child: Center(
              child: ArahButton(
                label: l10n.loadMore,
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                onPressed: state.isLoadingMoreDirect ? null : notifier.loadMoreDirect,
              ),
            ),
          ),
      ],
    );
  }
}

/// Linha da caixa de entrada de DMs.
class DirectInboxRow extends StatelessWidget {
  const DirectInboxRow({super.key, required this.item, required this.onTap});

  final DirectConversation item;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    final name = item.otherDisplayName.isEmpty ? l10n.someone : item.otherDisplayName;
    final preview = item.lastPreview == null || item.lastPreview!.isEmpty
        ? l10n.directNewConversation
        : (item.lastMessageIsMine ? l10n.directYouPrefix(item.lastPreview!) : item.lastPreview!);
    final time = item.lastMessageAt == null ? '' : relativeTimeLabel(context, item.lastMessageAt);
    return Semantics(
      button: true,
      label: item.hasUnread ? l10n.directUnreadLabel(name) : name,
      child: InkWell(
        onTap: onTap,
        child: Container(
          padding: const EdgeInsets.symmetric(vertical: ArahSpace.md, horizontal: ArahSpace.xs),
          decoration: BoxDecoration(
            border: Border(bottom: BorderSide(color: colors.outlineSubtle)),
          ),
          child: Row(
            children: [
              ArahAvatar(name: name, size: 48),
              const SizedBox(width: 13),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        Expanded(
                          child: Text(name,
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: context.type.name.copyWith(color: colors.onSurface)),
                        ),
                        if (time.isNotEmpty)
                          Text(time,
                              style: context.type.caption.copyWith(
                                  color: item.hasUnread ? colors.primary : null)),
                      ],
                    ),
                    const SizedBox(height: ArahSpace.xxs),
                    Row(
                      children: [
                        Expanded(
                          child: Text(
                            preview,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: item.hasUnread
                                ? context.type.bodySm.copyWith(
                                    color: colors.onSurface, fontWeight: FontWeight.w500)
                                : context.type.bodySm,
                          ),
                        ),
                        if (item.hasUnread) ...[
                          const SizedBox(width: ArahSpace.sm),
                          Container(
                            width: 10,
                            height: 10,
                            decoration: BoxDecoration(
                              color: colors.primary,
                              shape: BoxShape.circle,
                            ),
                          ),
                        ],
                      ],
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
