import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../safety/presentation/widgets/safety_sheets.dart';
import 'courier_location.dart';
import 'deliveries_providers.dart';

/// Detalhe da entrega: o trajeto, o andamento e o que cada um pode fazer.
class DeliveryDetailScreen extends ConsumerStatefulWidget {
  const DeliveryDetailScreen({super.key, required this.deliveryId});

  final String deliveryId;

  @override
  ConsumerState<DeliveryDetailScreen> createState() => _DeliveryDetailScreenState();
}

class _DeliveryDetailScreenState extends ConsumerState<DeliveryDetailScreen> {
  bool _busy = false;

  Future<void> _act(String action) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      await ref.read(deliveriesActionsProvider).act(widget.deliveryId, action);
      if (mounted) showSuccessSnackBar(context, l10n.deliveryDone);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorLoad);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _cancel() async {
    final l10n = AppLocalizations.of(context)!;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.deliveryCancel),
        content: Text(l10n.deliveryCancelConfirm),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: Text(l10n.deliveryCancel)),
        ],
      ),
    );
    if (ok == true && mounted) await _act('cancel');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(deliveryDetailProvider(widget.deliveryId));
    final body = async.when(
      // O acesso renovado no meio da corrida não pode desmontar a tela: desligaria "Mostrar onde estou" em silêncio.
      skipLoadingOnReload: true,
      loading: () => const Center(child: CircularProgressIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahErrorState(
          message: e is ApiException ? e.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(deliveryDetailProvider(widget.deliveryId)),
        ),
      ),
      data: (d) {
        final (statusText, tone) = deliveryStatusLabel(l10n, d.status);
        return ArahPageList(
          onRefresh: () => ref.refresh(deliveryDetailProvider(widget.deliveryId).future),
          gap: ArahSpace.md,
          children: [
            ArahCard(
              glow: !d.isDone,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      ArahIconTile(symbol: deliveryVehicleSymbol(d.courierVehicle), tone: tone),
                      const SizedBox(width: ArahSpace.md),
                      ArahBadge(statusText, tone: tone),
                      const Spacer(),
                    ],
                  ),
                  const SizedBox(height: ArahSpace.md),
                  _Place(symbol: 'radio_button_unchecked', label: l10n.deliveryPickupLabel, value: d.pickup),
                  const SizedBox(height: ArahSpace.sm),
                  _Place(symbol: 'location_on', label: l10n.deliveryDropoffLabel, value: d.dropoff),
                  const SizedBox(height: ArahSpace.md),
                  Text(d.description, style: context.type.body),
                  const SizedBox(height: ArahSpace.sm),
                  Text(
                    [
                      deliverySizeLabel(l10n, d.size),
                      deliveryFeeLabel(context, l10n, d.feeCents),
                      if (!d.isRequester) l10n.deliveryRequesterLine(d.requesterName),
                      if (d.courierName != null && !d.isCourier)
                        '${l10n.deliveryCourierLine(d.courierName!)}'
                            '${d.courierVehicle == null ? '' : ' (${deliveryVehicleLabel(l10n, d.courierVehicle!)})'}',
                    ].join(' · '),
                    style: context.type.caption,
                  ),
                ],
              ),
            ),
            if (d.isCourier && d.isUnderWay) ShareCourierLocation(delivery: d),
            if (d.isRequester && d.isUnderWay) CourierWhereabouts(delivery: d),
            ArahEyebrow(l10n.deliveryTimeline),
            _Step(done: true, label: l10n.deliveryRequestedAt, when: relativeTimeLabel(context, d.createdAt)),
            _Step(done: d.acceptedAt != null, label: l10n.deliveryStatusAccepted, when: relativeTimeLabel(context, d.acceptedAt)),
            _Step(done: d.pickedUpAt != null, label: l10n.deliveryStatusPickedUp, when: relativeTimeLabel(context, d.pickedUpAt)),
            _Step(done: d.deliveredAt != null, label: l10n.deliveryStatusDelivered, when: relativeTimeLabel(context, d.deliveredAt)),
            if (d.isRequester && d.isOpen)
              ArahNotice(symbol: 'notifications', tone: ArahTone.water, child: Text(l10n.deliveryWaitingCourier, style: context.type.bodySm)),
            if (!d.isRequester && d.isOpen)
              ArahButton(
                label: l10n.deliveryAccept,
                symbol: 'handshake',
                expand: true,
                loading: _busy,
                onPressed: _busy ? null : () => _act('accept'),
              ),
            if (d.isCourier && d.status == 'Accepted') ...[
              ArahButton(label: l10n.deliveryPickUp, symbol: 'inventory_2', expand: true, loading: _busy, onPressed: _busy ? null : () => _act('pickup')),
              ArahButton(
                label: l10n.deliveryRelease,
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                expand: true,
                onPressed: _busy ? null : () => _act('release'),
              ),
            ],
            if (d.isCourier && d.status == 'PickedUp')
              ArahButton(label: l10n.deliveryDeliver, symbol: 'task_alt', expand: true, loading: _busy, onPressed: _busy ? null : () => _act('deliver')),
            if ((d.isCourier || d.isRequester) && d.courierId != null && !d.isDone)
              ArahButton(
                label: l10n.deliveryTalk,
                symbol: 'forum',
                kind: ArahButtonKind.secondary,
                expand: true,
                onPressed: () => openDirectMessage(
                  context,
                  ref,
                  userId: d.isCourier ? d.requesterId : d.courierId!,
                  displayName: d.isCourier ? d.requesterName : (d.courierName ?? ''),
                ),
              ),
            if (d.canCancel)
              ArahButton(
                label: l10n.deliveryCancel,
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                expand: true,
                onPressed: _busy ? null : _cancel,
              ),
          ],
        );
      },
    );
    final loaded = async.valueOrNull;
    return ArahPage(
      title: l10n.serviceDeliveries,
      actions: [
        if (loaded != null)
          ContentMoreButton(
            report: ContentReportTarget(kind: 'delivery', id: loaded.id, label: l10n.reportDelivery),
            authorId: loaded.requesterId,
            authorName: loaded.requesterName,
            onBlocked: () => Navigator.of(context).maybePop(),
          ),
      ],
      body: body,
    );
  }
}

class _Place extends StatelessWidget {
  const _Place({required this.symbol, required this.label, required this.value});

  final String symbol;
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) => Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          ArahMaterialSymbol(symbol, size: 18, color: context.appColors.primary),
          const SizedBox(width: ArahSpace.sm),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(label, style: context.type.caption),
                Text(value, style: context.type.cardTitle),
              ],
            ),
          ),
        ],
      );
}

class _Step extends StatelessWidget {
  const _Step({required this.done, required this.label, required this.when});

  final bool done;
  final String label;
  final String when;

  @override
  Widget build(BuildContext context) => Row(
        children: [
          ArahMaterialSymbol(
            done ? 'check_circle' : 'radio_button_unchecked',
            size: 18,
            color: done ? ArahTone.canopy.color : context.appColors.onSurfaceVariant,
          ),
          const SizedBox(width: ArahSpace.sm),
          Expanded(child: Text(label, style: context.type.body)),
          if (done) Text(when, style: context.type.caption),
        ],
      );
}
