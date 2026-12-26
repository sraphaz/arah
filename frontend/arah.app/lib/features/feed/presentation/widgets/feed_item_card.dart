import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/links/app_links.dart';
import '../../../../core/links/share_link.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../alerts/data/models/official_alert.dart';
import '../../../alerts/presentation/providers/alerts_provider.dart';
import '../../../alerts/presentation/widgets/official_alert_panel.dart';
import '../../../intelligence/data/intelligence_repository.dart';
import '../../../intelligence/presentation/widgets/intelligence_alert_panel.dart';
import '../../../profile/presentation/person_route.dart';
import '../../domain/feed_interaction.dart';
import '../providers/feed_provider.dart';
import '../providers/saved_posts_provider.dart';
import 'feed_item_view.dart';
import 'feed_post_card.dart';

/// Link de um post público.
String postLink(String territoryId, String postId) => territoryLink(
      territoryId,
      to: Uri(path: '/post', queryParameters: {'territoryId': territoryId, 'postId': postId}).toString(),
    );

/// [FeedPostCard] montado a partir de um item do feed, com curtir,
/// compartilhar e salvar ligados. O feed e o detalhe do post usam o mesmo.
class FeedItemCard extends ConsumerWidget {
  const FeedItemCard({
    super.key,
    required this.item,
    required this.territoryId,
    this.onTap,
    this.onCommentPressed,
    this.onMorePressed,
    this.interactive = true,
  });

  final Map<String, dynamic>? item;
  final String territoryId;
  final VoidCallback? onTap;
  final VoidCallback? onCommentPressed;
  final VoidCallback? onMorePressed;

  /// Sem o item no feed (deep-link), curtir e compartilhar ficam desligados.
  final bool interactive;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final view = FeedItemView(item);
    final postId = view.postId;
    final title =
        view.title ?? AppLocalizations.of(context)!.postDefaultTitle;
    final counts =
        FeedPostCounts.fromJson(item?['counts'] as Map<String, dynamic>?);
    final interactions = FeedUserInteractions.fromJson(
      item?['userInteractions'] as Map<String, dynamic>?,
    );
    final saved = ref.watch(savedPostsProvider);
    final isSaved = saved.any((p) => p.postId == postId);
    final canInteract = interactive && postId.isNotEmpty;
    FeedNotifier notifier() =>
        ref.read(feedNotifierProvider(territoryId).notifier);

    // Alerta verificado (inteligência territorial): o post ganha o painel com gravidade, validade e
    // fonte, e o texto fica só com o resumo. Enquanto os alertas não chegam, mostra o post como veio.
    TerritorialAlert? alert;
    if (view.isIntelligenceAlert && territoryId.isNotEmpty) {
      final alerts = ref.watch(territoryIntelligenceAlertsProvider(territoryId)).valueOrNull ?? const [];
      for (final a in alerts) {
        if (a.postId == postId) alert = a;
      }
    }

    // Aviso oficial: no feed fica o resumo com grau, prazo e fonte; o texto inteiro só no detalhe
    // (sem [onTap]).
    OfficialAlert? official;
    if (view.isOfficialAlert && territoryId.isNotEmpty) {
      final open = ref.watch(officialAlertsProvider(territoryId)).valueOrNull?.items ?? const <OfficialAlert>[];
      for (final a in open) {
        if (a.postId == postId) official = a;
      }
    }
    final condensed = view.isOfficialAlert && onTap != null;

    return FeedPostCard(
      title: title,
      authorName: view.authorName ?? title,
      authorInitial: view.authorName,
      authorHandle: view.authorHandle,
      authorRole: view.authorRole,
      authorAvatarUrl: view.authorAvatarUrl,
      authorAvatarColor: view.authorAvatarColor,
      timeLabel: view.timeLabel(context),
      content: condensed
          ? officialAlertSummary(view.content)
          : alert == null
              ? view.content
              : alertPostSummary(view.content, summary: alert.summary),
      panel: official != null
          ? OfficialAlertPanel(alert: official, onOpen: onTap)
          : alert == null
          ? null
          : IntelligenceAlertPanel(
              alert: alert,
              onOpen: () => context.push(Uri(
                path: '/intelligence/alert',
                queryParameters: {'id': alert!.id, 'territoryId': territoryId},
              ).toString()),
            ),
      type: FeedPostCard.typeFromString(view.type),
      visibilityLabel: view.visibilityLabel(context),
      likeCount: counts.likes,
      commentCount: counts.comments,
      shareCount: counts.shares,
      isLiked: interactions.liked,
      isShared: interactions.shared,
      isSaved: isSaved,
      mediaUrls: view.mediaUrls,
      isPinned: view.isPinned,
      onTap: onTap,
      onAuthorTap: _authorTap(context, ref, view),
      onMorePressed: onMorePressed,
      onLikePressed: canInteract
          ? () => notifier()
              .interact(postId: postId, action: FeedInteractionAction.like)
          : null,
      onCommentPressed: onCommentPressed,
      // Só o que é público tem link: post de moradores não sai do app.
      onSharePressed: postId.isEmpty || territoryId.isEmpty || view.isResidentsOnly
          ? null
          : () async {
              final shared = await shareLink(context, text: title, link: postLink(territoryId, postId));
              if (!shared || !canInteract || !context.mounted) return;
              try {
                await notifier().interact(postId: postId, action: FeedInteractionAction.share);
              } catch (_) {
                // O contador é secundário: o link já saiu.
              }
            },
      onSavePressed: postId.isEmpty
          ? null
          : () => ref.read(savedPostsProvider.notifier).toggle(
                SavedPost(
                  postId: postId,
                  territoryId: territoryId,
                  title: title,
                  authorName: view.authorName,
                  savedAt: DateTime.now().toUtc(),
                ),
              ),
    );
  }

  /// Abre o perfil de quem postou; sem id do autor, nada a abrir.
  VoidCallback? _authorTap(BuildContext context, WidgetRef ref, FeedItemView view) {
    final id = view.authorId?.trim() ?? '';
    if (id.isEmpty) return null;
    return () => context.push(personProfileRoute(id, name: view.authorName));
  }
}
