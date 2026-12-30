import 'dart:async';

import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/alerts/data/models/alert_item.dart';
import 'package:arah_app/features/alerts/data/models/official_alert.dart';
import 'package:arah_app/features/alerts/presentation/providers/alerts_provider.dart';
import 'package:arah_app/features/demands/data/demand.dart';
import 'package:arah_app/features/events/data/models/event_item.dart';
import 'package:arah_app/features/marketplace/data/models/marketplace_item.dart';
import 'package:arah_app/features/governance/data/models/voting.dart';
import 'package:arah_app/features/home/presentation/providers/territory_attention_providers.dart';
import 'package:arah_app/features/projects/data/project.dart';
import 'package:arah_app/features/projects/presentation/projects_providers.dart';
import 'package:arah_app/features/services/presentation/screens/my_territory_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

Widget _app({
  required Future<List<EventItem>> Function() events,
  required Future<List<Voting>> Function() votings,
  Future<List<Project>> Function()? projects,
  List<Demand> opportunities = const [],
  List<MarketplaceSearchItem> products = const [],
  List<AlertItem> alerts = const [],
  List<OfficialAlert> official = const [],
  List<String> uncheckedSources = const [],
  Future<OfficialAlerts>? officialRead,
}) {
  return ProviderScope(
    overrides: [
      selectedTerritoryIdValueProvider.overrideWith((ref) => 't1'),
      currentTerritoryNameProvider.overrideWith((ref) => 'Socorro'),
      upcomingEventsProvider('t1').overrideWith((ref) => events()),
      openVotingsProvider('t1').overrideWith((ref) => votings()),
      projectsNeedingHelpProvider('t1').overrideWith((ref) => projects == null ? Future.value(const <Project>[]) : projects()),
      projectDetailProvider.overrideWith((ref, id) async => throw Exception('sem rede no teste')),
      territoryOpportunitiesProvider('t1').overrideWith((ref) async => opportunities),
      territoryProductsProvider('t1').overrideWith((ref) async => products),
      territoryOpenAlertsProvider('t1').overrideWith((ref) async => alerts),
      officialAlertsProvider('t1').overrideWith(
          (ref) => officialRead ?? Future.value(OfficialAlerts(items: official, uncheckedSources: uncheckedSources))),
    ],
    child: MaterialApp(
      theme: AppTheme.dark,
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: const Scaffold(body: MyTerritoryScreen()),
    ),
  );
}

void main() {

  testWidgets('fonte oficial que não respondeu aparece mesmo sem mais nada na tela', (tester) async {
    await tester.pumpWidget(_app(
      events: () async => const [],
      votings: () async => const [],
      uncheckedSources: const ['INMET'],
    ));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('my-territory-official-unchecked')), findsOneWidget);
  });

  testWidgets('enquanto os alertas oficiais não chegam, não diz que nada precisa de ajuda', (tester) async {
    final read = Completer<OfficialAlerts>();
    await tester.pumpWidget(_app(
      events: () async => const [],
      votings: () async => const [],
      officialRead: read.future,
    ));
    await tester.pump();
    await tester.pump(const Duration(seconds: 1));
    expect(find.byKey(const ValueKey('needs-you-loading')), findsOneWidget);
    expect(find.text('Nada pedindo ajuda agora'), findsNothing);

    read.complete(const OfficialAlerts());
    await tester.pumpAndSettle();
    expect(find.text('Nada pedindo ajuda agora'), findsOneWidget);
  });

  testWidgets('Precisa de você mostra eventos e votações abertas', (tester) async {
    tester.view.physicalSize = const Size(780, 1688);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);

    final start = DateTime.now().toUtc().add(const Duration(days: 2));
    await tester.pumpWidget(_app(
      events: () async => [
        EventItem(
          id: 'e1',
          territoryId: 't1',
          title: 'Mutirão de plantio',
          startsAtUtc: start,
          endsAtUtc: start.add(const Duration(hours: 4)),
          locationLabel: 'Ponte Velha',
          status: 'SCHEDULED',
        ),
      ],
      votings: () async => [
        Voting(
          id: 'v1',
          territoryId: 't1',
          createdByUserId: 'u1',
          type: 'Poll',
          title: 'Ponto de coleta',
          description: '',
          options: const ['Praça', 'Escola'],
          visibility: 'Public',
          status: 'Open',
          createdAtUtc: DateTime.now().toUtc(),
          updatedAtUtc: DateTime.now().toUtc(),
        ),
      ],
    ));
    await tester.pumpAndSettle();

    expect(find.text('Mutirão de plantio'), findsOneWidget);
    expect(find.text('Ponto de coleta'), findsOneWidget);
    expect(find.text('Nada pedindo ajuda agora'), findsNothing);
  });

  testWidgets('alerta oficial em vigor aparece primeiro, mesmo sem mais nada no território', (tester) async {
    tester.view.physicalSize = const Size(780, 1688);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);

    await tester.pumpWidget(_app(
      events: () async => const [],
      votings: () async => const [],
      official: const [
        OfficialAlert(postId: 'p9', title: 'Aviso de onda de calor — grande perigo', severity: 'emergency', attribution: 'Fonte: INMET'),
      ],
    ));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('my-territory-official-p9')), findsOneWidget);
    expect(find.text('Grande perigo'), findsOneWidget);
    expect(find.text('Nada pedindo ajuda agora'), findsNothing);
  });

  testWidgets('Precisa de você mostra erro com tentar de novo quando nada carrega',
      (tester) async {
    tester.view.physicalSize = const Size(780, 1688);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);

    await tester.pumpWidget(_app(
      events: () async => throw Exception('offline'),
      votings: () async => throw Exception('offline'),
    ));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('needs-you-error')), findsOneWidget);
    expect(find.text('Nada pedindo ajuda agora'), findsNothing);
  });

  testWidgets('Precisa de você mantém o que carregou quando uma fonte falha',
      (tester) async {
    tester.view.physicalSize = const Size(780, 1688);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);

    final start = DateTime.now().toUtc().add(const Duration(days: 1));
    await tester.pumpWidget(_app(
      events: () async => [
        EventItem(
          id: 'e1',
          territoryId: 't1',
          title: 'Feira de trocas',
          startsAtUtc: start,
          endsAtUtc: start.add(const Duration(hours: 2)),
          status: 'SCHEDULED',
        ),
      ],
      votings: () async => throw Exception('offline'),
    ));
    await tester.pumpAndSettle();

    expect(find.text('Feira de trocas'), findsOneWidget);
    expect(find.byKey(const ValueKey('needs-you-error')), findsNothing);
  });

  testWidgets('Precisa de você traz projeto com necessidades em aberto', (tester) async {
    tester.view.physicalSize = const Size(780, 1688);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);

    await tester.pumpWidget(_app(
      events: () async => const [],
      votings: () async => const [],
      projects: () async => const [
        Project(
          id: 'p1',
          territoryId: 't1',
          title: 'Mata ciliar do Rio do Peixe',
          goal: 'Replantar a margem',
          area: 'Regeneration',
          status: 'Active',
          creatorName: 'Joana',
          openNeedCount: 2,
        ),
      ],
    ));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('needs-you-project-p1')), findsOneWidget);
    expect(find.text('Mata ciliar do Rio do Peixe'), findsOneWidget);
    expect(find.text('Projeto · 2 necessidades em aberto'), findsOneWidget);
    // As funções saíram da tela: ficam na busca, no fim.
    expect(find.text('Demandas'), findsNothing);
    await tester.scrollUntilVisible(find.byKey(const ValueKey('my-territory-search')), 300, scrollable: find.byType(Scrollable).first);
    expect(find.byKey(const ValueKey('my-territory-search')), findsOneWidget);
  });

  testWidgets('território vivo: oportunidades com a pessoa, produtos e avisos', (tester) async {
    tester.view.physicalSize = const Size(780, 4000);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);

    await tester.pumpWidget(_app(
      events: () async => const [],
      votings: () async => const [],
      opportunities: const [
        Demand(id: 'd1', territoryId: 't1', kind: 'Service', direction: 'Offer', title: 'Empresto roçadeira', creatorId: 'u2', creatorName: 'Marcos Silva'),
      ],
      products: const [
        MarketplaceSearchItem(id: 'm1', title: 'Mel de florada', description: '', priceAmount: 38, currency: 'BRL', storeName: 'Sítio Boa Vista'),
      ],
      alerts: [
        AlertItem(id: 'a1', title: 'Rio mais turvo', description: 'Depois da chuva', status: 'OPEN', createdAtUtc: DateTime.utc(2026, 12, 21)),
      ],
    ));
    await tester.pumpAndSettle();

    expect(find.text('Oportunidades'), findsOneWidget);
    expect(find.text('Empresto roçadeira'), findsOneWidget);
    expect(find.text('Oferta · Marcos Silva'), findsOneWidget);
    expect(find.text('Feito aqui perto'), findsOneWidget);
    expect(find.text('Mel de florada'), findsOneWidget);
    expect(find.text('Para saber'), findsOneWidget);
    expect(find.text('Rio mais turvo'), findsOneWidget);
    expect(find.text('Nada pedindo ajuda agora'), findsNothing);
  });
}
