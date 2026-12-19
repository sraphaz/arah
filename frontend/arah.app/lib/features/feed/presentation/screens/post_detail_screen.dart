import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../intelligence/data/intelligence_repository.dart';
import '../../../profile/presentation/person_route.dart';
import '../../../safety/presentation/providers/safety_providers.dart';
import '../../../safety/presentation/widgets/safety_sheets.dart';
import '../../domain/feed_interaction.dart';
import '../providers/feed_provider.dart';
import '../providers/post_comments_provider.dart';
import '../widgets/feed_item_card.dart';
import '../widgets/feed_item_view.dart';

/// Busca o detalhe de um post quando ele não está no estado do feed (ex.: deep-link de pin do mapa).
final postDetailFetchProvider = FutureProvider.autoDispose
    .family<Map<String, dynamic>?, ({String territoryId, String postId})>((ref, key) async {
  final repo = ref.watch(feedRepositoryProvider);
  return repo.getPost(postId: key.postId, territoryId: key.territoryId);
});

/// Detalhe de um post (`PostDetailScreen` do UI kit): o card do post, a
/// conversa ("N comentários") e o campo de comentar fixo embaixo.
///
/// Se o post estiver no feed carregado, usa o item "vivo" (curtir e
/// compartilhar pelo feed); senão (deep-link), busca por id e mostra em leitura.
class PostDetailScreen extends ConsumerStatefulWidget {
  const PostDetailScreen({super.key, required this.territoryId, required this.postId});

  final String territoryId;
  final String postId;

  @override
  ConsumerState<PostDetailScreen> createState() => _PostDetailScreenState();
}

class _PostDetailScreenState extends ConsumerState<PostDetailScreen> {
  final _controller = TextEditingController();
  bool _wasInFeed = false;

  PostCommentsKey get _key =>
      (territoryId: widget.territoryId, postId: widget.postId);

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Map<String, dynamic>? _findInFeed() {
    final state = ref.watch(feedNotifierProvider(widget.territoryId));
    for (final raw in state.items) {
      if (raw is! Map<String, dynamic>) continue;
      if (FeedItemView(raw).postId == widget.postId) return raw;
    }
    return null;
  }

  Future<void> _send() async {
    final l10n = AppLocalizations.of(context)!;
    try {
      await ref.read(postCommentsProvider(_key).notifier).submit(_controller.text);
      _controller.clear();
    } catch (e) {
      if (mounted) showErrorSnackBar(context, apiMessageOf(e) ?? l10n.errorComment);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final feedItem = _findInFeed();

    if (feedItem != null) {
      _wasInFeed = true;
      final view = FeedItemView(feedItem);
      return ArahPage(
        title: l10n.postDetailTitle,
        actions: _actions(view, canDelete: view.canDelete),
        body: _thread(feedItem, interactive: true),
      );
    }

    // Estava no feed e sumiu (ex.: excluído) → fecha.
    if (_wasInFeed) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted && Navigator.of(context).canPop()) Navigator.of(context).pop();
      });
      return ArahPage(title: l10n.postDetailTitle, body: const SizedBox.shrink());
    }

    // Não está no feed (deep-link): busca por id e mostra em leitura.
    final fetchAsync = ref.watch(postDetailFetchProvider(_key));
    final fetched = fetchAsync.valueOrNull;
    return ArahPage(
      title: l10n.postDetailTitle,
      actions: fetched == null
          ? null
          : _actions(FeedItemView(fetched), canDelete: false),
      body: fetchAsync.when(
        data: (item) => item == null
            ? ArahPageMessage(
                child: ArahEmptyState(symbol: 'article', title: l10n.postNotFound),
              )
            : _thread(item, interactive: false),
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (err, _) => ArahPageMessage(
          child: ArahErrorState(
            message: err is ApiException ? err.userMessage : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: () => ref.invalidate(postDetailFetchProvider(_key)),
          ),
        ),
      ),
    );
  }

  /// "⋯" do post: apagar (se puder), denunciar e bloquear o autor.
  List<Widget> _actions(FeedItemView view, {required bool canDelete}) {
    if (!hasContentActions(ref, authorId: view.authorId, canDelete: canDelete)) {
      return const [];
    }
    return [
      IconButton(
        icon: const Icon(Icons.more_horiz),
        tooltip: AppLocalizations.of(context)!.moreActions,
        onPressed: () => showContentActionsSheet(
          context,
          ref,
          postId: view.postId,
          authorId: view.authorId,
          authorName: view.authorName,
          onDelete: canDelete ? _confirmDelete : null,
          onBlocked: () {
            if (mounted && Navigator.of(context).canPop()) {
              Navigator.of(context).pop();
            }
          },
        ),
      ),
    ];
  }

  Widget _thread(Map<String, dynamic> item, {required bool interactive}) {
    final l10n = AppLocalizations.of(context)!;
    final comments = ref.watch(postCommentsProvider(_key));
    final blocked = ref.watch(blockedUserIdsProvider);
    final visibleComments =
        comments.items.where((c) => !blocked.contains(c.authorId)).toList();
    final notifier = ref.read(postCommentsProvider(_key).notifier);
    final counts = FeedPostCounts.fromJson(item['counts'] as Map<String, dynamic>?);
    final total = counts.comments > comments.items.length
        ? counts.comments
        : comments.items.length;

    final children = <Widget>[
      FeedItemCard(
        item: item,
        territoryId: widget.territoryId,
        interactive: interactive,
      ),
      // Alerta da inteligência territorial: o cartão já traz o painel com "Ver alerta"; o botão fica
      // só enquanto a lista dos alertas não chegou (ou não trouxe este).
      if (FeedItemView(item).isIntelligenceAlert &&
          !(ref.watch(territoryIntelligenceAlertsProvider(widget.territoryId)).valueOrNull ?? const [])
              .any((a) => a.postId == FeedItemView(item).postId)) ...[
        const SizedBox(height: ArahSpace.md),
        ArahButton(
          key: const Key('open-intelligence-alert'),
          label: l10n.intelligenceOpenAlert,
          symbol: 'verified',
          kind: ArahButtonKind.ghost,
          expand: true,
          onPressed: () => context.push(Uri(
            path: '/intelligence/alert',
            queryParameters: {'postId': FeedItemView(item).postId, 'territoryId': widget.territoryId},
          ).toString()),
        ),
      ],
      const SizedBox(height: 22),
      ArahEyebrow(total == 1 ? l10n.commentsOne : l10n.commentsCount('$total')),
      const SizedBox(height: 14),
    ];

    if (visibleComments.isEmpty) {
      if (comments.isLoading) {
        children.add(const Padding(
          padding: EdgeInsets.symmetric(vertical: ArahSpace.xl),
          child: Center(child: CircularProgressIndicator()),
        ));
      } else if (comments.error != null) {
        children.add(ArahErrorState(
          message: apiMessageOf(comments.error) ?? l10n.errorLoadComments,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.load,
        ));
      } else {
        children.add(Padding(
          padding: const EdgeInsets.symmetric(vertical: ArahSpace.md),
          child: Text(l10n.noCommentsYet, style: context.type.bodySm),
        ));
      }
    } else {
      for (final comment in visibleComments) {
        children
          ..add(ArahCommentRow(
            name: comment.authorName,
            avatarUrl: comment.authorAvatarUrl,
            time: relativeTimeLabel(context, comment.createdAtUtc),
            body: comment.content,
            moreTooltip: l10n.moreActions,
            onAuthorTap: comment.authorId.isNotEmpty
                ? () => context.push(
                    personProfileRoute(comment.authorId, name: comment.authorName))
                : null,
            authorTapLabel: l10n.viewProfileOf(comment.authorName),
            onMore: hasContentActions(ref, authorId: comment.authorId)
                ? () => showContentActionsSheet(
                      context,
                      ref,
                      authorId: comment.authorId,
                      authorName: comment.authorName,
                    )
                : null,
          ))
          ..add(const SizedBox(height: 16));
      }
    }
    // Fora do vazio/não vazio: se os carregados forem todos de contas
    // bloqueadas, ainda dá para buscar os próximos.
    if (comments.hasMore && (visibleComments.isNotEmpty || !comments.isLoading)) {
      children.add(Center(
        child: ArahButton(
          label: l10n.loadMore,
          kind: ArahButtonKind.ghost,
          size: ArahButtonSize.sm,
          onPressed: comments.isLoading ? null : notifier.loadMore,
        ),
      ));
    }

    return Column(
      children: [
        Expanded(
          child: RefreshIndicator(
            onRefresh: notifier.load,
            child: ListView(
              physics: const AlwaysScrollableScrollPhysics(),
              padding: const EdgeInsets.fromLTRB(
                  ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xl),
              children: children,
            ),
          ),
        ),
        ArahComposer(
          controller: _controller,
          hint: l10n.commentHint,
          sendLabel: l10n.send,
          sending: comments.isSubmitting,
          onSend: _send,
        ),
      ],
    );
  }

  Future<void> _confirmDelete() async {
    final l10n = AppLocalizations.of(context)!;
    final notifier = ref.read(feedNotifierProvider(widget.territoryId).notifier);
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.deletePost),
        content: Text(l10n.deletePostConfirm),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: Text(l10n.delete)),
        ],
      ),
    );
    if (confirmed != true) return;
    try {
      await notifier.deletePost(widget.postId);
      // O build reage à remoção do item no estado e fecha a tela.
    } catch (e) {
      if (mounted) {
        showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorLoad);
      }
    }
  }
}
