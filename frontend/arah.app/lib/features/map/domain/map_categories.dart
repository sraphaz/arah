import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../l10n/app_localizations.dart';
import '../data/models/map_pin.dart';

/// Grupos de filtro do mapa (chips no topo, como no Google Maps). Cada lugar entra num grupo pelo
/// tipo específico (`kind`, vindo da API: cachoeira, comida, hospedagem...).
enum MapCategory { nature, food, lodging, shopping, health, services, tours, alerts, events }

/// Como cada grupo aparece no chip: ícone, cor e nome.
class MapCategoryStyle {
  const MapCategoryStyle(this.category, this.symbol, this.tone, this.label);

  final MapCategory category;
  final String symbol;
  final ArahTone tone;
  final String Function(AppLocalizations) label;
}

/// Ordem dos chips.
final mapCategoryStyles = <MapCategoryStyle>[
  MapCategoryStyle(MapCategory.nature, 'forest', ArahTone.canopy, (l) => l.mapFilterNature),
  MapCategoryStyle(MapCategory.food, 'lunch_dining', ArahTone.alert, (l) => l.mapFilterFood),
  MapCategoryStyle(MapCategory.lodging, 'bedroom_parent', ArahTone.event, (l) => l.mapFilterLodging),
  MapCategoryStyle(MapCategory.shopping, 'shopping_basket', ArahTone.water, (l) => l.mapFilterShopping),
  MapCategoryStyle(MapCategory.health, 'volunteer_activism', ArahTone.danger, (l) => l.mapFilterHealth),
  MapCategoryStyle(MapCategory.services, 'account_balance', ArahTone.neutral, (l) => l.mapFilterServices),
  MapCategoryStyle(MapCategory.tours, 'star', ArahTone.event, (l) => l.mapFilterTours),
  MapCategoryStyle(MapCategory.alerts, 'warning', ArahTone.alert, (l) => l.mapFilterAlerts),
  MapCategoryStyle(MapCategory.events, 'event', ArahTone.event, (l) => l.mapFilterEvents),
];

/// Tipo específico → grupo do filtro.
const _kindCategory = <String, MapCategory>{
  'waterfall': MapCategory.nature,
  'beach': MapCategory.nature,
  'peak': MapCategory.nature,
  'viewpoint': MapCategory.nature,
  'nature': MapCategory.nature,
  'park': MapCategory.nature,
  'river': MapCategory.nature,
  'stream': MapCategory.nature,
  'spring': MapCategory.nature,
  'food': MapCategory.food,
  'lodging': MapCategory.lodging,
  'camping': MapCategory.lodging,
  'shop': MapCategory.shopping,
  'health': MapCategory.health,
  'school': MapCategory.services,
  'worship': MapCategory.services,
  'government': MapCategory.services,
  'bank': MapCategory.services,
  'fuel': MapCategory.services,
  'service': MapCategory.services,
  'attraction': MapCategory.tours,
  'sport': MapCategory.tours,
};

/// Grupo do pin no filtro; nulo = só aparece em "Todos".
MapCategory? mapCategoryOf(MapPin pin) {
  switch (pin.pinType.toLowerCase()) {
    case 'alert':
      return MapCategory.alerts;
    case 'event':
      return MapCategory.events;
  }
  return _kindCategory[pin.visualType.toLowerCase()];
}

/// Pins que o filtro escolhido mostra (nulo = todos).
List<MapPin> filterPinsByCategory(List<MapPin> pins, MapCategory? category) =>
    category == null ? pins : pins.where((p) => mapCategoryOf(p) == category).toList();

/// Grupo escolhido nos chips do mapa (nulo = todos).
final mapCategoryFilterProvider = StateProvider<MapCategory?>((ref) => null);
