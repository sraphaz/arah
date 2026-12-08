import 'dart:convert';

import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/feed/presentation/screens/create_post_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:image_picker/image_picker.dart';

final _png = base64Decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==');

/// Galeria de mentira: devolve [count] fotos de uma vez e guarda o limite pedido.
class _FakePicker extends ImagePicker {
  _FakePicker(this.count, {this.unreadable = 0, this.rejectLimit = false, this.failAlways = false});
  final int count;

  /// Como um seletor nativo que não aceita o limite: recusa a chamada com limite, aceita sem.
  final bool rejectLimit;

  /// Seletor quebrado: toda chamada falha.
  final bool failAlways;
  final calls = <int?>[];

  /// Quantas das fotos vêm num formato que o aparelho não abre (ex.: HEIC no navegador).
  final int unreadable;
  int? lastLimit;

  @override
  Future<List<XFile>> pickMultiImage({
    double? maxWidth,
    double? maxHeight,
    int? imageQuality,
    int? limit,
    bool requestFullMetadata = true,
  }) async {
    lastLimit = limit;
    calls.add(limit);
    if (failAlways) throw StateError('seletor indisponível');
    if (rejectLimit && limit != null) throw ArgumentError.value(limit, 'limit');
    return [
      for (var i = 0; i < count; i++)
        i < unreadable
            ? XFile.fromData(utf8.encode('não é imagem'), mimeType: 'image/heic', name: 'foto-$i.heic')
            : XFile.fromData(_png, mimeType: 'image/png', name: 'arte-$i.png'),
    ];
  }
}

Widget _app(ImagePicker picker) => ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        currentTerritoryNameProvider.overrideWithValue('Socorro'),
      ],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(body: CreatePostScreen(imagePicker: picker)),
      ),
    );

void main() {
  testWidgets('fotos primeiro: escolher várias de uma vez mostra o carrossel e a fila', (tester) async {
    tester.view.physicalSize = const Size(780, 2400);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    final picker = _FakePicker(4);
    await tester.pumpWidget(_app(picker));

    // Antes da legenda vem a mídia, com o limite de 10 fotos.
    expect(find.text('Escolher fotos'), findsOneWidget);
    expect(find.textContaining('até 10 fotos'), findsOneWidget);
    final mediaTop = tester.getTopLeft(find.text('Escolher fotos')).dy;
    final captionTop = tester.getTopLeft(find.text('Legenda')).dy;
    expect(mediaTop, lessThan(captionTop));

    await tester.runAsync(() async {
      await tester.tap(find.byKey(const ValueKey('post-pick-gallery')));
      await Future<void>.delayed(const Duration(milliseconds: 300));
    });
    await tester.pumpAndSettle();

    expect(picker.lastLimit, 10);
    expect(find.text('1/4'), findsOneWidget); // carrossel com contador
    expect(find.text('Capa'), findsOneWidget); // a primeira da fila é a capa
    expect(find.text('Mídia · 4/10'), findsOneWidget);
    expect(find.text('Quadrado'), findsOneWidget); // foto quadrada escolhe o formato quadrado

    // Tirar uma foto da fila.
    await tester.tap(find.byKey(const ValueKey('post-remove-photo')).first);
    await tester.pumpAndSettle();
    expect(find.text('Mídia · 3/10'), findsOneWidget);
    expect(find.text('1/3'), findsOneWidget);
  });

  testWidgets('título é opcional; a legenda é o que se pede', (tester) async {
    tester.view.physicalSize = const Size(780, 2400);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(_FakePicker(0)));

    await tester.tap(find.byKey(const ValueKey('post-publish')));
    await tester.pumpAndSettle();
    expect(find.text('Escreva uma legenda'), findsOneWidget);
    expect(find.text('Informe o título.'), findsNothing);
  });

  testWidgets('uma foto que não abre fica de fora sem perder as outras', (tester) async {
    tester.view.physicalSize = const Size(780, 2400);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(_FakePicker(3, unreadable: 1)));

    await tester.runAsync(() async {
      await tester.tap(find.byKey(const ValueKey('post-pick-gallery')));
      await Future<void>.delayed(const Duration(milliseconds: 300));
    });
    await tester.pumpAndSettle();

    expect(find.text('1/2'), findsOneWidget);
    expect(find.text('Mídia · 2/10'), findsOneWidget);
    expect(find.textContaining('não abriram'), findsOneWidget);
    expect(find.textContaining('permissões'), findsNothing);
  });

  Future<void> pick(WidgetTester tester) async {
    await tester.runAsync(() async {
      await tester.tap(find.byKey(const ValueKey('post-pick-gallery')));
      await Future<void>.delayed(const Duration(milliseconds: 300));
    });
    await tester.pumpAndSettle();
  }

  testWidgets('seletor que recusa o limite: tenta de novo sem limite e fica com as fotos', (tester) async {
    tester.view.physicalSize = const Size(780, 2400);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    final picker = _FakePicker(3, rejectLimit: true);
    await tester.pumpWidget(_app(picker));

    await pick(tester);

    expect(picker.calls, [10, null]);
    expect(find.text('Mídia · 3/10'), findsOneWidget);
  });

  testWidgets('seletor quebrado: avisa e o rascunho continua vazio', (tester) async {
    tester.view.physicalSize = const Size(780, 2400);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(_FakePicker(3, failAlways: true)));

    await pick(tester);

    expect(find.textContaining('Confira as permissões'), findsOneWidget);
    expect(find.text('Escolher fotos'), findsOneWidget);
  });

  testWidgets('mais fotos que o post cabe: lê só as que entram, avisa das que sobraram e das que não abriram', (tester) async {
    tester.view.physicalSize = const Size(780, 2400);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(_FakePicker(13, unreadable: 1)));

    await pick(tester);

    expect(find.text('Mídia · 10/10'), findsOneWidget);
    expect(find.textContaining('não abriram'), findsOneWidget);
    expect(find.textContaining('Até 10 fotos'), findsOneWidget);
  });
}
