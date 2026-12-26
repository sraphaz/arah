import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/theme/arah_motion.dart';
import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/widgets/arah_empty_state.dart';
import '../../../../core/widgets/arah_error_state.dart';
import '../../../../core/widgets/shimmer_skeleton.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../alerts/presentation/providers/alerts_provider.dart';
import '../../../territories/presentation/widgets/territory_selector.dart';
import '../providers/feed_context_provider.dart';
import '../providers/feed_provider.dart';
import '../../../safety/presentation/providers/safety_providers.dart';
import '../../../safety/presentation/widgets/safety_sheets.dart';
import '../widgets/feed_context_card.dart';
import '../widgets/feed_item_card.dart';
import '../widgets/feed_item_view.dart';
import '../widgets/today_strip.dart';
import '../widgets/visitor_banner.dart';
import 'post_detail_screen.dart';

/// Feed da região. Sem território: mostra seletor. Com território: feed BFF com paginação, pull-to-refresh e scroll infinito.
class FeedScreen extends ConsumerStatefulWidget {
  const FeedScreen({super.key, this.onGoToCreatePost});

  /// Navega para a aba Publicar (shell principal).
  final VoidCallback? onGoToCreatePost;

  @override
  ConsumerState<FeedScreen> createState() => _FeedScreenState();
}

class _FeedScreenState extends ConsumerState<FeedScreen> {
  final ScrollController _scrollController = ScrollController();
  static const double _loadMoreThreshold = 300;
  static const String _neighborhoodFilter = '__public_only__';

  @override
  void dispose() {
    _scrollController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final feedState = ref.watch(feedNotifierProvider(territoryId));
    final notifier = ref.read(feedNotifierProvider(territoryId).notifier);
    final filterType = ref.watch(filterFeedTypeProvider);

    if (territoryId == null || territoryId.isEmpty) {
      return Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsets.all(AppConstants.spacingMd),
            child: Text(
              l10n.chooseTerritory,
              style: Theme.of(context).textTheme.titleMedium?.copyWith(
                    color: Theme.of(context).colorScheme.onSurfaceVariant,
                  ),
            ),
          ),
          const Expanded(child: TerritorySelector()),
        ],
      );
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Padding(
          // Handoff: padding 2/18/12 + 2px embaixo da linha de chips.
          padding: const EdgeInsets.fromLTRB(18, 2, 18, 14),
          child: _FeedTypeFilterBar(
            selectedType: filterType,
            onTypeSelected: (type) {
              ref.read(filterFeedTypeProvider.notifier).state = type;
            },
          ),
        ),
        const Padding(
          padding: EdgeInsets.fromLTRB(18, 0, 18, 12),
          child: VisitorBanner(),
        ),
        Expanded(
          child: RefreshIndicator(
            onRefresh: () {
              // Os alertas oficiais do cartão, de Alertas e de Meu Território andam junto com o feed.
              ref.invalidate(officialAlertsProvider(territoryId));
              return notifier.refresh();
            },
            child: _FeedBody(
              state: feedState,
              territoryId: territoryId,
              filterType: filterType,
              neighborhoodFilterValue: _neighborhoodFilter,
              onRetry: () => notifier.refresh(),
              onLoadMore: () => notifier.loadMore(),
              onGoToCreatePost: widget.onGoToCreatePost,
              scrollController: _scrollController,
              onScrollNearBottom: () => notifier.loadMore(),
              loadMoreThreshold: _loadMoreThreshold,
            ),
          ),
        ),
      ],
    );
  }
}

class _FeedBody extends StatelessWidget {
  const _FeedBody({
    required this.state,
    required this.territoryId,
    required this.filterType,
    required this.neighborhoodFilterValue,
    required this.onRetry,
    required this.onLoadMore,
    this.scrollController,
    this.onScrollNearBottom,
    this.loadMoreThreshold = 300,
    this.onGoToCreatePost,
  });

  final FeedState state;
  final String territoryId;
  final String? filterType;
  final String neighborhoodFilterValue;
  final VoidCallback onRetry;
  final VoidCallback onLoadMore;
  final ScrollController? scrollController;
  final VoidCallback? onScrollNearBottom;
  final double loadMoreThreshold;
  final VoidCallback? onGoToCreatePost;

  @override
  Widget build(BuildContext context) {
    if (state.error != null && state.items.isEmpty) {
      final l10n = AppLocalizations.of(context)!;
      final msg = state.error is ApiException
          ? (state.error as ApiException).userMessage
          : l10n.errorLoad;
      return ArahErrorState(
        message: msg,
        retryLabel: l10n.tryAgain,
        onRetry: onRetry,
      );
    }
    if (state.isLoading && state.items.isEmpty) {
      return const SingleChildScrollView(
        physics: AlwaysScrollableScrollPhysics(),
        child: FeedSkeleton(itemCount: 5),
      );
    }
    return _FeedList(
      items: state.items,
      territoryId: territoryId,
      filterType: filterType,
      neighborhoodFilterValue: neighborhoodFilterValue,
      hasMore: state.hasMore,
      isLoadingMore: state.isLoading,
      onLoadMore: onLoadMore,
      onRetry: onRetry,
      scrollController: scrollController,
      onScrollNearBottom: onScrollNearBottom,
      loadMoreThreshold: loadMoreThreshold,
      onGoToCreatePost: onGoToCreatePost,
    );
  }
}

class _FeedList extends ConsumerStatefulWidget {
  const _FeedList({
    required this.items,
    required this.territoryId,
    required this.filterType,
    required this.neighborhoodFilterValue,
    required this.onRetry,
    this.hasMore = false,
    this.isLoadingMore = false,
    this.onLoadMore,
    this.scrollController,
    this.onScrollNearBottom,
    this.loadMoreThreshold = 300,
    this.onGoToCreatePost,
  });

  final List<dynamic> items;
  final String territoryId;
  final String? filterType;
  final String neighborhoodFilterValue;
  final VoidCallback onRetry;
  final bool hasMore;
  final bool isLoadingMore;
  final VoidCallback? onLoadMore;
  final ScrollController? scrollController;
  final VoidCallback? onScrollNearBottom;
  final double loadMoreThreshold;
  final VoidCallback? onGoToCreatePost;

  @override
  ConsumerState<_FeedList> createState() => _FeedListState();
}

class _FeedListState extends ConsumerState<_FeedList> {
  void _onScroll() {
    final controller = widget.scrollController;
    final onNearBottom = widget.onScrollNearBottom;
    if (controller == null || onNearBottom == null || !controller.hasClients)
      return;
    final pos = controller.position;
    if (pos.pixels >= pos.maxScrollExtent - widget.loadMoreThreshold) {
      onNearBottom();
    }
  }

  @override
  void initState() {
    super.initState();
    widget.scrollController?.addListener(_onScroll);
  }

  @override
  void didUpdateWidget(covariant _FeedList oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.scrollController != widget.scrollController) {
      oldWidget.scrollController?.removeListener(_onScroll);
      widget.scrollController?.addListener(_onScroll);
    }
  }

  @override
  void dispose() {
    widget.scrollController?.removeListener(_onScroll);
    super.dispose();
  }

  void _openDetail(String postId) {
    Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) =>
            PostDetailScreen(territoryId: widget.territoryId, postId: postId),
      ),
    );
  }

  Future<void> _confirmDelete(String postId) async {
    final l10n = AppLocalizations.of(context)!;
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.deletePost),
        content: Text(l10n.deletePostConfirm),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: Text(l10n.cancel)),
          FilledButton(
              onPressed: () => Navigator.pop(ctx, true),
              child: Text(l10n.delete)),
        ],
      ),
    );
    if (confirmed != true) return;
    await ref
        .read(feedNotifierProvider(widget.territoryId).notifier)
        .deletePost(postId);
  }

  void _showPostMenu(FeedItemView view) {
    showContentActionsSheet(
      context,
      ref,
      postId: view.postId,
      authorId: view.authorId,
      authorName: view.authorName,
      onDelete: view.canDelete ? () => _confirmDelete(view.postId) : null,
    );
  }

  List<dynamic> _filteredItems() {
    // Quem foi bloqueado some na hora (a API já filtra nas próximas cargas).
    final blocked = ref.watch(blockedUserIdsProvider);
    final visible = blocked.isEmpty
        ? widget.items
        : widget.items
            .where((raw) => !blocked.contains(
                FeedItemView(raw as Map<String, dynamic>?).authorId))
            .toList();
    final filterType = widget.filterType;
    if (filterType == null || filterType.isEmpty) return visible;
    return visible.where((rawItem) {
      final item = rawItem as Map<String, dynamic>;
      final post = item['post'] as Map<String, dynamic>?;
      if (filterType == widget.neighborhoodFilterValue) {
        final visibility =
            FeedItemView.normalizeVisibility(post?['visibility']?.toString());
        return visibility != 'residents_only';
      }
      final type = post?['type']?.toString().toLowerCase();
      return type == filterType.toLowerCase();
    }).toList();
  }


  @override
  Widget build(BuildContext context) {
    final items = _filteredItems();
    final hasMore = widget.hasMore;
    final isLoadingMore = widget.isLoadingMore;
    final onLoadMore = widget.onLoadMore;
    final territory = ref.watch(currentTerritoryItemProvider);
    if (items.isEmpty) {
      final l10n = AppLocalizations.of(context)!;
      return ListView(
        controller: widget.scrollController,
        physics: const AlwaysScrollableScrollPhysics(),
        children: [
          if (widget.filterType == null || widget.filterType!.isEmpty)
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 18),
              child: TodayStrip(territoryId: widget.territoryId),
            ),
          SizedBox(
            height: MediaQuery.of(context).size.height * 0.6,
            child: ArahEmptyState(
              icon: Icons.article_outlined,
              title: l10n.noPostsHere,
              description: l10n.beFirstToPost,
              actionLabel:
                  widget.onGoToCreatePost != null ? l10n.createFirstPost : null,
              onAction: widget.onGoToCreatePost,
            ),
          ),
          // Território sem posts ainda: o que já acontece nele aparece aqui.
          if (widget.filterType == null || widget.filterType!.isEmpty)
            for (final ctx in ref.watch(feedContextItemsProvider(widget.territoryId)))
              Padding(
                padding: const EdgeInsets.fromLTRB(18, 0, 18, 12),
                child: FeedContextCard(item: ctx),
              ),
          if (hasMore || isLoadingMore)
            Padding(
              padding:
                  const EdgeInsets.symmetric(vertical: AppConstants.spacingLg),
              child: Center(
                child: isLoadingMore
                    ? const CircularProgressIndicator()
                    : TextButton(
                        onPressed: onLoadMore,
                        child: Text(l10n.loadMore),
                      ),
              ),
            ),
        ],
      );
    }
    // Cartões contextuais (ADR-026): eventos, votações, compras coletivas e
    // pedidos do território entre as publicações — depois do 2º post e a cada
    // 3 posts; os que sobrarem vão no fim. Com filtro ativo, só publicações.
    final filter = widget.filterType;
    final contextItems = filter == null || filter.isEmpty
        ? ref.watch(feedContextItemsProvider(widget.territoryId))
        : const <FeedContextItem>[];
    FeedContextItem? contextAfter(int index) {
      if (contextItems.isEmpty) return null;
      final isLast = index == items.length - 1;
      if (index < 1) return isLast ? contextItems.first : null;
      if ((index - 1) % 3 == 0) {
        final slot = (index - 1) ~/ 3;
        return slot < contextItems.length ? contextItems[slot] : null;
      }
      return null;
    }

    final usedSlots = items.isEmpty ? 0 : ((items.length - 2) ~/ 3) + 1;
    final leftover = items.length < 2
        ? contextItems.skip(items.isEmpty ? 0 : 1).toList()
        : contextItems.skip(usedSlots).toList();

    return ListView(
      controller: widget.scrollController,
      physics: const AlwaysScrollableScrollPhysics(),
      // A barra inferior fica por cima do conteúdo (extendBody): soma a altura dela.
      padding: EdgeInsets.fromLTRB(
          18, 0, 18, 8 + MediaQuery.paddingOf(context).bottom),
      children: [
        // Com filtro ativo, só publicações.
        if (filter == null || filter.isEmpty) TodayStrip(territoryId: widget.territoryId),
        for (var index = 0; index < items.length; index += 1) ...[
          _buildAnimatedCard(
            context,
            item: items[index] as Map<String, dynamic>?,
            index: index,
            isLast: index == items.length - 1 && contextAfter(index) == null,
          ),
          if (contextAfter(index) case final ctx?)
            Padding(
              padding: EdgeInsets.only(
                  top: index == items.length - 1 ? 12 : 0,
                  bottom: index == items.length - 1 ? 0 : 12),
              child: FeedContextCard(item: ctx),
            ),
        ],
        if (!hasMore && !isLoadingMore)
          for (final ctx in leftover)
            Padding(
              padding: const EdgeInsets.only(top: 12),
              child: FeedContextCard(item: ctx),
            ),
        const SizedBox(height: 14),
        if (!hasMore &&
            !isLoadingMore &&
            _footerLabel(context, territory).isNotEmpty)
          Center(
            child: Text(
              _footerLabel(context, territory),
              style: ArahType.meta.copyWith(
                color: Theme.of(context).colorScheme.onSurfaceVariant,
                letterSpacing: 0.2,
              ),
              textAlign: TextAlign.center,
            ),
          ),
        if (hasMore || isLoadingMore)
          Padding(
            padding:
                const EdgeInsets.symmetric(vertical: AppConstants.spacingLg),
            child: Center(
              child: isLoadingMore
                  ? const CircularProgressIndicator()
                  : TextButton(
                      onPressed: onLoadMore,
                      child: Text(AppLocalizations.of(context)!.loadMore),
                    ),
            ),
          ),
        const SizedBox(height: 12),
      ],
    );
  }

  Widget _buildAnimatedCard(
    BuildContext context, {
    required Map<String, dynamic>? item,
    required int index,
    required bool isLast,
  }) {
    final view = FeedItemView(item);
    final postId = view.postId;
    final canDelete = view.canDelete;

    return Padding(
      padding: EdgeInsets.only(bottom: isLast ? 0 : 12),
      child: TweenAnimationBuilder<double>(
        key: ValueKey(postId.isNotEmpty ? postId : index),
        tween: Tween(begin: 0, end: 1),
        duration: ArahMotion.resolve(context, ArahMotion.normal),
        curve: ArahMotion.emphasized,
        builder: (context, value, child) => Opacity(
          opacity: value,
          child: Transform.translate(
            offset: Offset(0, 8 * (1 - value)),
            child: child,
          ),
        ),
        child: FeedItemCard(
          item: item,
          territoryId: widget.territoryId,
          onTap: postId.isEmpty ? null : () => _openDetail(postId),
          // Comentários abrem no detalhe do post, como no UI kit.
          onCommentPressed: postId.isEmpty ? null : () => _openDetail(postId),
          onMorePressed: postId.isNotEmpty &&
                  hasContentActions(ref,
                      authorId: view.authorId, canDelete: canDelete)
              ? () => _showPostMenu(view)
              : null,
        ),
      ),
    );
  }

  String _footerLabel(BuildContext context, dynamic territory) {
    final name = territory?.name?.toString();
    final members = territory?.memberCount as int?;
    if (name == null || name.isEmpty) return '';
    final l10n = AppLocalizations.of(context)!;
    if (members == null) return l10n.feedSeenAll(name);
    final locale = Localizations.localeOf(context).toLanguageTag();
    return l10n.feedSeenAllWithMembers(
      name,
      NumberFormat.decimalPattern(locale).format(members),
    );
  }
}

class _FeedTypeFilterBar extends StatelessWidget {
  const _FeedTypeFilterBar({
    required this.selectedType,
    required this.onTypeSelected,
  });

  final String? selectedType;
  final ValueChanged<String?> onTypeSelected;

  static Map<String?, String> _options(AppLocalizations l10n) => {
        null: l10n.filterAll,
        'alert': l10n.feedFilterNotices,
        '__public_only__': l10n.feedFilterNeighborhood,
      };

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final options = _options(l10n);
    return SingleChildScrollView(
      scrollDirection: Axis.horizontal,
      padding: EdgeInsets.zero,
      child: Row(
        children: options.entries.map((entry) {
          final selected =
              selectedType?.toLowerCase() == entry.key?.toLowerCase() ||
                  (selectedType == null && entry.key == null);
          return Padding(
            padding: const EdgeInsets.only(right: 8),
            child: _FeedFilterChip(
              label: entry.value,
              selected: selected,
              onTap: () => onTypeSelected(entry.key == null ? null : entry.key),
            ),
          );
        }).toList(),
      ),
    );
  }
}

class _FeedFilterChip extends StatelessWidget {
  const _FeedFilterChip({
    required this.label,
    required this.selected,
    required this.onTap,
  });

  final String label;
  final bool selected;
  final VoidCallback onTap;

  /// `Chip` do handoff (components.jsx): padding 7/13 + borda de 1px,
  /// Geist 500 13, ativo com fundo greenDim e texto verde. (O Container já
  /// soma a borda ao padding.)
  @override
  Widget build(BuildContext context) {
    // InkWell (sem splash) para o chip receber foco e ser ativado pelo teclado.
    return Semantics(
      button: true,
      selected: selected,
      child: InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(999),
      splashFactory: NoSplash.splashFactory,
      highlightColor: Colors.transparent,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 13, vertical: 7),
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(999),
          color: selected ? ArahColors.canopyDim : Colors.transparent,
          border: Border.all(
            color: selected ? Colors.transparent : ArahColors.line,
          ),
        ),
        child: Text(
          label,
          style: ArahType.chip.copyWith(color: selected ? AppDesignTokens.primary : AppDesignTokens.onSurfaceMuted),
        ),
      ),
    ),
    );
  }
}
