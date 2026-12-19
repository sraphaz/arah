import 'package:arah_app/core/design_system.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/intelligence/data/intelligence_policy_repository.dart';
import 'package:arah_app/features/intelligence/presentation/intelligence_policy_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeRepo implements IntelligencePolicyRepository {
  IntelligencePolicy? saved;
  int scenarios = 0;

  @override
  Future<IntelligencePolicy> get(String territoryId) async => throw UnimplementedError();

  @override
  Future<IntelligencePolicy> save(String territoryId, IntelligencePolicy policy) async => saved = policy;

  @override
  Future<ScenarioOutcome> runScenario(String territoryId) async {
    scenarios++;
    return const ScenarioOutcome(3, 3, 0);
  }

  @override
  Future<IntelligenceOpsStatus> opsStatus() async => throw UnimplementedError();

  @override
  Future<void> setEmergencyOff(bool off) async {}
}

IntelligencePolicy _policy({bool edit = true, bool admin = false}) => IntelligencePolicy.fromJson({
      'enabledCategories': ['clima', 'desastre'],
      'reviewThreshold': 40,
      'reviewSlaMinutes': 60,
      'minNotifySeverity': 'warning',
      'autoPublishCategories': ['desastre'],
      'isDefault': false,
      'categories': [
        {'key': 'clima', 'onByDefault': true},
        {'key': 'desastre', 'onByDefault': true},
        {'key': 'infraestrutura'},
        {'key': 'saude', 'neverAutoPublish': true},
      ],
      'severities': ['info', 'watch', 'warning', 'emergency'],
      'viewerCanEdit': edit,
      'viewerCanRunScenario': admin,
      'changes': [
        {
          'changedAtUtc': '2026-12-18T10:00:00Z',
          'before': {'reviewThreshold': 40, 'reviewSlaMinutes': 60, 'minNotifySeverity': 'warning', 'enabledCategories': ['clima'], 'autoPublishCategories': []},
          'after': {'reviewThreshold': 70, 'reviewSlaMinutes': 60, 'minNotifySeverity': 'warning', 'enabledCategories': ['clima'], 'autoPublishCategories': []},
        },
      ],
    });

Widget _app(_FakeRepo repo, IntelligencePolicy policy, {IntelligenceOpsStatus? ops}) => ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        intelligencePolicyRepositoryProvider.overrideWithValue(repo),
        intelligencePolicyProvider('t1').overrideWith((ref) async => policy),
        intelligenceOpsProvider.overrideWith((ref) async =>
            ops ?? const IntelligenceOpsStatus(enabled: true, emergencyOff: false, providers: [])),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: IntelligencePolicyScreen(),
      ),
    );

void main() {
  testWidgets('curadoria desliga uma categoria e salva: a publicação sozinha dela sai junto', (tester) async {
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(repo, _policy()));
    await tester.pumpAndSettle();

    expect(find.text('Sensível: sempre passa pela curadoria'), findsOneWidget);
    final list = find.byType(Scrollable).first;
    await tester.scrollUntilVisible(find.byKey(const ValueKey('policy-auto-desastre')), 200, scrollable: list);
    // Nada mudou ainda: a barra de salvar não aparece.
    expect(find.byKey(const Key('policy-save-bar')), findsNothing);

    // Os controles são acionados direto (sem depender de onde a rolagem parou).
    await tester.scrollUntilVisible(find.byKey(const ValueKey('policy-category-switch-desastre')), -200, scrollable: list);
    tester.widget<Switch>(find.byKey(const ValueKey('policy-category-switch-desastre'))).onChanged!(false);
    await tester.pumpAndSettle();

    await tester.scrollUntilVisible(find.byKey(const ValueKey('policy-sla-30')), 200, scrollable: list);
    tester.widget<ArahChip>(find.byKey(const ValueKey('policy-sla-30'))).onTap!();
    await tester.pumpAndSettle();
    // A publicação sozinha de "desastre" saiu junto com a categoria.
    await tester.scrollUntilVisible(find.byKey(const ValueKey('policy-auto-clima')), 200, scrollable: list);
    expect(find.byKey(const ValueKey('policy-auto-desastre')), findsNothing);
    // Com mudança, a barra presa embaixo aparece.
    expect(find.byKey(const Key('policy-save-bar')), findsOneWidget);
    tester.widget<ArahButton>(find.byKey(const Key('policy-save'))).onPressed!();
    await tester.pumpAndSettle();

    final json = repo.saved!.toJson();
    expect(json['enabledCategories'], ['clima']);
    expect(json['autoPublishCategories'], isEmpty);
    expect(json['reviewSlaMinutes'], 30);
  });

  testWidgets('quem não é da curadoria vê a política em frases, com o histórico', (tester) async {
    await tester.pumpWidget(_app(_FakeRepo(), _policy(edit: false)));
    await tester.pumpAndSettle();

    expect(find.byKey(const Key('policy-read-only')), findsOneWidget);
    expect(find.text('Entram: Clima, Desastres.'), findsOneWidget);
    expect(find.textContaining('Publicam sem revisão (com selo): Desastres'), findsOneWidget);
    // Sem controles para quem não pode mudar.
    expect(find.byType(Switch), findsNothing);
    expect(find.byKey(const Key('policy-save')), findsNothing);
    await tester.scrollUntilVisible(find.byWidgetPredicate((w) => w.key is ValueKey<String> && (w.key! as ValueKey<String>).value.startsWith('policy-change-')), 200, scrollable: find.byType(Scrollable).first);
    expect(find.textContaining('nota mínima 40 → 70'), findsOneWidget);
    expect(find.byKey(const Key('run-scenario')), findsNothing);
  });

  testWidgets('administração vê a quebra de contrato e gera os sinais de demonstração', (tester) async {
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(
      repo,
      _policy(admin: true),
      ops: IntelligenceOpsStatus.fromJson({
        'enabled': true,
        'emergencyOff': false,
        'providers': [
          {
            'key': 'world-monitor',
            'enabled': true,
            'quotaUsedToday': 4,
            'dailyQuota': 200,
            'health': 'Healthy',
            'lastRunAtUtc': '2026-12-18T10:00:00Z',
            'lastFetched': 5,
            'lastStored': 0,
            'lastRejected': 5,
            'contractDrift': true,
            'driftDetail': 'resposta sem a lista',
          },
        ],
      }),
    ));
    await tester.pumpAndSettle();

    final list = find.byType(Scrollable).first;
    await tester.scrollUntilVisible(find.byKey(const ValueKey('ops-provider-world-monitor')), 200, scrollable: list);
    expect(find.textContaining('world-monitor · Saudável'), findsOneWidget);
    await tester.scrollUntilVisible(find.byKey(const ValueKey('ops-drift-world-monitor')), 200, scrollable: list);
    expect(find.textContaining('O formato da resposta mudou: resposta sem a lista'), findsOneWidget);
    await tester.scrollUntilVisible(find.byKey(const Key('run-scenario')), 200, scrollable: list);
    expect(find.byKey(const ValueKey('ops-emergency')), findsOneWidget);
    tester.widget<ArahButton>(find.byKey(const Key('run-scenario'))).onPressed!();
    await tester.pumpAndSettle();
    expect(repo.scenarios, 1);
    expect(find.text('3 sinais de demonstração na fila da curadoria.'), findsOneWidget);
  });
}
