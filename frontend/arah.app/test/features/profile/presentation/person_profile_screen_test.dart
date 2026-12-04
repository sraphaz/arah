import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/connections/data/models/connection_item.dart';
import 'package:arah_app/features/connections/data/repositories/connections_repository.dart';
import 'package:arah_app/features/connections/presentation/providers/connection_privacy_provider.dart';
import 'package:arah_app/features/profile/data/models/person_profile.dart';
import 'package:arah_app/features/profile/data/repositories/person_profile_repository.dart';
import 'package:arah_app/features/profile/presentation/providers/person_profile_provider.dart';
import 'package:arah_app/features/profile/presentation/screens/person_profile_screen.dart';
import 'package:arah_app/features/safety/presentation/providers/safety_providers.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _FakeProfiles implements PersonProfileRepository {
  _FakeProfiles({this.error});

  Object? error;
  int calls = 0;

  @override
  Future<PersonProfile> getProfile(String userId) async {
    calls++;
    if (error != null) throw error!;
    return PersonProfile.fromJson({
      'id': userId,
      'displayName': 'Dona Marta',
      'bio': 'Pescadora na praia do Meio.',
      'createdAtUtc': '2025-03-10T12:00:00Z',
      'interests': ['pesca', 'feira'],
    })!;
  }

  @override
  Future<PersonStats> getStats(String userId) async => PersonStats.fromJson({
        'postsCreated': 12,
        'eventsCreated': 1,
        'eventsParticipated': 4,
        'entitiesConfirmed': 3,
      });

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeConnections implements ConnectionsRepository {
  _FakeConnections([this.items = const []]);

  List<ConnectionItem> items;
  final requests = <String>[];

  @override
  Future<List<ConnectionItem>> listConnections({String? territoryId, String? status}) async =>
      items;

  @override
  Future<void> sendRequest({required String targetUserId, String? territoryId}) async {
    requests.add('$targetUserId@$territoryId');
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app({
  required PersonProfileRepository profiles,
  required ConnectionsRepository connections,
  String me = 'me',
  Set<String> blocked = const {},
}) =>
    ProviderScope(
      overrides: [
        personProfileRepositoryProvider.overrideWithValue(profiles),
        connectionsRepositoryProvider.overrideWithValue(connections),
        currentUserIdProvider.overrideWithValue(me),
        blockedUserIdsProvider.overrideWithValue(blocked),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: PersonProfileScreen(userId: 'u2', initialName: 'Marta'),
      ),
    );

void main() {
  setUp(() => SharedPreferences.setMockInitialValues({}));

  test('perfil público e números vêm da API', () {
    final p = PersonProfile.fromJson({
      'id': 'u2',
      'displayName': ' Dona Marta ',
      'bio': '  ',
      'interests': ['pesca', '', null],
    })!;
    expect(p.displayName, 'Dona Marta');
    expect(p.bio, isNull);
    expect(p.interests, ['pesca']);
    expect(PersonProfile.fromJson({'displayName': 'x'}), isNull);
    expect(PersonStats.fromJson({'entitiesConfirmed': 2}).placesConfirmed, 2);
  });

  test('rota do perfil codifica id e nome', () {
    expect(personProfileRoute('u 2', name: 'Dona Marta'), '/people/u%202?name=Dona%20Marta');
    expect(personProfileRoute('u2'), '/people/u2');
  });

  testWidgets('mostra quem é, os números e pede conexão', (tester) async {
    final connections = _FakeConnections();
    await tester.pumpWidget(_app(profiles: _FakeProfiles(), connections: connections));
    await tester.pumpAndSettle();

    expect(find.text('Dona Marta'), findsOneWidget);
    expect(find.text('Pescadora na praia do Meio.'), findsOneWidget);
    expect(find.text('12'), findsOneWidget);
    expect(find.text('5'), findsOneWidget); // 1 criado + 4 frequentados
    expect(find.text('pesca'), findsOneWidget);
    expect(find.text('Mensagem'), findsOneWidget);

    await tester.tap(find.text('Conectar'));
    await tester.pumpAndSettle();
    expect(connections.requests, ['u2@t1']);
  });

  testWidgets('já conectados não mostra "Conectar"', (tester) async {
    final connections = _FakeConnections([
      ConnectionItem.fromJson({
        'id': 'c1',
        'requesterUserId': 'me',
        'targetUserId': 'u2',
        'status': 'Accepted',
      }),
    ]);
    await tester.pumpWidget(_app(profiles: _FakeProfiles(), connections: connections));
    await tester.pumpAndSettle();
    expect(find.text('Conectados'), findsOneWidget);
    expect(find.text('Conectar'), findsNothing);
  });

  testWidgets('perfil privado explica em vez de dar erro', (tester) async {
    await tester.pumpWidget(_app(
      profiles: _FakeProfiles(error: ApiException('Forbidden', statusCode: 403)),
      connections: _FakeConnections(),
    ));
    await tester.pumpAndSettle();
    expect(find.text('Perfil privado'), findsOneWidget);
    expect(find.text('Marta mostra o perfil só para algumas pessoas.'), findsOneWidget);
  });

  testWidgets('quem foi bloqueado não ganha botões de contato', (tester) async {
    await tester.pumpWidget(_app(
      profiles: _FakeProfiles(),
      connections: _FakeConnections(),
      blocked: {'u2'},
    ));
    await tester.pumpAndSettle();
    expect(find.text('Mensagem'), findsNothing);
    expect(find.textContaining('Você bloqueou Dona Marta'), findsOneWidget);
  });

  testWidgets('o próprio perfil não tem ações de contato', (tester) async {
    await tester.pumpWidget(_app(
      profiles: _FakeProfiles(),
      connections: _FakeConnections(),
      me: 'u2',
    ));
    await tester.pumpAndSettle();
    expect(find.text('Mensagem'), findsNothing);
    expect(find.byIcon(Icons.more_horiz), findsNothing);
  });

  testWidgets('pessoa que não existe', (tester) async {
    await tester.pumpWidget(_app(
      profiles: _FakeProfiles(error: ApiException('Not found', statusCode: 404)),
      connections: _FakeConnections(),
    ));
    await tester.pumpAndSettle();
    expect(find.text('Pessoa não encontrada.'), findsOneWidget);
  });

  testWidgets('erro de rede oferece tentar de novo', (tester) async {
    final profiles = _FakeProfiles(error: ApiException('Falha', statusCode: 500));
    await tester.pumpWidget(_app(profiles: profiles, connections: _FakeConnections()));
    await tester.pumpAndSettle();
    expect(find.text('Dona Marta'), findsNothing);

    profiles.error = null;
    await tester.tap(find.text('Tentar de novo'));
    await tester.pumpAndSettle();
    expect(find.text('Dona Marta'), findsOneWidget);
    expect(profiles.calls, 2);
  });

  testWidgets('pedido que eu enviei aparece como enviado', (tester) async {
    await tester.pumpWidget(_app(
      profiles: _FakeProfiles(),
      connections: _FakeConnections([
        ConnectionItem.fromJson({
          'id': 'c1',
          'requesterUserId': 'me',
          'targetUserId': 'u2',
          'status': 'Pending',
        }),
      ]),
    ));
    await tester.pumpAndSettle();
    expect(find.text('Pedido enviado'), findsOneWidget);
  });

  testWidgets('pedido recebido leva às conexões e atualiza na volta', (tester) async {
    final connections = _FakeConnections([
      ConnectionItem.fromJson({
        'id': 'c1',
        'requesterUserId': 'u2',
        'targetUserId': 'me',
        'status': 'Pending',
      }),
    ]);
    final router = GoRouter(
      initialLocation: '/people/u2',
      routes: [
        GoRoute(
          path: '/people/:id',
          builder: (_, s) => PersonProfileScreen(userId: s.pathParameters['id']!),
        ),
        GoRoute(
          path: '/connections',
          builder: (context, _) => Scaffold(
            body: TextButton(
              onPressed: () => context.pop(),
              child: const Text('voltar'),
            ),
          ),
        ),
      ],
    );
    await tester.pumpWidget(ProviderScope(
      overrides: [
        personProfileRepositoryProvider.overrideWithValue(_FakeProfiles()),
        connectionsRepositoryProvider.overrideWithValue(connections),
        currentUserIdProvider.overrideWithValue('me'),
        blockedUserIdsProvider.overrideWithValue(const {}),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
      ],
      child: MaterialApp.router(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        routerConfig: router,
      ),
    ));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Responder pedido'));
    await tester.pumpAndSettle();
    expect(find.text('voltar'), findsOneWidget);

    // Aceitou lá: na volta, o perfil mostra "Conectados".
    connections.items = [
      ConnectionItem.fromJson({
        'id': 'c1',
        'requesterUserId': 'u2',
        'targetUserId': 'me',
        'status': 'Accepted',
      }),
    ];
    await tester.tap(find.text('voltar'));
    await tester.pumpAndSettle();
    expect(find.text('Conectados'), findsOneWidget);
  });

  testWidgets('o menu de quem foi bloqueado não oferece mensagem', (tester) async {
    await tester.pumpWidget(_app(
      profiles: _FakeProfiles(),
      connections: _FakeConnections(),
      blocked: {'u2'},
    ));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.more_horiz));
    await tester.pumpAndSettle();
    expect(find.textContaining('Mandar mensagem'), findsNothing);
    expect(find.textContaining('Denunciar'), findsWidgets);
  });
}
