import 'dart:async';

import 'package:arah_app/features/connections/data/models/connection_privacy.dart';
import 'package:arah_app/features/connections/data/repositories/connections_repository.dart';
import 'package:arah_app/features/connections/presentation/providers/connection_privacy_provider.dart';
import 'package:arah_app/features/connections/presentation/screens/connection_privacy_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeConnectionsRepository implements ConnectionsRepository {
  _FakeConnectionsRepository({this.fail = false});

  final bool fail;
  final saved = <Map<String, dynamic>>[];

  @override
  Future<ConnectionPrivacy> getPrivacy() async => ConnectionPrivacy.fromJson({
        'whoCanAddMe': 'Anyone',
        'whoCanSeeMyConnections': 'MyConnections',
        'showConnectionsInProfile': true,
      });

  @override
  Future<ConnectionPrivacy> updatePrivacy(ConnectionPrivacy privacy) async {
    if (fail) throw Exception('recusado');
    saved.add(privacy.toJson());
    return privacy;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(ConnectionsRepository repo) => ProviderScope(
      overrides: [connectionsRepositoryProvider.overrideWithValue(repo)],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: ConnectionPrivacyScreen(),
      ),
    );

/// Responde quando o teste mandar, para simular requisições lentas.
class _SlowConnectionsRepository extends _FakeConnectionsRepository {
  final gates = <Completer<void>>[];

  @override
  Future<ConnectionPrivacy> updatePrivacy(ConnectionPrivacy privacy) async {
    final gate = Completer<void>();
    gates.add(gate);
    await gate.future;
    saved.add(privacy.toJson());
    return privacy;
  }
}

void main() {
  test('duas escolhas seguidas gravam em ordem e a última vence', () async {
    final repo = _SlowConnectionsRepository();
    final container = ProviderContainer(
      overrides: [connectionsRepositoryProvider.overrideWithValue(repo)],
    );
    addTearDown(container.dispose);
    final sub = container.listen(connectionPrivacyProvider, (_, __) {});
    addTearDown(sub.close);
    final notifier = container.read(connectionPrivacyProvider.notifier);
    await Future<void>.delayed(Duration.zero);
    final base = container.read(connectionPrivacyProvider).value!;

    final first = notifier.update(base.copyWith(whoCanAddMe: WhoCanAddMe.residentsOnly));
    final second = notifier.update(base.copyWith(whoCanAddMe: WhoCanAddMe.disabled));
    await Future<void>.delayed(Duration.zero);
    // Só uma requisição por vez.
    expect(repo.gates, hasLength(1));
    repo.gates[0].complete();
    await Future<void>.delayed(Duration.zero);
    expect(container.read(connectionPrivacyProvider).value!.whoCanAddMe,
        WhoCanAddMe.disabled);
    expect(repo.gates, hasLength(2));
    repo.gates[1].complete();
    await Future.wait([first, second]);

    expect(repo.saved.map((j) => j['whoCanAddMe']), ['ResidentsOnly', 'Disabled']);
    expect(container.read(connectionPrivacyProvider).value!.whoCanAddMe,
        WhoCanAddMe.disabled);
  });

  test('nomes da API em PascalCase, ida e volta', () {
    const privacy = ConnectionPrivacy(
      whoCanAddMe: WhoCanAddMe.residentsOnly,
      whoCanSeeConnections: WhoCanSeeConnections.territoryMembers,
      showConnectionsInProfile: false,
    );
    final json = privacy.toJson();
    expect(json['whoCanAddMe'], 'ResidentsOnly');
    expect(json['whoCanSeeMyConnections'], 'TerritoryMembers');
    final back = ConnectionPrivacy.fromJson(json);
    expect(back.whoCanAddMe, WhoCanAddMe.residentsOnly);
    expect(back.whoCanSeeConnections, WhoCanSeeConnections.territoryMembers);
    expect(back.showConnectionsInProfile, isFalse);
  });

  testWidgets('escolher grava na hora', (tester) async {
    final repo = _FakeConnectionsRepository();
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.text('Privacidade das conexões'), findsOneWidget);
    await tester.tap(find.text('Só moradores'));
    await tester.pumpAndSettle();

    expect(repo.saved.single['whoCanAddMe'], 'ResidentsOnly');
    expect(repo.saved.single['whoCanSeeMyConnections'], 'MyConnections');
  });

  test('tela fechada não envia a escolha que ficou na fila', () async {
    final repo = _SlowConnectionsRepository();
    final container = ProviderContainer(
      overrides: [connectionsRepositoryProvider.overrideWithValue(repo)],
    );
    addTearDown(container.dispose);
    final sub = container.listen(connectionPrivacyProvider, (_, __) {});
    final notifier = container.read(connectionPrivacyProvider.notifier);
    await Future<void>.delayed(Duration.zero);
    final base = container.read(connectionPrivacyProvider).value!;

    final first = notifier.update(base.copyWith(whoCanAddMe: WhoCanAddMe.residentsOnly));
    notifier.update(base.copyWith(whoCanAddMe: WhoCanAddMe.disabled)).ignore();
    sub.close();
    await Future<void>.delayed(Duration.zero);
    repo.gates[0].complete();
    await first;
    await Future<void>.delayed(Duration.zero);

    expect(repo.gates, hasLength(1));
    expect(repo.saved.map((j) => j['whoCanAddMe']), ['ResidentsOnly']);
  });

  testWidgets('se a API recusar, volta e avisa', (tester) async {
    final repo = _FakeConnectionsRepository(fail: true);
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Ninguém'));
    await tester.pumpAndSettle();

    expect(find.text('Não foi possível salvar a privacidade agora.'),
        findsOneWidget);
    final container = ProviderScope.containerOf(
        tester.element(find.byType(ConnectionPrivacyScreen)));
    expect(container.read(connectionPrivacyProvider).value?.whoCanAddMe,
        WhoCanAddMe.anyone);
  });
}
