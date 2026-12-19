import 'dart:convert';

import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/founding/presentation/founding_providers.dart';
import 'package:arah_app/features/moderation/data/models/work_item.dart';
import 'package:arah_app/features/moderation/presentation/providers/moderation_provider.dart';
import 'package:arah_app/features/moderation/presentation/screens/moderation_screen.dart';
import 'package:arah_app/features/moderation/presentation/widgets/signal_decision_sheet.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

/// Fila com um sinal externo; guarda as decisões de sinal.
class _FakeModerationNotifier extends ModerationNotifier {
  _FakeModerationNotifier(super.ref, List<WorkItem> items) {
    state = ModerationState(items: items, summaryItems: items);
  }

  static final decisions = <Map<String, Object?>>[];

  @override
  Future<void> refresh() async {}

  @override
  Future<void> decideSignal(
    WorkItem item, {
    required String outcome,
    String? notes,
    String? title,
    String? summary,
    String? severity,
    DateTime? validUntilUtc,
  }) async {
    decisions.add({'outcome': outcome, 'notes': notes, 'validUntil': validUntilUtc});
  }
}

WorkItem _signal({String? expires}) => WorkItem(
      id: 's1',
      type: 'SIGNALREVIEW',
      status: 'REQUIRESHUMANREVIEW',
      subjectType: 'SIGNAL_MATCH',
      createdAtUtc: DateTime.utc(2026, 12, 18, 10),
      payloadJson: jsonEncode({
        'title': 'Enchente no Rio do Peixe',
        'summary': 'Nível subindo',
        'severity': 'warning',
        'attribution': 'dados via World Monitor · fonte: GDACS',
        'score': 86,
        'scoreParts': [
          {'label': 'gravidade', 'points': 50},
          {'label': 'confiança da fonte', 'points': 16},
          {'label': 'área no território', 'points': 20},
        ],
        if (expires != null) 'expiresAtUtc': expires,
      }),
    );

Widget _app(List<WorkItem> items) => ProviderScope(
      overrides: [
        currentTerritoryFoundingProvider.overrideWithValue(null),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        currentTerritoryItemProvider.overrideWithValue(null),
        currentTerritoryNameProvider.overrideWithValue('Socorro'),
        moderationProvider.overrideWith((ref) => _FakeModerationNotifier(ref, items)),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: ModerationScreen(),
      ),
    );

/// Abre a folha de decisão direto, sem depender da posição do card na tela.
Widget _sheetHost(WorkItem item, String preset, void Function(SignalDecision?) onResult) => MaterialApp(
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: Scaffold(
        body: Builder(
          builder: (context) => TextButton(
            onPressed: () async => onResult(await SignalDecisionSheet.show(context, item, preset)),
            child: const Text('abrir'),
          ),
        ),
      ),
    );

void main() {
  setUp(_FakeModerationNotifier.decisions.clear);

  testWidgets('sinal na fila mostra fonte, gravidade e a nota em parcelas', (tester) async {
    await tester.pumpWidget(_app([_signal(expires: '2026-12-19T10:00:00Z')]));
    await tester.pumpAndSettle();

    expect(find.text('Enchente no Rio do Peixe'), findsOneWidget);
    expect(find.text('Fonte: dados via World Monitor · fonte: GDACS'), findsOneWidget);
    expect(find.text('nota 86'), findsOneWidget); // selo da nota
    // As parcelas abrem só quando pedidas.
    expect(find.byKey(const Key('signal-score-parts')), findsNothing);
    expect(tester.getSize(find.byKey(const Key('signal-score-toggle'))).height, greaterThanOrEqualTo(44));
    tester.widget<InkWell>(find.byKey(const Key('signal-score-toggle'))).onTap!();
    await tester.pumpAndSettle();
    expect(find.text('gravidade 50 · confiança da fonte 16 · área no território 20'), findsOneWidget);
    expect(find.textContaining('vale até'), findsOneWidget);
  });

  testWidgets('recusar pede justificativa antes de enviar', (tester) async {
    SignalDecision? result;
    await tester.pumpWidget(_sheetHost(_signal(expires: '2026-12-19T10:00:00Z'), 'REJECT', (d) => result = d));
    await tester.tap(find.text('abrir'));
    await tester.pumpAndSettle();

    await tester.tap(find.byKey(const Key('signal-submit')));
    await tester.pumpAndSettle();
    expect(find.text('Escreva a justificativa'), findsOneWidget);
    expect(result, isNull);

    await tester.enterText(find.byKey(const Key('signal-notes')), 'Fora da área do território');
    await tester.tap(find.byKey(const Key('signal-submit')));
    await tester.pumpAndSettle();
    expect(result!.outcome, 'REJECT');
    expect(result!.notes, 'Fora da área do território');
  });

  testWidgets('sinal sem validade: aprovar vira ajuste com a validade escolhida', (tester) async {
    SignalDecision? result;
    await tester.pumpWidget(_sheetHost(_signal(), 'APPROVE', (d) => result = d));
    await tester.tap(find.text('abrir'));
    await tester.pumpAndSettle();

    expect(find.text('O sinal veio sem validade. Vale por:'), findsOneWidget);
    await tester.enterText(find.byKey(const Key('signal-notes')), 'Vale até amanhã');
    await tester.ensureVisible(find.byKey(const Key('signal-submit')));
    await tester.tap(find.byKey(const Key('signal-submit')));
    await tester.pumpAndSettle();

    expect(result!.outcome, 'ADJUST');
    expect(result!.validUntilUtc, isNotNull);
  });
}
