import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../providers/saved_posts_provider.dart';
import '../widgets/feed_item_view.dart';

enum _SavedTab { posts, market }

/// Salvos (`SavedScreen` do UI kit): posts guardados pelo marcador do card e,
/// numa segunda aba, os itens do mercado.
class SavedScreen extends ConsumerStatefulWidget {
  const SavedScreen({super.key});

  @override
  ConsumerState<SavedScreen> createState() => _SavedScreenState();
}

class _SavedScreenState extends ConsumerState<SavedScreen> {
  _SavedTab _tab = _SavedTab.posts;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final saved = ref.watch(savedPostsProvider);

    final Widget content;
    if (_tab == _SavedTab.market) {
      content = ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'storefront',
          title: l10n.savedEmpty,
          description: l10n.savedMarketEmpty,
        ),
      );
    } else if (saved.isEmpty) {
      content = ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'bookmark',
          title: l10n.savedEmpty,
          description: l10n.savedEmptyHint,
        ),
      );
    } else {
      content = ArahPageList(
        children: [
          for (final post in saved)
            ArahListItem(
              title: post.title,
              leading: ArahAvatar(name: post.authorName ?? post.title, size: 42),
              subtitle: [
                if (post.authorName != null) post.authorName!,
                relativeTimeLabel(context, post.savedAt),
              ].join(' · '),
              onTap: () => context.push(
                '/post?territoryId=${Uri.encodeComponent(post.territoryId)}'
                '&postId=${Uri.encodeComponent(post.postId)}',
              ),
              trailing: ArahIconButton(
                symbol: 'bookmark',
                tooltip: l10n.savedRemove,
                color: ArahColors.canopy,
                onPressed: () =>
                    ref.read(savedPostsProvider.notifier).toggle(post),
              ),
            ),
        ],
      );
    }

    return ArahPage(
      title: l10n.saved,
      body: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(
                ArahSpace.page, 0, ArahSpace.page, ArahSpace.md),
            child: ArahSegmented<_SavedTab>(
              value: _tab,
              onChanged: (tab) => setState(() => _tab = tab),
              options: [
                (_SavedTab.posts, l10n.savedTabPosts, 'article', ArahTone.canopy),
                (_SavedTab.market, l10n.savedTabMarket, 'storefront', ArahTone.canopy),
              ],
            ),
          ),
          Expanded(child: content),
        ],
      ),
    );
  }
}
