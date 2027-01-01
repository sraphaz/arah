import 'dart:convert';

import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/app_providers.dart';
import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/feed/presentation/widgets/feed_post_card.dart';
import 'package:arah_app/features/media/presentation/media_widgets.dart';
import 'package:arah_app/features/media/presentation/private_media_image.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

final _png = base64Decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==');

const _id = '6f1c2d3e-4a5b-4c6d-8e7f-90a1b2c3d4e5';
const _url = '/api/v1/media/$_id';

class _FakeBff implements BffClient {
  final asked = <String>[];
  bool fails = false;

  @override
  Future<List<int>> getBytes(
    String journey,
    String pathAndQuery, {
    String? sessionIdOverride,
    Map<String, dynamic>? queryParameters,
  }) async {
    asked.add('$journey/$pathAndQuery');
    if (fails) throw StateError('sem acesso');
    return _png;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(_FakeBff bff, Widget child, {String account = 'ana'}) => ProviderScope(
      key: ValueKey(account),
      overrides: [
        bffClientProvider.overrideWithValue(bff),
        currentUserIdProvider.overrideWithValue(account),
      ],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(body: SingleChildScrollView(child: child)),
      ),
    );

const _photo = SizedBox(width: 100, height: 100, child: MediaImage(url: _url));

/// A decodificação da foto acontece fora do relógio do teste.
Future<void> _load(WidgetTester tester, Widget app) async {
  await tester.runAsync(() async {
    await tester.pumpWidget(app);
    await Future<void>.delayed(const Duration(milliseconds: 100));
  });
  await tester.pump();
}

bool _photoIsDrawn(WidgetTester tester) =>
    tester.widgetList<RawImage>(find.byType(RawImage)).any((image) => image.image != null);

void main() {
  setUp(() => PaintingBinding.instance.imageCache
    ..clear()
    ..clearLiveImages());

  test('só o endereço da API pede login', () {
    expect(privateMediaId(_url), _id);
    expect(privateMediaId('https://fotos.example/api/v1/media/$_id'), isNull);
    expect(privateMediaId('$_url/info'), isNull);
    expect(privateMediaId('/media/images/2026/12/foto.jpg'), isNull);
    expect(privateMediaId('data:image/png;base64,AA=='), isNull);
  });

  testWidgets('foto privada é buscada com o login e aparece', (tester) async {
    final bff = _FakeBff();
    await _load(tester, _app(bff, _photo));

    expect(bff.asked, ['media/$_id']);
    expect(_photoIsDrawn(tester), isTrue);
  });

  testWidgets('foto de post só para moradores também é buscada com o login', (tester) async {
    final bff = _FakeBff();
    await _load(
      tester,
      _app(
        bff,
        const FeedPostCard(
          title: 'Reunião',
          authorName: 'Dona Lúcia',
          content: 'Sábado, na sede.',
          type: FeedPostType.general,
          mediaUrls: [_url],
        ),
      ),
    );

    expect(bff.asked, ['media/$_id']);
  });

  testWidgets('sem acesso, fica o lugar da foto, e voltar à tela busca de novo', (tester) async {
    final bff = _FakeBff()..fails = true;
    await _load(tester, _app(bff, _photo));
    expect(_photoIsDrawn(tester), isFalse);

    bff.fails = false;
    await tester.pumpWidget(const SizedBox());
    await _load(tester, _app(bff, _photo));

    expect(bff.asked, hasLength(2));
    expect(_photoIsDrawn(tester), isTrue);
  });

  testWidgets('outra conta no mesmo aparelho não reaproveita a foto', (tester) async {
    final bff = _FakeBff();
    await _load(tester, _app(bff, _photo));
    await _load(tester, _app(bff, _photo, account: 'bruno'));

    expect(bff.asked, hasLength(2));
  });
}
