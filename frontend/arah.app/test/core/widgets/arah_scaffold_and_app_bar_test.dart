import 'package:arah_app/core/theme/app_design_tokens.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/core/widgets/arah_app_bar.dart';
import 'package:arah_app/core/widgets/arah_icon_button.dart';
import 'package:arah_app/core/widgets/arah_scaffold.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  testWidgets('ArahScaffold pinta a cor de superfície por baixo do gradiente',
      (tester) async {
    await tester.pumpWidget(
      MaterialApp(
        theme: AppTheme.dark,
        home: const ArahScaffold(
          showWatermark: false,
          body: SizedBox.shrink(),
        ),
      ),
    );

    final surface = tester.widget<ColoredBox>(
      find
          .descendant(
            of: find.byType(ArahScaffold),
            matching: find.byType(ColoredBox),
          )
          .first,
    );
    expect(surface.color, AppDesignTokens.surface);
  });

  testWidgets('ArahAppBar mostra título, voltar e ações', (tester) async {
    var backs = 0;
    await tester.pumpWidget(
      MaterialApp(
        theme: AppTheme.dark,
        home: ArahScaffold(
          showWatermark: false,
          appBar: ArahAppBar(
            title: const Text('Eventos'),
            onBack: () => backs++,
            actions: const [Icon(Icons.done_all)],
          ),
          body: const SizedBox.shrink(),
        ),
      ),
    );

    expect(find.text('Eventos'), findsOneWidget);
    expect(find.byIcon(Icons.done_all), findsOneWidget);
    await tester.tap(find.byType(ArahIconButton));
    expect(backs, 1);
  });

  testWidgets('ArahAppBar soma a altura do bottom', (tester) async {
    const bar = ArahAppBar(
      title: Text('Chat'),
      bottom: PreferredSize(
        preferredSize: Size.fromHeight(48),
        child: SizedBox(height: 48),
      ),
    );
    expect(bar.preferredSize.height, 108);
  });
}
