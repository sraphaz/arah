import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/app_providers.dart';
import '../../../../core/utils/money.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/store_activity.dart';
import '../../data/models/store_product.dart';
import '../../data/repositories/store_activity_repository.dart';

final storeActivityRepositoryProvider = Provider<StoreActivityRepository>(
  (ref) => StoreActivityRepository(client: ref.watch(bffClientProvider)),
);

final storeSalesProvider = FutureProvider.autoDispose.family<List<SellerSale>, String>(
  (ref, territoryId) => ref.watch(storeActivityRepositoryProvider).sales(territoryId),
);

final receivedInquiriesProvider =
    FutureProvider.autoDispose.family<List<ReceivedInquiry>, String>(
  (ref, territoryId) =>
      ref.watch(storeActivityRepositoryProvider).receivedInquiries(territoryId),
);

/// Vendas recentes e perguntas recebidas, na aba Minha loja.
class StoreActivitySection extends ConsumerWidget {
  const StoreActivitySection({
    super.key,
    required this.territoryId,
    required this.products,
    this.limit = 5,
  });

  final String territoryId;

  /// Para dar nome ao produto de cada pergunta.
  final List<StoreProduct> products;
  final int limit;

  static (String, ArahTone) statusOf(AppLocalizations l10n, String status) =>
      switch (status.toLowerCase()) {
        'paid' => (l10n.saleStatusPaid, ArahTone.canopy),
        'readyforpayout' => (l10n.saleStatusReady, ArahTone.canopy),
        'processingpayout' => (l10n.saleStatusProcessing, ArahTone.water),
        'failed' => (l10n.saleStatusFailed, ArahTone.danger),
        'canceled' || 'cancelled' => (l10n.saleStatusCanceled, ArahTone.neutral),
        _ => (l10n.saleStatusPending, ArahTone.event),
      };

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final sales = ref.watch(storeSalesProvider(territoryId));
    final inquiries = ref.watch(receivedInquiriesProvider(territoryId));
    final titles = {for (final p in products) p.id: p.title};
    final locale = moneyLocaleOf(context);

    Widget message(String text) => ArahCard(
          tone: ArahCardTone.outline,
          child: Text(text, style: context.type.bodySm),
        );

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahSectionLabel(l10n.storeSalesTitle, symbol: 'payments'),
        const SizedBox(height: ArahSpace.md),
        sales.when(
          loading: () => const Center(child: CircularProgressIndicator()),
          error: (_, __) => message(l10n.storeSalesError),
          data: (list) => list.isEmpty
              ? message(l10n.storeSalesEmpty)
              : Column(
                  children: [
                    for (final sale in list.take(limit)) ...[
                      Builder(builder: (context) {
                        final (label, tone) = statusOf(l10n, sale.status);
                        return ArahListItem(
                          leading: ArahIconTile(symbol: 'shopping_basket', tone: tone),
                          title: formatMoney(sale.netAmountInCents / 100.0,
                              currency: sale.currency, locale: locale),
                          subtitle: sale.platformFeeInCents > 0
                              ? l10n.saleFeeLine(
                                  label,
                                  formatMoney(sale.platformFeeInCents / 100.0,
                                      currency: sale.currency, locale: locale))
                              : label,
                          meta: relativeTimeLabel(context, sale.createdAt),
                          tone: ArahCardTone.outline,
                        );
                      }),
                      const SizedBox(height: ArahSpace.sm),
                    ],
                  ],
                ),
        ),
        const SizedBox(height: ArahSpace.xl),
        ArahSectionLabel(l10n.receivedInquiriesTitle, symbol: 'forum'),
        const SizedBox(height: ArahSpace.md),
        inquiries.when(
          loading: () => const Center(child: CircularProgressIndicator()),
          error: (_, __) => message(l10n.receivedInquiriesError),
          data: (list) => list.isEmpty
              ? message(l10n.receivedInquiriesEmpty)
              : Column(
                  children: [
                    for (final inquiry in list.take(limit)) ...[
                      ArahListItem(
                        leading: ArahIconTile(
                          symbol: inquiry.isAnswered ? 'check' : 'forum',
                          tone: inquiry.isAnswered ? ArahTone.canopy : ArahTone.water,
                        ),
                        title: titles[inquiry.listingId] ?? l10n.productDetailTitle,
                        subtitle: (inquiry.message ?? '').isEmpty
                            ? l10n.inquiryNoMessage
                            : inquiry.message,
                        meta: inquiry.isAnswered
                            ? l10n.inquiryAnswered
                            : relativeTimeLabel(context, inquiry.createdAt),
                        unread: !inquiry.isAnswered,
                        tone: ArahCardTone.outline,
                        trailing: const ArahChevron(),
                        onTap: () => showModalBottomSheet<void>(
                          context: context,
                          isScrollControlled: true,
                          useSafeArea: true,
                          builder: (_) => ReplyInquirySheet(
                            inquiry: inquiry,
                            territoryId: territoryId,
                            productTitle: titles[inquiry.listingId],
                          ),
                        ),
                      ),
                      const SizedBox(height: ArahSpace.sm),
                    ],
                  ],
                ),
        ),
      ],
    );
  }
}

/// Responder (ou corrigir a resposta de) uma pergunta sobre um produto.
class ReplyInquirySheet extends ConsumerStatefulWidget {
  const ReplyInquirySheet({
    super.key,
    required this.inquiry,
    required this.territoryId,
    this.productTitle,
  });

  final ReceivedInquiry inquiry;
  final String territoryId;
  final String? productTitle;

  @override
  ConsumerState<ReplyInquirySheet> createState() => _ReplyInquirySheetState();
}

class _ReplyInquirySheetState extends ConsumerState<ReplyInquirySheet> {
  late final TextEditingController _controller =
      TextEditingController(text: widget.inquiry.replyMessage ?? '');
  bool _sending = false;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = true);
    try {
      await ref.read(storeActivityRepositoryProvider).reply(widget.inquiry.id, _controller.text);
      ref.invalidate(receivedInquiriesProvider(widget.territoryId));
      if (!mounted) return;
      Navigator.of(context).pop();
      showSuccessSnackBar(context, l10n.inquiryReplySent);
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.inquiryReplyError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final question = (widget.inquiry.message ?? '').isEmpty
        ? l10n.inquiryNoMessage
        : widget.inquiry.message!;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.inquiryReplyTitle, style: context.type.cardTitle),
          if (widget.productTitle != null) ...[
            const SizedBox(height: ArahSpace.xs),
            Text(widget.productTitle!, style: context.type.bodySm),
          ],
          const SizedBox(height: ArahSpace.md),
          ArahCard(
            tone: ArahCardTone.outline,
            child: Text('“$question”', style: context.type.body),
          ),
          const SizedBox(height: ArahSpace.md),
          TextField(
            controller: _controller,
            enabled: !_sending,
            autofocus: true,
            maxLines: 4,
            minLines: 2,
            maxLength: 1000,
            textCapitalization: TextCapitalization.sentences,
            decoration: InputDecoration(hintText: l10n.inquiryReplyHint),
            onChanged: (_) => setState(() {}),
          ),
          const SizedBox(height: ArahSpace.md),
          ArahButton(
            label: widget.inquiry.isAnswered ? l10n.inquiryReplyUpdate : l10n.inquiryReplySend,
            symbol: 'send',
            expand: true,
            loading: _sending,
            onPressed: _controller.text.trim().isEmpty || _sending ? null : _send,
          ),
        ],
      ),
    );
  }
}
