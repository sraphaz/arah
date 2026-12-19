import 'package:arah_app/core/widgets/arah_wide_frame.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

Widget _probe(void Function(double) onWidth) => Builder(builder: (context) {
      onWidth(MediaQuery.of(context).size.width);
      return const SizedBox.expand();
    });

void main() {
  testWidgets('celular: não muda nada', (tester) async {
    tester.view.physicalSize = const Size(390, 844);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    late double width;
    await tester.pumpWidget(MaterialApp(builder: (c, child) => ArahWideFrame(child: child!), home: _probe((w) => width = w)));
    expect(width, 390);
  });

  testWidgets('computador: coluna centralizada de 560', (tester) async {
    tester.view.physicalSize = const Size(1512, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    late double width;
    await tester.pumpWidget(MaterialApp(builder: (c, child) => ArahWideFrame(child: child!), home: _probe((w) => width = w)));
    expect(width, ArahWideFrame.maxContentWidth);
    expect(tester.getSize(find.byType(SizedBox).last).width, ArahWideFrame.maxContentWidth);
  });
}
