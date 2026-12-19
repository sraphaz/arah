import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/utils/money.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../marketplace/data/saved_items.dart';
import '../../../marketplace/presentation/screens/product_detail_screen.dart';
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
      content = _marketContent(context, l10n);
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

  /// Aba Mercado: itens guardados pelo marcador da página do produto.
  Widget _marketContent(BuildContext context, AppLocalizations l10n) {
    final saved = ref.watch(savedItemsProvider);
    if (saved.isLoading && !saved.hasValue) {
      return const ArahListSkeleton();
    }
    if (saved.hasError && !saved.hasValue) {
      final error = saved.error;
      return ArahPageMessage(
        child: ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.read(savedItemsProvider.notifier).load(),
        ),
      );
    }
    final items = saved.valueOrNull ?? const <SavedMarketItem>[];
    if (items.isEmpty) {
      return ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'storefront',
          title: l10n.savedEmpty,
          description: l10n.savedMarketEmpty,
        ),
      );
    }
    return ArahPageList(
      children: [
        for (final item in items)
          ArahListItem(
            title: item.title,
            leading: ArahAvatar(name: item.storeName.isNotEmpty ? item.storeName : item.title, size: 42),
            subtitle: [
              if (item.storeName.isNotEmpty) item.storeName,
              if (item.priceAmount != null) formatMoney(item.priceAmount!, currency: item.currency, locale: moneyLocaleOf(context)),
              if (!item.available) l10n.marketItemUnavailable,
            ].join(' · '),
            onTap: () => Navigator.of(context).push(
              MaterialPageRoute<void>(builder: (_) => ProductDetailScreen(item: item.toSearchItem())),
            ),
          ),
      ],
    );
  }
}
