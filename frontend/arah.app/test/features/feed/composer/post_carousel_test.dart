import 'dart:convert';

import 'package:arah_app/features/feed/presentation/composer/post_carousel.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

final _png = base64Decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==');

Widget _app(Widget child) => MaterialApp(
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: Scaffold(body: Center(child: SizedBox(width: 320, child: child))),
    );

void main() {
  testWidgets('carrossel: contador, bolinhas, deslizar e dois toques para curtir', (tester) async {
    var likes = 0;
    await tester.pumpWidget(_app(PostCarousel(
      images: [for (var i = 0; i < 3; i++) MemoryImage(_png)],
      aspectRatio: 4 / 5,
      onDoubleTap: () => likes++,
    )));
    await tester.pump();

    expect(find.text('1/3'), findsOneWidget);
    expect(find.byKey(const ValueKey('post-carousel-dots')), findsOneWidget);
    // 4:5 na largura de 320.
    expect(tester.getSize(find.byKey(const ValueKey('post-carousel-pages'))), const Size(320, 400));

    await tester.drag(find.byKey(const ValueKey('post-carousel-pages')), const Offset(-300, 0));
    await tester.pumpAndSettle();
    expect(find.text('2/3'), findsOneWidget);

    final center = tester.getCenter(find.byKey(const ValueKey('post-carousel-pages')));
    await tester.tapAt(center);
    await tester.pump(const Duration(milliseconds: 50));
    await tester.tapAt(center);
    await tester.pumpAndSettle();
    expect(likes, 1);
  });

  testWidgets('uma foto só: sem contador nem bolinhas, como no Instagram', (tester) async {
    await tester.pumpWidget(_app(PostCarousel(images: [MemoryImage(_png)], aspectRatio: 1)));
    await tester.pump();
    expect(find.byKey(const ValueKey('post-carousel-counter')), findsNothing);
    expect(find.byKey(const ValueKey('post-carousel-dots')), findsNothing);
  });

  test('no feed, o formato segue a primeira foto entre 4:5 e 1,91:1', () {
    expect(feedAspectRatio(1152, 1536), 0.8);
    expect(feedAspectRatio(1080, 1080), 1);
    expect(feedAspectRatio(4000, 1000), 1.91);
  });
}
