import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../demands/presentation/demand_labels.dart' show isValidOptionalAmount, parseCents;
import '../../membership/presentation/providers/membership_provider.dart';
import '../data/delivery.dart';
import 'deliveries_providers.dart';

/// Abas da tela de entregas.
enum DeliveriesTab { mine, open, runs }

/// Entregas entre vizinhos (FASE21, `DeliveryScreen` do handoff): meus pedidos, pedidos para entregar
/// e as corridas que aceitei.
class DeliveriesScreen extends ConsumerStatefulWidget {
  const DeliveriesScreen({super.key, this.initialTab = DeliveriesTab.mine});

  final DeliveriesTab initialTab;

  @override
  ConsumerState<DeliveriesScreen> createState() => _DeliveriesScreenState();
}

class _DeliveriesScreenState extends ConsumerState<DeliveriesScreen> {
  late DeliveriesTab _tab = widget.initialTab;

  String get _scope => switch (_tab) {
        DeliveriesTab.mine => 'mine',
        DeliveriesTab.open => 'open',
        DeliveriesTab.runs => 'courier',
      };

  Future<void> _request(String territoryId) async {
    final created = await showDeliveryRequestSheet(context, territoryId: territoryId);
    if (created == null || !mounted) return;
    setState(() => _tab = DeliveriesTab.mine);
    context.push('/deliveries/${created.id}');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.serviceDeliveries,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritory)),
      );
    }

    final isResident = ref.watch(membershipProvider).membership?.isResident ?? false;
    final courier = ref.watch(courierProvider(territoryId)).valueOrNull;
    final key = (territoryId: territoryId, scope: _scope);
    final state = ref.watch(deliveriesListProvider(key));
    final notifier = ref.read(deliveriesListProvider(key).notifier);
    Future<void> refresh() => notifier.refresh();

    final header = <Widget>[
      Text(l10n.deliveriesLead, style: context.type.bodySm),
      ArahButton(label: l10n.deliveryRequest, symbol: 'add', expand: true, onPressed: () => _request(territoryId)),
      ArahSegmented<DeliveriesTab>(
        options: [
          (DeliveriesTab.mine, l10n.deliveriesTabMine, 'person', ArahTone.canopy),
          (DeliveriesTab.open, l10n.deliveriesTabOpen, 'local_shipping', ArahTone.water),
          (DeliveriesTab.runs, l10n.deliveriesTabRuns, 'two_wheeler', ArahTone.event),
        ],
        value: _tab,
        onChanged: (v) => setState(() => _tab = v),
      ),
      if (_tab != DeliveriesTab.mine)
        _CourierCard(territoryId: territoryId, courier: courier, isResident: isResident),
    ];

    final error = state.error;
    final Widget body;
    if (state.isLoading && state.items.isEmpty) {
      body = ArahPageList(children: [...header, const Center(child: CircularProgressIndicator())]);
    } else if (error != null && state.items.isEmpty) {
      body = ArahPageList(onRefresh: refresh, children: [
        ...header,
        ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: refresh,
        ),
      ]);
    } else {
      body = ArahPageList(
        onRefresh: refresh,
        gap: ArahSpace.md,
        children: [
          ...header,
          if (state.items.isEmpty)
            ArahEmptyState(
              symbol: 'local_shipping',
              title: switch (_tab) {
                DeliveriesTab.mine => l10n.deliveriesEmptyMine,
                DeliveriesTab.open => l10n.deliveriesEmptyOpen,
                DeliveriesTab.runs => l10n.deliveriesEmptyRuns,
              },
            ),
          for (final d in state.items) DeliveryCard(delivery: d, onTap: () => context.push('/deliveries/${d.id}')),
          if (state.loadMoreFailed)
            Text(l10n.demandLoadMoreFailed, style: context.type.caption, textAlign: TextAlign.center),
          if (state.hasMore)
            Center(
              child: ArahButton(
                label: state.loadMoreFailed ? l10n.tryAgain : l10n.loadMore,
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                onPressed: state.isLoadingMore ? null : notifier.loadMore,
              ),
            ),
        ],
      );
    }

    return ArahPage(title: l10n.serviceDeliveries, body: body);
  }
}

/// Cartão "Quero entregar" / situação de entregador nas abas de quem entrega.
class _CourierCard extends ConsumerWidget {
  const _CourierCard({required this.territoryId, required this.courier, required this.isResident});

  final String territoryId;
  final Courier? courier;
  final bool isResident;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    if (!isResident) {
      return ArahNotice(symbol: 'lock', tone: ArahTone.neutral, child: Text(l10n.deliveryOnlyResidentsDeliver, style: context.type.bodySm));
    }
    final c = courier;
    Future<void> open() => showModalBottomSheet<void>(
          context: context,
          useSafeArea: true,
          builder: (_) => CourierSheet(territoryId: territoryId, current: c),
        );
    if (c == null) {
      return ArahCard(
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const ArahIconTile(symbol: 'two_wheeler', tone: ArahTone.water),
            const SizedBox(width: ArahSpace.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(l10n.deliveryCourierLead, style: context.type.bodySm),
                  const SizedBox(height: ArahSpace.sm),
                  ArahButton(label: l10n.deliveryBecomeCourier, symbol: 'two_wheeler', size: ArahButtonSize.sm, onPressed: open),
                ],
              ),
            ),
          ],
        ),
      );
    }
    return ArahCard(
      child: Row(
        children: [
          ArahIconTile(symbol: deliveryVehicleSymbol(c.vehicle), tone: c.isAvailable ? ArahTone.canopy : ArahTone.neutral),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(deliveryVehicleLabel(l10n, c.vehicle), style: context.type.cardTitle),
                Text(c.isAvailable ? l10n.deliveryAvailable : l10n.deliveryCourierOff, style: context.type.caption),
              ],
            ),
          ),
          ArahButton(
            label: l10n.deliveryAsCourierSettings,
            kind: ArahButtonKind.ghost,
            size: ArahButtonSize.sm,
            onPressed: open,
          ),
        ],
      ),
    );
  }
}

/// Um pedido na lista: de onde → para onde, quem entrega e o andamento (como no handoff).
class DeliveryCard extends StatelessWidget {
  const DeliveryCard({super.key, required this.delivery, this.onTap});

  final Delivery delivery;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final d = delivery;
    final (statusText, tone) = deliveryStatusLabel(l10n, d.status);
    final who = d.courierName != null && !d.isCourier
        ? l10n.deliveryCourierLine(d.courierName!)
        : (d.isRequester ? relativeTimeLabel(context, d.createdAt) : l10n.deliveryRequesterLine(d.requesterName));
    return ArahCard(
      onTap: onTap,
      padding: const EdgeInsets.all(ArahSpace.md),
      child: Row(
        children: [
          ArahIconTile(symbol: deliveryVehicleSymbol(d.courierVehicle), tone: tone, size: 42),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text('${d.pickup} → ${d.dropoff}', style: context.type.cardTitle, maxLines: 2, overflow: TextOverflow.ellipsis),
                const SizedBox(height: ArahSpace.xxs),
                Text(
                  [who, deliveryFeeLabel(context, l10n, d.feeCents)].where((s) => s.isNotEmpty).join(' · '),
                  style: context.type.caption,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                ),
                const SizedBox(height: ArahSpace.xs),
                // Selo embaixo: o trajeto fica com a largura toda.
                ArahBadge(statusText, tone: tone),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

/// Abre o formulário de entrega, com a retirada e a descrição já preenchidas quando se sabe e um aviso de quem
/// chamou, se houver; devolve o pedido (ou null).
Future<Delivery?> showDeliveryRequestSheet(
  BuildContext context, {
  required String territoryId,
  String? pickup,
  String? description,
  String? notice,
}) =>
    showModalBottomSheet<Delivery>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      enableDrag: false,
      builder: (_) => DeliveryRequestSheet(territoryId: territoryId, pickup: pickup, description: description, notice: notice),
    );

/// Formulário "Solicitar entrega".
class DeliveryRequestSheet extends ConsumerStatefulWidget {
  const DeliveryRequestSheet({super.key, required this.territoryId, this.pickup, this.description, this.notice});

  final String territoryId;
  final String? pickup;
  final String? description;
  final String? notice;

  @override
  ConsumerState<DeliveryRequestSheet> createState() => _DeliveryRequestSheetState();
}

class _DeliveryRequestSheetState extends ConsumerState<DeliveryRequestSheet> {
  late final _pickup = TextEditingController(text: widget.pickup);
  final _dropoff = TextEditingController();
  late final _description = TextEditingController(text: widget.description);
  final _fee = TextEditingController();
  String _size = 'Small';
  bool _saving = false;

  @override
  void dispose() {
    for (final c in [_pickup, _dropoff, _description, _fee]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _send() async {
    final l10n = AppLocalizations.of(context)!;
    if (_pickup.text.trim().isEmpty || _dropoff.text.trim().isEmpty || _description.text.trim().isEmpty) {
      showErrorSnackBar(context, l10n.deliveryInvalidForm);
      return;
    }
    if (!isValidOptionalAmount(_fee.text)) {
      showErrorSnackBar(context, l10n.demandInvalidAmount);
      return;
    }
    setState(() => _saving = true);
    try {
      final created = await ref.read(deliveriesActionsProvider).create(
            territoryId: widget.territoryId,
            pickup: _pickup.text,
            dropoff: _dropoff.text,
            description: _description.text,
            size: _size,
            feeCents: parseCents(_fee.text),
          );
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.deliveryCreated);
      Navigator.of(context).pop(created);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorLoad);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return PopScope(
      canPop: !_saving,
      child: Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: ListView(
          shrinkWrap: true,
          padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
          children: [
            Text(l10n.deliveryNewTitle, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.md),
            if (widget.notice case final notice?) ...[
              ArahNotice(symbol: 'lock', tone: ArahTone.neutral, child: Text(notice, style: context.type.bodySm)),
              const SizedBox(height: ArahSpace.md),
            ],
            TextField(
              controller: _pickup,
              enabled: !_saving,
              maxLength: 160,
              decoration: InputDecoration(labelText: l10n.deliveryPickupLabel),
            ),
            TextField(
              controller: _dropoff,
              enabled: !_saving,
              maxLength: 160,
              decoration: InputDecoration(labelText: l10n.deliveryDropoffLabel),
            ),
            TextField(
              controller: _description,
              enabled: !_saving,
              minLines: 2,
              maxLines: 4,
              maxLength: 500,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(labelText: l10n.deliveryDescriptionLabel, alignLabelWithHint: true),
            ),
            Text(l10n.deliverySize, style: context.type.label),
            const SizedBox(height: ArahSpace.xs),
            Wrap(
              spacing: ArahSpace.xs,
              children: [
                for (final (value, label) in [
                  ('Small', l10n.deliverySizeSmall),
                  ('Medium', l10n.deliverySizeMedium),
                  ('Large', l10n.deliverySizeLarge),
                ])
                  ChoiceChip(
                    label: Text(label),
                    selected: _size == value,
                    onSelected: _saving ? null : (_) => setState(() => _size = value),
                  ),
              ],
            ),
            const SizedBox(height: ArahSpace.sm),
            TextField(
              controller: _fee,
              enabled: !_saving,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: InputDecoration(labelText: l10n.deliveryFeeLabel, prefixText: 'R\$ '),
            ),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: l10n.deliveryRequest,
              symbol: 'local_shipping',
              expand: true,
              loading: _saving,
              onPressed: _saving ? null : _send,
            ),
          ],
        ),
      ),
    );
  }
}

/// "Quero entregar": veículo e disponibilidade.
class CourierSheet extends ConsumerStatefulWidget {
  const CourierSheet({super.key, required this.territoryId, this.current});

  final String territoryId;
  final Courier? current;

  @override
  ConsumerState<CourierSheet> createState() => _CourierSheetState();
}

class _CourierSheetState extends ConsumerState<CourierSheet> {
  late String _vehicle = widget.current?.vehicle ?? 'Bicycle';
  late bool _available = widget.current?.isAvailable ?? true;
  bool _saving = false;

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _saving = true);
    try {
      await ref.read(deliveriesActionsProvider).setCourier(widget.territoryId, vehicle: _vehicle, isAvailable: _available);
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.deliveryCourierSaved);
      Navigator.of(context).pop();
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      final forbidden = e is ApiException && e.statusCode == 403;
      showErrorSnackBar(context, forbidden ? l10n.deliveryOnlyResidentsDeliver : (e is ApiException ? e.userMessage : l10n.errorLoad));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.deliveryCourierTitle, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.md),
          Wrap(
            spacing: ArahSpace.xs,
            runSpacing: ArahSpace.xs,
            children: [
              for (final v in const ['OnFoot', 'Bicycle', 'Motorcycle', 'Car'])
                ChoiceChip(
                  label: Text(deliveryVehicleLabel(l10n, v)),
                  selected: _vehicle == v,
                  onSelected: _saving ? null : (_) => setState(() => _vehicle = v),
                ),
            ],
          ),
          SwitchListTile(
            contentPadding: EdgeInsets.zero,
            value: _available,
            onChanged: _saving ? null : (v) => setState(() => _available = v),
            title: Text(l10n.deliveryAvailable, style: context.type.body),
          ),
          const SizedBox(height: ArahSpace.sm),
          ArahButton(label: l10n.receivingSave, symbol: 'check', expand: true, loading: _saving, onPressed: _saving ? null : _save),
        ],
      ),
    );
  }
}
