import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../media/presentation/media_widgets.dart';
import '../providers/feed_context_provider.dart';

/// Cartão contextual do feed (ADR-026): mesma moldura dos posts, com o tipo
/// da entidade, um bloco de domínio (data, progresso) e a ação de participar
/// com verbo próprio. Mostra quem está por trás (avatar e nome) e o toque
/// abre a própria entidade (evento, votação, projeto…), não a lista.
class FeedContextCard extends StatelessWidget {
  const FeedContextCard({super.key, required this.item});

  final FeedContextItem item;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final (label, symbol, tone, action, actionSymbol) = switch (item.kind) {
      FeedContextKind.event => (l10n.feedCtxEvent, 'event', ArahTone.event, l10n.feedCtxActParticipate, 'event'),
      FeedContextKind.voting => (l10n.feedCtxVoting, 'how_to_vote', ArahTone.alert, l10n.feedCtxActVote, 'how_to_vote'),
      FeedContextKind.groupBuy => (l10n.feedCtxGroupBuy, 'groups', ArahTone.alert, l10n.feedCtxActJoinBuy, 'groups'),
      FeedContextKind.need => (l10n.feedCtxNeed, 'volunteer_activism', ArahTone.water, l10n.feedCtxActHelp, 'volunteer_activism'),
      FeedContextKind.offer => (l10n.feedCtxOffer, 'redeem', ArahTone.canopy, l10n.feedCtxActInterest, 'redeem'),
      FeedContextKind.trade => (l10n.feedCtxTrade, 'handshake', ArahTone.canopy, l10n.feedCtxActTrade, 'handshake'),
      FeedContextKind.project => (l10n.feedCtxProject, 'forest', ArahTone.canopy, l10n.feedCtxActProject, 'volunteer_activism'),
    };
    void open() => context.push(item.route);

    final date = item.date;
    final locale = Localizations.localeOf(context).toLanguageTag();
    final subtitle = item.subtitle;
    final progress = item.progress;
    final image = item.imageUrl;
    final author = item.authorName;

    return ArahCard(
      key: ValueKey('feed-context-${item.kind.name}-${item.id}'),
      onTap: open,
      padding: const EdgeInsets.all(14),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          ArahBadge(label, tone: tone, symbol: symbol),
          const SizedBox(height: ArahSpace.md),
          if (author != null && author.trim().isNotEmpty) ...[
            Row(
              key: ValueKey('feed-context-author-${item.id}'),
              children: [
                ArahAvatar(name: author, size: 24),
                const SizedBox(width: ArahSpace.sm),
                Expanded(
                  child: Text(
                    feedContextAuthorLine(l10n, item.kind, author.trim()),
                    style: context.type.meta,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
              ],
            ),
            const SizedBox(height: ArahSpace.sm),
          ],
          if (image != null) ...[
            ClipRRect(
              key: ValueKey('feed-context-image-${item.id}'),
              borderRadius: BorderRadius.circular(ArahRadius.icon),
              child: AspectRatio(aspectRatio: 16 / 9, child: MediaImage(url: image)),
            ),
            const SizedBox(height: ArahSpace.md),
          ],
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (date != null) ...[
                ArahDateBadge(
                  day: DateFormat('dd', locale).format(date),
                  month: DateFormat.MMM(locale).format(date).replaceAll('.', ''),
                ),
                const SizedBox(width: 14),
              ],
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(item.title, style: context.type.itemTitle, maxLines: 2, overflow: TextOverflow.ellipsis),
                    if (subtitle != null && subtitle.isNotEmpty) ...[
                      const SizedBox(height: ArahSpace.xs),
                      Text(subtitle, style: context.type.meta, maxLines: 2, overflow: TextOverflow.ellipsis),
                    ],
                  ],
                ),
              ),
            ],
          ),
          if (progress != null) ...[
            const SizedBox(height: ArahSpace.md),
            ClipRRect(
              borderRadius: BorderRadius.circular(ArahRadius.pill),
              child: LinearProgressIndicator(value: progress, minHeight: 6),
            ),
            if (item.progressLabel != null) ...[
              const SizedBox(height: ArahSpace.xs),
              Text(item.progressLabel!, style: context.type.meta),
            ],
          ],
          const SizedBox(height: ArahSpace.md),
          ArahButton(
            label: action,
            symbol: actionSymbol,
            size: ArahButtonSize.sm,
            onPressed: open,
          ),
        ],
      ),
    );
  }
}

/// "Fulano organiza", "Fulana pede"… — quem está por trás do cartão.
String feedContextAuthorLine(AppLocalizations l10n, FeedContextKind kind, String name) => switch (kind) {
      FeedContextKind.event || FeedContextKind.groupBuy => l10n.feedCtxByOrganizes(name),
      FeedContextKind.need => l10n.feedCtxByAsks(name),
      FeedContextKind.offer => l10n.feedCtxByOffers(name),
      FeedContextKind.trade => l10n.feedCtxByTrades(name),
      FeedContextKind.project => l10n.feedCtxByProposes(name),
      FeedContextKind.voting => name,
    };
