import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/founding/data/territory_founding.dart';
import 'package:arah_app/features/founding/presentation/founding_providers.dart';
import 'package:arah_app/features/moderation/data/models/work_item.dart';
import 'package:arah_app/features/moderation/presentation/providers/moderation_provider.dart';
import 'package:arah_app/features/moderation/presentation/screens/moderation_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

/// Fila controlada, sem rede.
class _FakeModerationNotifier extends ModerationNotifier {
  _FakeModerationNotifier(super.ref, List<WorkItem> items) {
    state = ModerationState(items: items, summaryItems: items);
  }

  static final decisions = <String>[];

  @override
  Future<void> refresh() async {}

  @override
  Future<void> decideItem(WorkItem item, String outcome, {String? notes}) async {
    decisions.add('${item.type}:${item.id}:$outcome');
  }
}

Widget _app(List<WorkItem> items, {TerritoryFounding? founding}) => ProviderScope(
      overrides: [
        currentTerritoryFoundingProvider.overrideWithValue(founding),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        currentTerritoryItemProvider.overrideWithValue(null),
        currentTerritoryNameProvider.overrideWithValue('Camburi'),
        moderationProvider.overrideWith((ref) => _FakeModerationNotifier(ref, items)),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: ModerationScreen(),
      ),
    );

void main() {
  testWidgets('Gestão mostra curador, números e a fila com aprovar/recusar',
      (tester) async {
    await tester.pumpWidget(_app([
      WorkItem(
        id: 'w1',
        type: 'MODERATIONCASE',
        status: 'PENDING',
        subjectType: 'Post sinalizado',
        createdAtUtc: DateTime.utc(2026, 12, 1, 10),
      ),
    ]));
    await tester.pumpAndSettle();

    expect(find.text('Você é curador de Camburi'), findsOneWidget);
    expect(find.text('Na curadoria'), findsOneWidget);
    expect(find.text('Post sinalizado'), findsOneWidget);
    expect(find.text('Aprovar'), findsOneWidget);
    expect(find.text('Rejeitar'), findsOneWidget);
  });

  testWidgets('item em revisão humana conta como na curadoria, não decidido',
      (tester) async {
    await tester.pumpWidget(_app([
      WorkItem(
        id: 'w1',
        type: 'RESIDENCYVERIFICATION',
        status: 'REQUIRESHUMANREVIEW',
        subjectType: 'Confirmar residência',
        createdAtUtc: DateTime.utc(2026, 12, 1, 10),
      ),
      WorkItem(
        id: 'w2',
        type: 'MODERATIONCASE',
        status: 'COMPLETED',
        subjectType: 'Post antigo',
        createdAtUtc: DateTime.utc(2026, 11, 20, 10),
      ),
    ]));
    await tester.pumpAndSettle();

    // Na curadoria = 1 (revisão humana), Decididos = 1 (concluído).
    expect(find.text('1'), findsNWidgets(2));
    expect(find.text('Aprovar'), findsOneWidget);
    // A Gestão ganhou o atalho de Recursos do território: o segundo item da fila fica mais abaixo.
    await tester.scrollUntilVisible(find.text('Concluído'), 200, scrollable: find.byType(Scrollable).first);
    expect(find.text('Concluído'), findsOneWidget);
  });

  testWidgets('denúncia mostra o que foi denunciado e o motivo', (tester) async {
    await tester.pumpWidget(_app([
      WorkItem(
        id: 'w1',
        type: 'MODERATIONCASE',
        status: 'REQUIRESHUMANREVIEW',
        subjectType: 'REPORT',
        createdAtUtc: DateTime.utc(2026, 12, 1, 10),
        payloadJson: '{"reportId":"r1","targetType":"STAYLISTING","targetId":"s1",'
            '"reason":"SPAM","targetLabel":"Quarto com janela"}',
      ),
    ]));
    await tester.pumpAndSettle();

    expect(find.text('Hospedagem: Quarto com janela'), findsOneWidget);
    expect(find.textContaining('Motivo: Spam ou golpe'), findsOneWidget);
    expect(find.text('REPORT'), findsNothing);
  });

  testWidgets('fila vazia mostra a mensagem de fila zerada', (tester) async {
    await tester.pumpWidget(_app(const []));
    await tester.pumpAndSettle();

    expect(find.text('Fila de curadoria zerada. Bom trabalho!'), findsOneWidget);
    await tester.scrollUntilVisible(find.text('Abrir nova votação'), 200,
        scrollable: find.byType(Scrollable).first);
    expect(find.text('Abrir nova votação'), findsOneWidget);
  });

  testWidgets('AC-F14P-4: proposta de território aparece na fila da curadoria com aprovar e recusar', (tester) async {
    _FakeModerationNotifier.decisions.clear();
    await tester.pumpWidget(_app([
      WorkItem(
        id: 'w9',
        type: 'TerritoryProposal',
        status: 'RequiresHumanReview',
        subjectType: 'TERRITORY_PROPOSAL',
        createdAtUtc: DateTime.utc(2026, 12, 1, 10),
        payloadJson: '{"territoryId":"p1","targetLabel":"Praia do Lázaro","city":"Ubatuba","state":"SP"}',
      ),
    ]));
    await tester.pumpAndSettle();

    expect(find.text('Proposta de território: Praia do Lázaro'), findsOneWidget);
    expect(find.textContaining('Desenhado no mapa em Ubatuba/SP'), findsOneWidget);
    expect(find.text('TERRITORY_PROPOSAL'), findsNothing);
    await tester.ensureVisible(find.text('Aprovar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Aprovar'));
    await tester.pumpAndSettle();
    expect(_FakeModerationNotifier.decisions, ['TerritoryProposal:w9:APPROVED']);
  });

  group('aviso da curadoria provisória', () {
    const note = ValueKey('provisional-curator-note');

    for (final phase in ['Founding', 'ElectionDue']) {
      testWidgets('fundadora em $phase vê o aviso', (tester) async {
        await tester.pumpWidget(_app(const [],
            founding: TerritoryFounding(territoryId: 't1', phase: phase, isFounder: true)));
        await tester.pumpAndSettle();
        expect(find.byKey(note), findsOneWidget);
      });
    }

    testWidgets('quem não é a fundadora não vê o aviso', (tester) async {
      await tester.pumpWidget(_app(const [],
          founding: const TerritoryFounding(territoryId: 't1', phase: 'Founding')));
      await tester.pumpAndSettle();
      expect(find.byKey(note), findsNothing);
    });

    testWidgets('território com curadoria eleita não mostra o aviso', (tester) async {
      await tester.pumpWidget(_app(const [],
          founding: const TerritoryFounding(territoryId: 't1', phase: 'Established', isFounder: true)));
      await tester.pumpAndSettle();
      expect(find.byKey(note), findsNothing);
    });

    testWidgets('sem dados da fundação, sem aviso', (tester) async {
      await tester.pumpWidget(_app(const []));
      await tester.pumpAndSettle();
      expect(find.byKey(note), findsNothing);
    });
  });
}
