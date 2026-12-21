import 'package:flutter/widgets.dart' show Color;
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../l10n/app_localizations.dart';
import '../data/models/map_pin.dart';

/// Grupos de filtro do mapa (chips no topo, como no Google Maps). Cada lugar entra num grupo pelo
/// tipo específico (`kind`, vindo da API: cachoeira, comida, hospedagem...).
enum MapCategory { nature, food, lodging, shopping, health, services, tours, alerts, events, projects }

/// Como cada grupo aparece no chip: ícone, cor e nome.
class MapCategoryStyle {
  const MapCategoryStyle(this.category, this.symbol, this.tone, this.label, this.kind);

  final MapCategory category;
  final String symbol;
  final ArahTone tone;
  final String Function(AppLocalizations) label;

  /// Tipo representativo do grupo: o ícone do chip usa a mesma cor dos pins.
  final String kind;

  Color get pinColor => AppDesignTokens.pinColorForType(kind);
}

/// Ordem dos chips.
final mapCategoryStyles = <MapCategoryStyle>[
  MapCategoryStyle(MapCategory.nature, 'forest', ArahTone.canopy, (l) => l.mapFilterNature, 'nature'),
  MapCategoryStyle(MapCategory.food, 'lunch_dining', ArahTone.alert, (l) => l.mapFilterFood, 'food'),
  MapCategoryStyle(MapCategory.lodging, 'bedroom_parent', ArahTone.event, (l) => l.mapFilterLodging, 'lodging'),
  MapCategoryStyle(MapCategory.shopping, 'shopping_basket', ArahTone.water, (l) => l.mapFilterShopping, 'shop'),
  MapCategoryStyle(MapCategory.health, 'volunteer_activism', ArahTone.danger, (l) => l.mapFilterHealth, 'health'),
  MapCategoryStyle(MapCategory.services, 'account_balance', ArahTone.neutral, (l) => l.mapFilterServices, 'service'),
  MapCategoryStyle(MapCategory.tours, 'star', ArahTone.event, (l) => l.mapFilterTours, 'attraction'),
  MapCategoryStyle(MapCategory.alerts, 'warning', ArahTone.alert, (l) => l.mapFilterAlerts, 'alert'),
  MapCategoryStyle(MapCategory.events, 'event', ArahTone.event, (l) => l.mapFilterEvents, 'event'),
  MapCategoryStyle(MapCategory.projects, 'handshake', ArahTone.canopy, (l) => l.mapFilterProjects, 'project'),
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
    case 'project':
      return MapCategory.projects;
  }
  return _kindCategory[pin.visualType.toLowerCase()];
}

/// Pins que o filtro escolhido mostra (nulo = todos).
List<MapPin> filterPinsByCategory(List<MapPin> pins, MapCategory? category) =>
    category == null ? pins : pins.where((p) => mapCategoryOf(p) == category).toList();

/// Grupo escolhido nos chips do mapa (nulo = todos).
final mapCategoryFilterProvider = StateProvider<MapCategory?>((ref) => null);

/// Subtítulo de um lugar na folha do pin: o tipo (Cachoeira, Hospedagem...) e, enquanto é sugestão,
/// "a confirmar". Sem tipo conhecido, o texto genérico de ponto no mapa.
String mapEntitySubtitle(AppLocalizations l10n, MapPin pin) {
  final kind = pin.kind?.trim().toLowerCase();
  final label = kind == null || kind.isEmpty ? l10n.mapEntity : l10n.mapPlaceKind(kind);
  return (pin.status ?? '').toUpperCase() == 'SUGGESTED' ? '$label · ${l10n.mapPlaceToConfirm}' : label;
}
