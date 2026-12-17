import 'dart:convert';
import 'dart:typed_data';

import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/app_providers.dart';
import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:dio/dio.dart';
import 'package:arah_app/features/marketplace/data/models/marketplace_item.dart';
import 'package:arah_app/features/marketplace/presentation/providers/marketplace_provider.dart';
import 'package:arah_app/features/marketplace/presentation/screens/marketplace_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

/// Mercado com itens fixos, sem rede.
class _FakeMarketplaceNotifier extends MarketplaceNotifier {
  _FakeMarketplaceNotifier(super.ref, List<MarketplaceSearchItem> items) {
    state = MarketplaceState(items: items);
  }

  @override
  Future<void> search(String query) async {}

  @override
  Future<void> loadMyStore() async {}
}

void main() {
  testWidgets('Mercado mostra produtos em grade com preço em reais',
      (tester) async {
    await tester.pumpWidget(ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        marketplaceProvider.overrideWith((ref) => _FakeMarketplaceNotifier(ref, const [
              MarketplaceSearchItem(
                id: 'i1',
                title: 'Doce de banana caseiro',
                description: '',
                priceAmount: 18,
                currency: 'BRL',
                storeName: 'Doces da Ana',
              ),
              MarketplaceSearchItem(
                id: 'i2',
                title: 'Cocada de forno',
                description: '',
                priceAmount: 12,
                currency: 'BRL',
                storeName: 'Doces da Ana',
                stockQuantity: 0,
              ),
            ])),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: MarketplaceScreen(),
      ),
    ));
    await tester.pumpAndSettle();

    expect(find.text('Buscar'), findsOneWidget);
    expect(find.text('Minha loja'), findsOneWidget);
    expect(find.text('Doce de banana caseiro'), findsOneWidget);
    expect(find.text('Cocada de forno'), findsOneWidget);
    expect(find.textContaining('18,00'), findsOneWidget);
    // Esgotado: o aviso fica no lugar do botão de pôr na sacola.
    expect(find.text('Esgotado'), findsOneWidget);
    expect(find.byTooltip('Adicionar à sacola'), findsOneWidget);
  });

  testWidgets('Mercado desligado no território: explica e leva às funções, sem erro cru', (tester) async {
    // A busca responde 200 (vazia); o carrinho responde 404, como a API com o Mercado desligado.
    final client = BffClient(config: const AppConfig(bffBaseUrl: 'http://bff'), accessToken: 't');
    client.dio.httpClientAdapter = _MarketOffAdapter();
    await tester.pumpWidget(ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        currentTerritoryNameProvider.overrideWithValue('Socorro'),
        bffClientProvider.overrideWithValue(client),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: MarketplaceScreen(),
      ),
    ));
    await tester.runAsync(() => Future<void>.delayed(const Duration(milliseconds: 50)));
    await tester.pumpAndSettle();

    expect(find.text('O Mercado ainda não está ativo em Socorro'), findsOneWidget);
    expect(find.text('Ver funções do território'), findsOneWidget);
    expect(find.textContaining('RequestOptions'), findsNothing);
    expect(find.text('Tentar de novo'), findsNothing);
  });
}

class _MarketOffAdapter implements HttpClientAdapter {
  @override
  Future<ResponseBody> fetch(RequestOptions options, Stream<Uint8List>? requestStream, Future<void>? cancelFuture) async {
    final path = options.uri.path;
    if (path.endsWith('/marketplace/search')) {
      return ResponseBody.fromString(jsonEncode({'items': <Object>[]}), 200,
          headers: {Headers.contentTypeHeader: ['application/json']});
    }
    return ResponseBody.fromString('', 404);
  }

  @override
  void close({bool force = false}) {}
}
