import 'package:arah_app/core/utils/relative_time.dart';
import 'package:arah_app/features/intelligence/data/intelligence_repository.dart';
import 'package:arah_app/features/intelligence/presentation/widgets/intelligence_alert_panel.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

Widget _host(Widget Function(BuildContext) build) => MaterialApp(
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: Scaffold(body: Builder(builder: build)),
    );

void main() {
  test('o texto do post do alerta perde as linhas geradas (o painel mostra)', () {
    const content = 'Nível do rio subindo.\n\nGravidade: emergência · válido até hoje 23:00\n'
        'Publicado automaticamente pela política do território.\nFonte: dados via World Monitor · fonte: GDACS — https://gdacs.org';
    expect(alertPostSummary(content), 'Nível do rio subindo.');
    expect(alertPostSummary('Só texto.'), 'Só texto.');
    // Com o resumo do alerta, usa ele (uma linha começando com "Fonte:" no resumo não some).
    expect(alertPostSummary(content, summary: 'Fonte: Defesa Civil.\nEvite a ponte.'), 'Fonte: Defesa Civil.\nEvite a ponte.');
    // Sem resumo e só com as linhas geradas: fica vazio (o painel mostra o resto).
    expect(alertPostSummary('Gravidade: alerta\nFonte: GDACS'), '');
  });

  testWidgets('datas: "há 20 min", "hoje 19:29", "amanhã", "ontem"', (tester) async {
    late BuildContext ctx;
    await tester.pumpWidget(_host((c) {
      ctx = c;
      return const SizedBox();
    }));
    final now = DateTime(2026, 12, 19, 10, 0);
    expect(relativeAgoLabel(ctx, now.subtract(const Duration(seconds: 20)), now: now), 'agora');
    expect(relativeAgoLabel(ctx, now.subtract(const Duration(minutes: 20)), now: now), 'há 20 min');
    expect(relativeAgoLabel(ctx, now.subtract(const Duration(hours: 3)), now: now), 'há 3 h');
    expect(dayTimeLabel(ctx, DateTime(2026, 12, 19, 19, 29), now: now), 'hoje 19:29');
    expect(dayTimeLabel(ctx, DateTime(2026, 12, 20, 8, 0), now: now), 'amanhã 08:00');
    expect(dayTimeLabel(ctx, DateTime(2026, 12, 18, 18, 0), now: now), 'ontem 18:00');
  });

  testWidgets('painel do alerta: gravidade, validade, fonte e "Ver alerta"', (tester) async {
    var opened = false;
    final alert = TerritorialAlert.fromJson({
      'id': 'a1',
      'postId': 'p1',
      'title': 'Rio pode transbordar',
      'severity': 'emergency',
      'status': 'active',
      'sourceBlock': 'Fonte: dados via World Monitor · fonte: GDACS',
      'validUntilUtc': DateTime.now().add(const Duration(hours: 3)).toUtc().toIso8601String(),
    });
    await tester.pumpWidget(_host((_) => IntelligenceAlertPanel(alert: alert, onOpen: () => opened = true)));
    await tester.pumpAndSettle();

    expect(find.textContaining('Emergência · vale até'), findsOneWidget);
    expect(find.text('Fonte: dados via World Monitor · fonte: GDACS'), findsOneWidget);
    expect(find.byKey(const Key('alert-panel-auto')), findsNothing);
    await tester.tap(find.text('Ver alerta'));
    expect(opened, isTrue);
  });

  testWidgets('publicado sem revisão mantém o selo; encerrado sem linha do tempo não inventa hora', (tester) async {
    final alert = TerritorialAlert.fromJson({
      'id': 'a2',
      'title': 'Chuva forte',
      'severity': 'watch',
      'status': 'ended',
      'autoPublished': true,
      'sourceBlock': 'Fonte: Open-Meteo',
      'validUntilUtc': DateTime.now().add(const Duration(hours: 5)).toUtc().toIso8601String(),
    });
    await tester.pumpWidget(_host((_) => IntelligenceAlertPanel(alert: alert, onOpen: () {})));
    await tester.pumpAndSettle();

    expect(find.byKey(const Key('alert-panel-auto')), findsOneWidget);
    expect(find.text('Atenção · Encerrado'), findsOneWidget);
  });
}
