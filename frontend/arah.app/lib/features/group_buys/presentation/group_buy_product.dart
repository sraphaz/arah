import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/paged_list_footer.dart';
import '../../../l10n/app_localizations.dart';
import '../../marketplace/data/local_producers.dart';
import '../../marketplace/presentation/widgets/local_product_price.dart';
import '../data/group_buy.dart';

/// O que a pessoa escolheu no catálogo: o produto ligado à compra e a unidade em que a loja o vende.
typedef PickedGroupBuyProduct = ({GroupBuyProduct product, String? unit});

/// No formulário: de qual produto do catálogo de produtores é a compra (opcional).
class GroupBuyProductField extends StatelessWidget {
  const GroupBuyProductField({
    super.key,
    required this.territoryId,
    required this.value,
    required this.onChanged,
    this.enabled = true,
  });

  final String territoryId;
  final GroupBuyProduct? value;

  /// Null quando a pessoa tira o produto.
  final ValueChanged<PickedGroupBuyProduct?> onChanged;
  final bool enabled;

  Future<void> _pick(BuildContext context) async {
    final picked = await showModalBottomSheet<PickedGroupBuyProduct>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => _ProductPicker(territoryId: territoryId),
    );
    if (picked != null) onChanged(picked);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final product = value;
    return ArahListItem(
      leading: const ArahIconTile(symbol: 'eco', size: 36),
      title: product?.title ?? l10n.groupBuyProductPick,
      subtitle: product == null ? l10n.groupBuyProductPickHint : l10n.groupBuyProductFrom(product.storeName),
      trailing: product == null
          ? const ArahChevron()
          : ArahIconButton(
              symbol: 'close',
              tooltip: l10n.groupBuyProductRemove,
              onPressed: enabled ? () => onChanged(null) : null,
            ),
      onTap: enabled ? () => _pick(context) : null,
    );
  }
}

class _ProductPicker extends ConsumerWidget {
  const _ProductPicker({required this.territoryId});

  final String territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final producers = ref.watch(localProducersProvider(territoryId));
    final notifier = ref.read(localProducersProvider(territoryId).notifier);
    final withProducts = producers.items.where((p) => p.products.isNotEmpty);
    return ListView(
      shrinkWrap: true,
      padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
      children: [
        Text(l10n.producersTitle, style: context.type.cardTitle),
        const SizedBox(height: ArahSpace.md),
        if (producers.items.isEmpty && producers.isLoading)
          const Center(child: CircularProgressIndicator())
        else if (producers.items.isEmpty && producers.error != null)
          ArahErrorState(
            message: producers.error is ApiException ? (producers.error! as ApiException).userMessage : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: notifier.refresh,
          )
        else if (withProducts.isEmpty && !producers.hasMore)
          ArahEmptyState(symbol: 'eco', title: l10n.producersNothingForSale, description: l10n.producersEmptyHint),
        for (final producer in withProducts) ...[
          ArahSettingsGroup(
            title: producer.storeName,
            children: [
              for (final product in producer.products)
                ArahSettingsRow(
                  symbol: 'eco',
                  label: product.title,
                  detail: localProductPrice(context, product),
                  onTap: () => Navigator.of(context).pop<PickedGroupBuyProduct>((
                    product: GroupBuyProduct(id: product.id, title: product.title, storeName: producer.storeName),
                    unit: product.unit,
                  )),
                ),
            ],
          ),
          const SizedBox(height: ArahSpace.md),
        ],
        PagedListFooter(list: producers, onRetry: notifier.refresh, onLoadMore: notifier.loadMore),
      ],
    );
  }
}
