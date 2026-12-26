import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/links/app_links.dart';
import '../../../../core/links/share_link.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/app_providers.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/utils/money.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/item_feedback.dart';
import '../../data/models/marketplace_item.dart';
import '../../data/repositories/item_feedback_repository.dart';
import '../../data/saved_items.dart';
import '../../../media/data/media_item.dart';
import '../../../media/presentation/media_widgets.dart';
import '../providers/marketplace_provider.dart';
import '../widgets/product_cover.dart';
import 'product_link_screen.dart' show productPath;

final itemFeedbackRepositoryProvider = Provider<ItemFeedbackRepository>(
  (ref) => ItemFeedbackRepository(client: ref.watch(bffClientProvider)),
);

/// Avaliações de um produto (vivas enquanto o detalhe está aberto).
/// Minhas perguntas sobre o produto, com a resposta da loja.
final myItemQuestionsProvider =
    FutureProvider.autoDispose.family<List<ItemQuestion>, String>(
  (ref, itemId) => ref.watch(itemFeedbackRepositoryProvider).myQuestions(itemId),
);

final itemRatingsProvider =
    FutureProvider.autoDispose.family<ItemRatings, String>(
  (ref, itemId) => ref.watch(itemFeedbackRepositoryProvider).ratings(itemId),
);

/// Detalhe do produto: capa, preço, loja, descrição, pôr na sacola, perguntar
/// ao vendedor e as avaliações (com "Avaliar").
class ProductDetailScreen extends ConsumerWidget {
  const ProductDetailScreen({super.key, required this.item});

  final MarketplaceSearchItem item;

  Future<void> _addToCart(BuildContext context, WidgetRef ref) async {
    final l10n = AppLocalizations.of(context)!;
    try {
      await ref.read(marketplaceProvider.notifier).addToCart(item.id);
      if (context.mounted) showSuccessSnackBar(context, l10n.addedToCart);
    } catch (e) {
      if (context.mounted) {
        showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorAddToCart);
      }
    }
  }

  /// "Suas perguntas": o que perguntei sobre este produto e o que a loja respondeu.
  List<Widget> _myQuestions(BuildContext context, WidgetRef ref, String itemId) {
    final l10n = AppLocalizations.of(context)!;
    final questions = ref.watch(myItemQuestionsProvider(itemId)).valueOrNull ?? const [];
    if (questions.isEmpty) return const [];
    return [
      const SizedBox(height: ArahSpace.xl),
      ArahEyebrow(l10n.myQuestionsTitle),
      const SizedBox(height: ArahSpace.sm),
      for (final q in questions) ...[
        ArahCard(
          tone: ArahCardTone.outline,
          padding: const EdgeInsets.all(14),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(q.message ?? l10n.inquiryNoMessage, style: context.type.body),
              const SizedBox(height: ArahSpace.xs),
              Text(relativeTimeLabel(context, q.createdAt), style: context.type.caption),
              const SizedBox(height: ArahSpace.sm),
              if (q.isAnswered)
                ArahNotice(
                  symbol: 'storefront',
                  child: Text(l10n.storeReplied(q.replyMessage!), style: context.type.bodySm),
                )
              else
                Text(l10n.waitingStoreReply, style: context.type.caption),
            ],
          ),
        ),
        const SizedBox(height: ArahSpace.sm),
      ],
    ];
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final price = formatMoney(item.priceAmount,
        currency: item.currency, locale: moneyLocaleOf(context));
    final ratings = ref.watch(itemRatingsProvider(item.id));
    final isSaved = ref.watch(isItemSavedProvider(item.id));
    final selectedTerritory = ref.watch(selectedTerritoryIdValueProvider);
    final otherTerritory = item.territoryId != null &&
        selectedTerritory != null &&
        item.territoryId!.toLowerCase() != selectedTerritory.toLowerCase();

    return ArahPage(
      title: l10n.productDetailTitle,
      actions: [
        if ((item.territoryId ?? ref.watch(selectedTerritoryIdValueProvider) ?? '').isNotEmpty)
          ShareLinkButton(
            text: item.title,
            link: territoryLink(item.territoryId ?? ref.watch(selectedTerritoryIdValueProvider)!, to: productPath(item)),
          ),
        // Salvar para ver depois (aba Mercado de Salvos).
        IconButton(
          tooltip: isSaved ? l10n.marketItemUnsave : l10n.marketItemSave,
          icon: ArahMaterialSymbol(
            isSaved ? 'bookmark' : 'bookmark_border',
            size: 22,
            // Preenchido quando salvo (o símbolo sozinho é só contorno), como no card do feed.
            fill: isSaved ? 1 : 0,
            color: isSaved ? ArahColors.canopy : context.appColors.onSurfaceVariant,
          ),
          onPressed: () async {
            try {
              await ref.read(savedItemsProvider.notifier).toggle(item);
              if (context.mounted) {
                showSuccessSnackBar(context, isSaved ? l10n.marketItemUnsaved : l10n.marketItemSaved);
              }
            } catch (e) {
              if (context.mounted) {
                showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.marketItemSaveError);
              }
            }
          },
        ),
      ],
      body: ListView(
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xxl),
        children: [
          // Mais de uma foto: carrossel com visualizador; uma ou nenhuma: a capa.
          if (item.allImageUrls.length > 1)
            MediaGallery(
              key: const ValueKey('product-gallery'),
              media: [for (final url in item.allImageUrls) MediaItem(id: url, url: url)],
            )
          else
            ClipRRect(
              borderRadius: BorderRadius.circular(ArahRadius.card),
              child: SizedBox(
                height: 200,
                child: ProductCover(url: item.primaryImageUrl, iconSize: 48),
              ),
            ),
          const SizedBox(height: ArahSpace.lg),
          Text(item.title, style: context.type.displaySm),
          const SizedBox(height: ArahSpace.sm),
          // Preço e nota lado a lado quando cabem; senão, a nota desce.
          Wrap(
            spacing: ArahSpace.md,
            runSpacing: ArahSpace.xs,
            crossAxisAlignment: WrapCrossAlignment.center,
            children: [
              Text(price,
                  style: context.type.pollPercent.copyWith(color: ArahColors.canopy)),
              if (item.stockQuantity != null)
                Text(
                  item.isSoldOut ? l10n.productSoldOut : l10n.productStockLeft('${item.stockQuantity}'),
                  style: context.type.caption,
                ),
              ratings.maybeWhen(
                data: (r) => r.effectiveAverage == null
                    ? const SizedBox.shrink()
                    : RatingStars(
                        value: r.effectiveAverage!,
                        label: ratingSummaryLabel(
                          l10n,
                          NumberFormat('0.0', Localizations.localeOf(context).toLanguageTag())
                              .format(r.effectiveAverage!),
                          r.items.length,
                        ),
                      ),
                orElse: () => const SizedBox.shrink(),
              ),
            ],
          ),
          const SizedBox(height: ArahSpace.sm),
          Row(
            children: [
              ArahAvatar(name: item.storeName, size: 22),
              const SizedBox(width: ArahSpace.sm),
              Expanded(child: Text(item.storeName, style: context.type.bodySm)),
            ],
          ),
          if (item.description.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.lg),
            Text(item.description, style: context.type.body),
          ],
          const SizedBox(height: ArahSpace.xl),
          // Produto de outro território (aberto pelos Salvos): a sacola é por território.
          if (otherTerritory)
            ArahNotice(
              symbol: 'storefront',
              child: Text(l10n.productOtherTerritory, style: context.type.bodySm),
            )
          else
            ArahButton(
              label: item.isSoldOut ? l10n.productSoldOut : l10n.addToCartAction,
              symbol: 'add_shopping_cart',
              expand: true,
              onPressed: item.isSoldOut ? null : () => _addToCart(context, ref),
            ),
          const SizedBox(height: ArahSpace.sm),
          ArahButton(
            label: l10n.askSeller,
            symbol: 'forum',
            kind: ArahButtonKind.secondary,
            expand: true,
            onPressed: () => showModalBottomSheet<void>(
              context: context,
              isScrollControlled: true,
              useSafeArea: true,
              builder: (_) => AskSellerSheet(itemId: item.id),
            ),
          ),
          ..._myQuestions(context, ref, item.id),
          const SizedBox(height: ArahSpace.xl),
          Row(
            children: [
              Expanded(child: ArahEyebrow(l10n.ratingsTitle)),
              ArahButton(
                label: l10n.rateProduct,
                symbol: 'star',
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                onPressed: () => showModalBottomSheet<void>(
                  context: context,
                  isScrollControlled: true,
                  useSafeArea: true,
                  builder: (_) => RateProductSheet(itemId: item.id),
                ),
              ),
            ],
          ),
          const SizedBox(height: ArahSpace.sm),
          ratings.when(
            loading: () => const Padding(
              padding: EdgeInsets.symmetric(vertical: ArahSpace.md),
              child: Center(child: CircularProgressIndicator()),
            ),
            error: (_, __) => Text(l10n.ratingsLoadError, style: context.type.bodySm),
            data: (r) => r.items.isEmpty
                ? Text(l10n.noRatingsYet, style: context.type.bodySm)
                : Column(
                    children: [
                      for (final rating in r.items) _RatingRow(rating: rating),
                    ],
                  ),
          ),
        ],
      ),
    );
  }
}

/// "1 estrela" / "4 estrelas".
String starsLabel(AppLocalizations l10n, int count) =>
    count == 1 ? l10n.starsLabelOne : l10n.starsLabel('$count');

/// "4,5 · 1 avaliação" / "4,5 · 12 avaliações".
String ratingSummaryLabel(AppLocalizations l10n, String average, int count) =>
    count == 1
        ? l10n.ratingSummaryOne(average)
        : l10n.ratingSummary(average, '$count');

/// Estrelas cheias/vazias com um rótulo opcional ("4,5 · 12 avaliações").
class RatingStars extends StatelessWidget {
  const RatingStars({super.key, required this.value, this.label, this.size = 16});

  final double value;
  final String? label;
  final double size;

  @override
  Widget build(BuildContext context) {
    final rounded = value.round();
    final l10n = AppLocalizations.of(context)!;
    return Semantics(
      // Sem rótulo (nota de uma avaliação), o leitor de tela lê as estrelas.
      label: label ?? starsLabel(l10n, rounded),
      child: ExcludeSemantics(
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            for (var i = 1; i <= 5; i++)
              ArahMaterialSymbol(
                'star',
                size: size,
                fill: i <= rounded ? 1 : 0,
                color: i <= rounded ? ArahTone.alert.color : ArahColors.fg3,
              ),
            if (label != null) ...[
              const SizedBox(width: ArahSpace.xs),
              Text(label!, style: context.type.caption),
            ],
          ],
        ),
      ),
    );
  }
}

class _RatingRow extends StatelessWidget {
  const _RatingRow({required this.rating});

  final ItemRating rating;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: ArahSpace.md),
      child: ArahCard(
        padding: const EdgeInsets.all(ArahSpace.md),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                RatingStars(value: rating.rating.toDouble(), size: 14),
                const Spacer(),
                Text(relativeTimeLabel(context, rating.createdAt),
                    style: context.type.caption),
              ],
            ),
            if ((rating.comment ?? '').isNotEmpty) ...[
              const SizedBox(height: ArahSpace.sm),
              Text(rating.comment!, style: context.type.body),
            ],
          ],
        ),
      ),
    );
  }
}

/// Avaliar o produto: 1 a 5 estrelas e um comentário opcional. Avaliar de
/// novo troca a avaliação anterior.
class RateProductSheet extends ConsumerStatefulWidget {
  const RateProductSheet({super.key, required this.itemId});

  final String itemId;

  @override
  ConsumerState<RateProductSheet> createState() => _RateProductSheetState();
}

class _RateProductSheetState extends ConsumerState<RateProductSheet> {
  int _stars = 0;
  final _comment = TextEditingController();
  bool _sending = false;

  @override
  void dispose() {
    _comment.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = true);
    // Pegos antes da chamada: se a folha for fechada no meio, a lista do
    // detalhe (que continua aberto) ainda é atualizada.
    final repository = ref.read(itemFeedbackRepositoryProvider);
    final container = ProviderScope.containerOf(context, listen: false);
    try {
      await repository.rate(widget.itemId, rating: _stars, comment: _comment.text);
      container.invalidate(itemRatingsProvider(widget.itemId));
      if (!mounted) return;
      Navigator.of(context).pop();
      showSuccessSnackBar(context, l10n.ratingSent);
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.ratingError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.rateProduct, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.lg),
          Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              for (var i = 1; i <= 5; i++)
                IconButton(
                  tooltip: starsLabel(l10n, i),
                  onPressed: _sending ? null : () => setState(() => _stars = i),
                  icon: ArahMaterialSymbol(
                    'star',
                    size: 32,
                    fill: i <= _stars ? 1 : 0,
                    color: i <= _stars ? ArahTone.alert.color : ArahColors.fg3,
                  ),
                ),
            ],
          ),
          const SizedBox(height: ArahSpace.md),
          TextField(
            controller: _comment,
            enabled: !_sending,
            minLines: 2,
            maxLines: 4,
            maxLength: 2000,
            decoration: InputDecoration(hintText: l10n.ratingCommentHint, counterText: ''),
          ),
          const SizedBox(height: ArahSpace.md),
          ArahButton(
            label: l10n.ratingSubmit,
            symbol: 'star',
            expand: true,
            loading: _sending,
            onPressed: _stars == 0 || _sending ? null : _send,
          ),
        ],
      ),
    );
  }
}

/// Perguntar ao vendedor: a mensagem vai para a loja; se ela liberar, o
/// contato aparece aqui.
class AskSellerSheet extends ConsumerStatefulWidget {
  const AskSellerSheet({super.key, required this.itemId});

  final String itemId;

  @override
  ConsumerState<AskSellerSheet> createState() => _AskSellerSheetState();
}

class _AskSellerSheetState extends ConsumerState<AskSellerSheet> {
  final _message = TextEditingController();
  bool _sending = false;
  bool _sent = false;
  StoreContact? _contact;

  @override
  void dispose() {
    _message.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = true);
    try {
      final contact = await ref
          .read(itemFeedbackRepositoryProvider)
          .ask(widget.itemId, _message.text);
      // A pergunta nova aparece em "Suas perguntas" ao fechar.
      ref.invalidate(myItemQuestionsProvider(widget.itemId));
      if (!mounted) return;
      setState(() {
        _sending = false;
        _sent = true;
        _contact = contact;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.askSellerError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final contact = _contact;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.askSeller, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.md),
          if (_sent) ...[
            ArahNotice(
              symbol: 'check_circle',
              child: Text(l10n.askSellerSent),
            ),
            if (contact?.best != null) ...[
              const SizedBox(height: ArahSpace.md),
              Text(l10n.sellerContact, style: context.type.caption),
              const SizedBox(height: ArahSpace.xs),
              SelectableText(contact!.best!, style: context.type.title),
            ],
          ] else ...[
            TextField(
              controller: _message,
              enabled: !_sending,
              minLines: 2,
              maxLines: 5,
              maxLength: 1000,
              decoration: InputDecoration(hintText: l10n.askSellerHint, counterText: ''),
              onChanged: (_) => setState(() {}),
            ),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: l10n.send,
              symbol: 'send',
              expand: true,
              loading: _sending,
              onPressed: _message.text.trim().isEmpty || _sending ? null : _send,
            ),
          ],
        ],
      ),
    );
  }
}
