// `Color.value` existe no Flutter 3.27 do CI e está depreciado nas versões novas.
// ignore_for_file: deprecated_member_use

import 'package:arah_app/core/design_system.dart';
import 'package:arah_app/core/design_system_gallery_screen.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

Widget _app(Widget child) => MaterialApp(
      theme: AppTheme.dark,
      home: Scaffold(body: child),
    );

void main() {
  test('tokens gerados batem com o UI kit', () {
    expect(ArahColors.bg.value, 0xFF0B0C0A);
    expect(ArahColors.canopy.value, 0xFFA6D6B9);
    expect(ArahColors.line.value, 0x12FFFFFF);
    expect(ArahRadius.card, 20);
    expect(ArahType.displayLg.fontFamily, 'Sora');
    expect(ArahType.displayLg.fontSize, 21);
    expect(ArahType.body.fontFamily, 'Geist');
  });

  test('tema aplica os tokens aos widgets do Material', () {
    final theme = AppTheme.dark;
    final input = theme.inputDecorationTheme;
    expect(input.fillColor, ArahColors.card);
    final border = input.enabledBorder! as OutlineInputBorder;
    expect(border.borderRadius, BorderRadius.circular(ArahRadius.input));
    expect(theme.textTheme.headlineSmall?.fontFamily, 'Sora');
    expect(theme.textTheme.bodyLarge?.fontFamily, 'Geist');
  });

  for (final (scale, stacked) in [(1.15, false), (1.2, true)]) {
    for (final badge in [null, 'Novo']) {
      testWidgets('ArahToolTile com letra $scale ${badge == null ? 'sem' : 'com'} selo cabe na grade', (tester) async {
        tester.view.physicalSize = const Size(390, 844);
        tester.view.devicePixelRatio = 1;
        addTearDown(tester.view.reset);
        ArahToolTile tile(String label) => ArahToolTile(symbol: 'groups', label: label, badge: badge, onTap: () {});
        await tester.pumpWidget(MaterialApp(
          theme: AppTheme.dark,
          builder: (context, child) => MediaQuery(
            data: MediaQuery.of(context).copyWith(textScaler: TextScaler.linear(scale)),
            child: child!,
          ),
          home: Scaffold(body: ArahGrid(children: [tile('Configurações'), tile('Sua participação')])),
        ));

        expect(tester.takeException(), isNull);
        expect(find.text('Novo'), badge == null ? findsNothing : findsNWidgets(2));
        // Com letra grande o ícone sobe e o rótulo fica embaixo; senão, ao lado.
        final icon = tester.getRect(find.byType(ArahMaterialSymbol).first);
        final label = tester.getRect(find.text('Configurações'));
        expect(label.top > icon.bottom, stacked);
        expect(label.left > icon.right, !stacked);
      });
    }
  }

  testWidgets('ArahButton chama onPressed e respeita desativado',
      (tester) async {
    var taps = 0;
    await tester.pumpWidget(_app(Column(children: [
      ArahButton(label: 'Participar', symbol: 'event', onPressed: () => taps++),
      const ArahButton(label: 'Parado', onPressed: null),
    ])));
    await tester.tap(find.text('Participar'));
    await tester.tap(find.text('Parado'));
    expect(taps, 1);
    expect(tester.getSize(find.byType(ArahButton).first).height,
        greaterThanOrEqualTo(ArahSpace.touch));
  });

  testWidgets('ArahChip alterna e ArahListItem mostra o não lido',
      (tester) async {
    var active = false;
    await tester.pumpWidget(_app(StatefulBuilder(
      builder: (context, setState) => Column(children: [
        ArahChip(
          label: 'Avisos',
          active: active,
          onTap: () => setState(() => active = !active),
        ),
        const ArahListItem(
          leading: ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
          title: 'Novo alerta',
          subtitle: 'Mutirão de sábado',
          meta: 'há 2h',
          unread: true,
        ),
      ]),
    )));
    await tester.tap(find.text('Avisos'));
    await tester.pump();
    expect(active, isTrue);
    expect(find.text('Mutirão de sábado'), findsOneWidget);
    expect(find.text('há 2h'), findsOneWidget);
  });

  testWidgets('tipografia segue o tema claro (texto escuro em card claro)',
      (tester) async {
    await tester.pumpWidget(MaterialApp(
      theme: AppTheme.light,
      home: const Scaffold(
        body: ArahListItem(title: 'Feira', subtitle: 'Sábado'),
      ),
    ));
    final title = tester.widget<Text>(find.text('Feira'));
    expect(title.style?.color, AppColors.light.onSurface);
    final subtitle = tester.widget<Text>(find.text('Sábado'));
    expect(subtitle.style?.color, AppColors.light.onSurfaceVariant);
  });

  testWidgets('galeria do design system monta sem erro', (tester) async {
    tester.view.physicalSize = const Size(390 * 2, 844 * 2);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(MaterialApp(
      theme: AppTheme.dark,
      home: const DesignSystemGalleryScreen(),
    ));
    expect(find.text('Design system'), findsOneWidget);
    await tester.drag(find.byType(ListView), const Offset(0, -3000));
    await tester.pump();
    expect(tester.takeException(), isNull);
  });
}
