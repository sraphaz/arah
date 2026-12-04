import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/providers/app_providers.dart';
import '../../../core/providers/paged_list.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../data/delivery.dart';

final deliveriesRepositoryProvider = Provider<DeliveriesRepository>(
  (ref) => DeliveriesRepository(client: ref.watch(bffClientProvider)),
);

typedef DeliveriesKey = ({String territoryId, String scope});

/// Uma lista (`mine`, `open` ou `courier`) do território, em páginas ("Carregar mais").
final deliveriesListProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<Delivery>, PagedListState<Delivery>, DeliveriesKey>((ref, key) {
  final repo = ref.watch(deliveriesRepositoryProvider);
  return PagedListNotifier<Delivery>((page) async {
    final result = await repo.list(key.territoryId, scope: key.scope, page: page);
    return (items: result.items, hasMore: result.hasMore);
  }, (d) => d.id);
});

final deliveryDetailProvider = FutureProvider.autoDispose.family<Delivery, String>(
  (ref, id) => ref.watch(deliveriesRepositoryProvider).get(id),
);

/// Minha situação de entregador no território (null: ainda não sou).
final courierProvider = FutureProvider.autoDispose.family<Courier?, String>(
  (ref, territoryId) => ref.watch(deliveriesRepositoryProvider).courier(territoryId),
);

/// Ações que mudam entregas e atualizam listas e detalhe, mesmo que a tela feche antes.
class DeliveriesActions {
  DeliveriesActions(this._ref);

  final Ref _ref;

  DeliveriesRepository get _repo => _ref.read(deliveriesRepositoryProvider);

  Future<Delivery> create({
    required String territoryId,
    required String pickup,
    required String dropoff,
    required String description,
    required String size,
    int? feeCents,
  }) =>
      _after(_repo.create(
        territoryId: territoryId,
        pickup: pickup,
        dropoff: dropoff,
        description: description,
        size: size,
        feeCents: feeCents,
      ));

  /// `accept`, `pickup`, `deliver`, `release` ou `cancel`.
  Future<Delivery> act(String id, String action) => _after(_repo.act(id, action));

  Future<Courier> setCourier(String territoryId, {required String vehicle, required bool isAvailable}) async {
    final courier = await _repo.setCourier(territoryId, vehicle: vehicle, isAvailable: isAvailable);
    _ref.invalidate(courierProvider(territoryId));
    _ref.invalidate(deliveriesListProvider);
    return courier;
  }

  Future<Delivery> _after(Future<Delivery> action) async {
    final delivery = await action;
    _ref.invalidate(deliveryDetailProvider(delivery.id));
    _ref.invalidate(deliveriesListProvider);
    return delivery;
  }
}

final deliveriesActionsProvider = Provider<DeliveriesActions>((ref) => DeliveriesActions(ref));

/// Texto e tom do andamento.
(String, ArahTone) deliveryStatusLabel(AppLocalizations l10n, String status) => switch (status) {
      'Accepted' => (l10n.deliveryStatusAccepted, ArahTone.water),
      'PickedUp' => (l10n.deliveryStatusPickedUp, ArahTone.event),
      'Delivered' => (l10n.deliveryStatusDelivered, ArahTone.canopy),
      'Cancelled' => (l10n.deliveryStatusCancelled, ArahTone.neutral),
      _ => (l10n.deliveryStatusOpen, ArahTone.alert),
    };

String deliverySizeLabel(AppLocalizations l10n, String size) => switch (size) {
      'Medium' => l10n.deliverySizeMedium,
      'Large' => l10n.deliverySizeLarge,
      _ => l10n.deliverySizeSmall,
    };

String deliveryVehicleLabel(AppLocalizations l10n, String vehicle) => switch (vehicle) {
      'Bicycle' => l10n.deliveryVehicleBicycle,
      'Motorcycle' => l10n.deliveryVehicleMotorcycle,
      'Car' => l10n.deliveryVehicleCar,
      _ => l10n.deliveryVehicleOnFoot,
    };

/// Ícone do veículo (ou da entrega, sem entregador).
String deliveryVehicleSymbol(String? vehicle) {
  switch (vehicle) {
    case 'Bicycle':
      return 'two_wheeler';
    case 'Motorcycle':
      return 'two_wheeler';
    case 'Car':
      return 'directions_car';
    case 'OnFoot':
      return 'directions';
    default:
      return 'local_shipping';
  }
}

String deliveryFeeLabel(BuildContext context, AppLocalizations l10n, int? cents) =>
    cents == null ? l10n.deliveryFeeToAgree : formatMoney(cents / 100, locale: moneyLocaleOf(context));
