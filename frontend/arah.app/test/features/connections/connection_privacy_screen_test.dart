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

void main() {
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
