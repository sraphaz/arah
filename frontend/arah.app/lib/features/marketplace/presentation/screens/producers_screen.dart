import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/utils/money.dart';
import '../../../../core/widgets/paged_list_footer.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/local_producers.dart';
import 'product_link_screen.dart';

/// Produtores do território (FASE17): as lojas que marcaram "produzo aqui" e o que cada uma tem à venda.
class ProducersScreen extends ConsumerWidget {
  const ProducersScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    if (territoryId.isEmpty) {
      return ArahPage(
        title: l10n.producersTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }
    final producers = ref.watch(localProducersProvider(territoryId));
    final notifier = ref.read(localProducersProvider(territoryId).notifier);
    return ArahPage(
      title: l10n.producersTitle,
      body: ArahPageList(
        onRefresh: notifier.refresh,
        gap: ArahSpace.md,
        children: [
          Text(l10n.producersLead, style: context.type.bodySm),
          if (producers.items.isEmpty) _whenEmpty(l10n, producers.isLoading, producers.error, notifier.refresh),
          for (final producer in producers.items) _ProducerCard(producer: producer),
          PagedListFooter(list: producers, onRetry: notifier.refresh, onLoadMore: notifier.loadMore),
        ],
      ),
    );
  }

  /// Carregando, Mercado desligado, falha e "ninguém ainda" são coisas diferentes.
  Widget _whenEmpty(AppLocalizations l10n, bool isLoading, Object? error, VoidCallback onRetry) {
    if (isLoading) return const Center(child: CircularProgressIndicator());
    if (error is ApiException && error.statusCode == 404) {
      return ArahEmptyState(symbol: 'storefront', title: l10n.marketDisabledTitle, description: l10n.marketDisabledBody);
    }
    if (error != null) {
      return ArahErrorState(
        message: error is ApiException ? error.userMessage : l10n.errorLoad,
        retryLabel: l10n.tryAgain,
        onRetry: onRetry,
      );
    }
    return ArahEmptyState(symbol: 'eco', title: l10n.producersEmpty, description: l10n.producersEmptyHint);
  }
}

class _ProducerCard extends StatelessWidget {
  const _ProducerCard({required this.producer});

  final LocalProducer producer;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final description = producer.description?.trim() ?? '';
    return ArahCard(
      padding: const EdgeInsets.symmetric(vertical: ArahSpace.sm),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.sm),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(producer.storeName, style: context.type.cardTitle),
                if (description.isNotEmpty) Text(description, style: context.type.bodySm),
                if (producer.products.isEmpty) Text(l10n.producersNothingForSale, style: context.type.caption),
              ],
            ),
          ),
          for (final product in producer.products)
            ArahSettingsRow(
              symbol: 'eco',
              label: product.title,
              detail: _price(context, product),
              onTap: () => context.push(productPathFor(product.id, product.title)),
            ),
        ],
      ),
    );
  }

  /// "R$ 12,00 / kg"; null quando a loja não pôs preço.
  static String? _price(BuildContext context, LocalProduct product) {
    final amount = product.priceAmount;
    if (amount == null) return null;
    final price = formatMoney(amount, currency: product.currency, locale: moneyLocaleOf(context));
    final unit = product.unit?.trim() ?? '';
    return unit.isEmpty ? price : '$price / $unit';
  }
}
