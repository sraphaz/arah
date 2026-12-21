import 'package:arah_app/core/design_system.dart';
import 'package:arah_app/core/widgets/material_symbols_codepoints.g.dart';
import 'package:arah_app/features/map/data/models/map_pin.dart';
import 'package:arah_app/features/map/domain/map_categories.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/widgets.dart' show Locale;
import 'package:flutter_test/flutter_test.dart';

MapPin _pin(String type, {String? kind, String? subtype}) => MapPin(
      pinType: type,
      latitude: -22.59,
      longitude: -46.53,
      title: 't',
      kind: kind,
      assetSubtype: subtype,
    );

void main() {
  test('o tipo do lugar vem da API e decide o ícone', () {
    final pin = MapPin.fromJson({
      'pinType': 'entity',
      'latitude': -22.59,
      'longitude': -46.53,
      'title': 'Cachoeira',
      'kind': 'waterfall',
    });
    expect(pin.kind, 'waterfall');
    expect(pin.visualType, 'waterfall');
    expect(_pin('entity').visualType, 'entity');
  });

  test('cada lugar cai no grupo certo do filtro', () {
    expect(mapCategoryOf(_pin('entity', kind: 'waterfall')), MapCategory.nature);
    expect(mapCategoryOf(_pin('entity', kind: 'food')), MapCategory.food);
    expect(mapCategoryOf(_pin('entity', kind: 'lodging')), MapCategory.lodging);
    expect(mapCategoryOf(_pin('entity', kind: 'camping')), MapCategory.lodging);
    expect(mapCategoryOf(_pin('entity', kind: 'health')), MapCategory.health);
    expect(mapCategoryOf(_pin('alert')), MapCategory.alerts);
    expect(mapCategoryOf(_pin('event')), MapCategory.events);
    expect(mapCategoryOf(_pin('project')), MapCategory.projects);
    expect(mapCategoryOf(_pin('asset', subtype: 'river')), MapCategory.nature);
    expect(mapCategoryOf(_pin('entity')), isNull);
  });

  test('o filtro mostra só o grupo escolhido; sem grupo, tudo', () {
    final pins = [
      _pin('entity', kind: 'food'),
      _pin('entity', kind: 'waterfall'),
      _pin('alert'),
      _pin('entity'),
    ];
    expect(filterPinsByCategory(pins, null), hasLength(4));
    expect(filterPinsByCategory(pins, MapCategory.food).single.kind, 'food');
    expect(filterPinsByCategory(pins, MapCategory.alerts).single.pinType, 'alert');
  });

  test('ícones dos chips existem no subconjunto de Material Symbols', () {
    for (final style in mapCategoryStyles) {
      expect(MaterialSymbols.byName[style.symbol], isNotNull, reason: style.category.name);
    }
  });

  test('cada grupo do filtro tem uma cor própria, a mesma do chip e do pin', () {
    final colors = mapCategoryStyles.map((s) => s.pinColor).toList();
    expect(colors.toSet().length, colors.length);
    for (final style in mapCategoryStyles) {
      expect(style.pinColor, AppDesignTokens.pinColorForType(style.kind));
    }
    // Pins do mesmo grupo têm a mesma cor (restaurante e lanchonete; hotel e camping).
    expect(AppDesignTokens.pinColorForType('lodging'), AppDesignTokens.pinColorForType('camping'));
    expect(AppDesignTokens.pinColorForType('food'), isNot(AppDesignTokens.pinColorForType('shop')));
  });

  test('o nome do tipo do lugar aparece na folha do pin', () {
    final pt = lookupAppLocalizations(const Locale('pt'));
    expect(pt.mapPlaceKind('lodging'), 'Hospedagem');
    expect(pt.mapPlaceKind('peak'), 'Pico / morro');
    expect(pt.mapPlaceKind('qualquer'), 'Lugar no mapa');
    expect(pt.mapPlaceToConfirm, 'a confirmar');
  });

  test('folha do pin: tipo do lugar e "a confirmar" enquanto é sugestão', () {
    final pt = lookupAppLocalizations(const Locale('pt'));
    MapPin entity(String? kind, String status) => MapPin(
        pinType: 'entity', latitude: -22.59, longitude: -46.53, title: 't', kind: kind, status: status);
    expect(mapEntitySubtitle(pt, entity('peak', 'SUGGESTED')), 'Pico / morro · a confirmar');
    expect(mapEntitySubtitle(pt, entity('lodging', 'VALIDATED')), 'Hospedagem');
    expect(mapEntitySubtitle(pt, entity(null, 'VALIDATED')), pt.mapEntity);
  });
}
