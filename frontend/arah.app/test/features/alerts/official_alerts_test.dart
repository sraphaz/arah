import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/alerts/data/models/official_alert.dart';
import 'package:arah_app/features/alerts/data/repositories/alerts_repository.dart';
import 'package:arah_app/features/alerts/presentation/providers/alerts_provider.dart';
import 'package:arah_app/features/alerts/presentation/screens/alerts_screen.dart';
import 'package:arah_app/features/alerts/presentation/widgets/official_alert_panel.dart';
import 'package:arah_app/features/intelligence/data/intelligence_repository.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _EmptyCommunity extends AlertsNotifier {
  _EmptyCommunity(super.ref);

  @override
  Future<void> refresh() async => state = const AlertsState();
}

/// A primeira leitura traz os alertas; as outras falham.
class _OneGoodRead implements AlertsRepository {
  _OneGoodRead(this.alerts);

  final OfficialAlerts alerts;
  int reads = 0;

  @override
  Future<OfficialAlerts> listOfficial(String territoryId) async => ++reads == 1 ? alerts : throw Exception('offline');

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _localized(Widget home) => MaterialApp(
      theme: AppTheme.dark,
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: home,
    );

Widget _screen(Future<OfficialAlerts> Function() official) => ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWith((ref) => 't1'),
        alertsProvider.overrideWith((ref) => _EmptyCommunity(ref)),
        territoryIntelligenceAlertsProvider('t1').overrideWith((ref) async => const <TerritorialAlert>[]),
        officialAlertsProvider('t1').overrideWith((ref) => official()),
      ],
      child: _localized(const AlertsScreen()),
    );

void main() {
  const heat = OfficialAlert(
    postId: 'p1',
    title: 'Aviso de onda de calor — grande perigo',
    severity: 'emergency',
    attribution: 'Fonte: INMET',
  );

  test('o resumo do feed tira a linha técnica e corta em palavra inteira', () {
    const content = 'INMET publica aviso iniciando em: 25/12/2026 00:00. Chuva entre 20 e 30 mm/h ou até 50 mm/dia, '
        'ventos intensos (40-60 km/h), e queda de granizo. Baixo risco de corte de energia elétrica, estragos em plantações.\n\n'
        'Em caso de rajadas de vento: não se abrigue debaixo de árvores.\n\nFonte: INMET';
    final summary = officialAlertSummary(content);
    expect(summary, startsWith('Chuva entre 20 e 30 mm/h'));
    expect(summary, endsWith('…'));
    expect(summary.length, lessThanOrEqualTo(141));
    expect(summary, isNot(contains('árvores')));
    expect(officialAlertSummary('Só isto.'), 'Só isto.');
  });

  testWidgets('com alerta oficial em vigor, a tela Alertas nunca diz "Nenhum alerta ativo"', (tester) async {
    await tester.pumpWidget(_screen(() async => const OfficialAlerts(items: [heat])));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('official-alert-p1')), findsOneWidget);
    expect(find.text('Oficiais'), findsOneWidget);
    expect(find.byKey(const Key('call-199')), findsOneWidget);
    expect(find.text('Nenhum alerta ativo'), findsNothing);
    expect(find.text('Nenhum aviso dos vizinhos agora.'), findsOneWidget);
  });

  testWidgets('fonte sem resposta: diz que não conferiu, em vez de dizer que não há alerta', (tester) async {
    await tester.pumpWidget(_screen(() async => const OfficialAlerts(uncheckedSources: ['INMET — avisos meteorológicos'])));
    await tester.pumpAndSettle();

    expect(find.byKey(const Key('official-alerts-unchecked')), findsOneWidget);
    expect(find.textContaining('INMET — avisos meteorológicos'), findsOneWidget);
    expect(find.text('Nenhum alerta ativo'), findsNothing);
  });

  testWidgets('sem conexão com os alertas oficiais também não diz que não há alerta', (tester) async {
    await tester.pumpWidget(_screen(() async => throw Exception('offline')));
    await tester.pumpAndSettle();

    expect(find.byKey(const Key('official-alerts-unchecked')), findsOneWidget);
    expect(find.text('Nenhum alerta ativo'), findsNothing);
  });

  test('alerta vencido sai da lista e o próximo vencimento é o mais perto', () {
    final now = DateTime.now();
    OfficialAlert at(String id, DateTime? expires) =>
        OfficialAlert(postId: id, title: id, attribution: 'INMET', expiresAt: expires);
    final soon = now.add(const Duration(minutes: 1));
    final alerts = OfficialAlerts(items: [
      at('vencido', now.subtract(const Duration(minutes: 1))),
      at('depois', now.add(const Duration(hours: 3))),
      at('logo', soon),
      at('sem prazo', null),
    ]);
    expect(alerts.items.map((a) => a.postId), ['depois', 'logo', 'sem prazo']);
    expect(alerts.nextExpiry, soon);
  });

  test('cada alerta sai quando vence, mesmo com as atualizações falhando', () async {
    final now = DateTime.now();
    OfficialAlert expiring(String id, int ms) =>
        OfficialAlert(postId: id, title: id, attribution: 'INMET', expiresAt: now.add(Duration(milliseconds: ms)));
    final repo = _OneGoodRead(OfficialAlerts(items: [expiring('primeiro', 200), expiring('segundo', 1600)]));
    final container = ProviderContainer(overrides: [alertsRepositoryProvider.overrideWithValue(repo)]);
    addTearDown(container.dispose);
    final seen = <List<String>>[];
    container.listen(officialAlertsProvider('t1'), (_, next) => seen.add([...?next.valueOrNull?.items.map((a) => a.postId)]));

    // O vencimento do primeiro pede a segunda leitura, que falha; o do segundo ainda precisa avisar a tela.
    await Future<void>.delayed(const Duration(milliseconds: 3500));
    expect(repo.reads, 3);
    expect(seen, contains(equals(['segundo'])));
    expect(seen.last, isEmpty);
  });

  testWidgets('atualização que falha depois de um "sem alertas" volta a dizer que não conferiu', (tester) async {
    var calls = 0;
    await tester.pumpWidget(_screen(() async => calls++ == 0 ? const OfficialAlerts() : throw Exception('offline')));
    await tester.pumpAndSettle();
    expect(find.text('Nenhum alerta ativo'), findsOneWidget);

    ProviderScope.containerOf(tester.element(find.byType(AlertsScreen))).invalidate(officialAlertsProvider('t1'));
    await tester.pumpAndSettle();
    expect(find.byKey(const Key('official-alerts-unchecked')), findsOneWidget);
    expect(find.text('Nenhum alerta ativo'), findsNothing);
  });

  testWidgets('tudo conferido e sem alerta: "Nenhum alerta ativo"', (tester) async {
    await tester.pumpWidget(_screen(() async => const OfficialAlerts()));
    await tester.pumpAndSettle();

    expect(find.text('Nenhum alerta ativo'), findsOneWidget);
    expect(find.byKey(const Key('official-alerts')), findsNothing);
  });

  testWidgets('painel: grau escrito e telefones só em risco alto', (tester) async {
    var opened = false;
    await tester.pumpWidget(_localized(Scaffold(body: OfficialAlertPanel(alert: heat, onOpen: () => opened = true))));
    await tester.pumpAndSettle();
    expect(find.text('Grande perigo'), findsOneWidget);
    expect(find.byKey(const Key('call-193')), findsOneWidget);
    await tester.tap(find.text('Ver completo'));
    expect(opened, isTrue);

    const watch = OfficialAlert(postId: 'p2', title: 'Aviso de tempestade', severity: 'watch', attribution: 'Fonte: INMET');
    await tester.pumpWidget(_localized(const Scaffold(body: OfficialAlertPanel(alert: watch))));
    await tester.pumpAndSettle();
    expect(find.text('Perigo potencial'), findsOneWidget);
    expect(find.byKey(const Key('call-193')), findsNothing);
    expect(find.text('Ver completo'), findsNothing);
  });
}
