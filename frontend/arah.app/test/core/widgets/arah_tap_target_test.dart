import 'package:arah_app/core/widgets/arah_tap_target.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  Widget host(Widget child) => MaterialApp(home: Scaffold(body: Center(child: child)));

  testWidgets('sem ação, devolve o filho sem área extra', (tester) async {
    await tester.pumpWidget(host(const ArahTapTarget(
      onTap: null,
      child: SizedBox(width: 20, height: 20, key: Key('box')),
    )));
    expect(find.byType(InkWell), findsNothing);
    expect(tester.getSize(find.byKey(const Key('box'))), const Size(20, 20));
  });

  testWidgets('área mínima de 44px sem esticar o desenho', (tester) async {
    await tester.pumpWidget(host(ArahTapTarget(
      onTap: () {},
      child: const SizedBox(width: 20, height: 20, key: Key('box')),
    )));
    expect(tester.getSize(find.byType(InkWell)), const Size(44, 44));
    expect(tester.getSize(find.byKey(const Key('box'))), const Size(20, 20));
  });

  testWidgets('Tab dá foco e Enter ativa', (tester) async {
    var taps = 0;
    await tester.pumpWidget(host(ArahTapTarget(
      onTap: () => taps++,
      semanticLabel: 'Ver perfil de Ana',
      child: const Text('Ana'),
    )));
    await tester.sendKeyEvent(LogicalKeyboardKey.tab);
    await tester.pump();
    await tester.sendKeyEvent(LogicalKeyboardKey.enter);
    await tester.pump();
    expect(taps, 1);

    final handle = tester.ensureSemantics();
    expect(
      tester.getSemantics(find.byType(ArahTapTarget)),
      matchesSemantics(
        label: 'Ver perfil de Ana\nAna',
        isButton: true,
        hasTapAction: true,
        hasFocusAction: true,
        isFocusable: true,
        isFocused: true,
      ),
    );
    handle.dispose();
  });
}
