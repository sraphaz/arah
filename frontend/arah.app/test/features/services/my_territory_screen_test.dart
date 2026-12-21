import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/events/data/models/event_item.dart';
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
}) {
  return ProviderScope(
    overrides: [
      selectedTerritoryIdValueProvider.overrideWith((ref) => 't1'),
      currentTerritoryNameProvider.overrideWith((ref) => 'Socorro'),
      upcomingEventsProvider('t1').overrideWith((ref) => events()),
      openVotingsProvider('t1').overrideWith((ref) => votings()),
      projectsNeedingHelpProvider('t1').overrideWith((ref) => projects == null ? Future.value(const <Project>[]) : projects()),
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
    await tester.scrollUntilVisible(find.text('Projetos'), 300, scrollable: find.byType(Scrollable).first);
    expect(find.text('Projetos'), findsOneWidget);
  });
}
