import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/connections/data/models/connection_item.dart';
import 'package:arah_app/features/connections/data/repositories/connections_repository.dart';
import 'package:arah_app/features/connections/presentation/providers/connection_privacy_provider.dart';
import 'package:arah_app/features/connections/presentation/screens/connections_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

ConnectionItem _item(
  String id, {
  required String status,
  required String direction,
  required String other,
  required String name,
}) =>
    ConnectionItem.fromJson({
      'id': id,
      'requesterUserId': direction == 'Incoming' ? other : 'me',
      'targetUserId': direction == 'Incoming' ? 'me' : other,
      'status': status,
      'direction': direction,
      'otherUserId': other,
      'otherDisplayName': name,
      'requestedAtUtc': '2026-11-02T10:00:00Z',
      'respondedAtUtc': status == 'Accepted' ? '2026-11-03T10:00:00Z' : null,
    });

class _FakeConnections implements ConnectionsRepository {
  _FakeConnections(this.items);

  List<ConnectionItem> items;
  final accepted = <String>[];
  final rejected = <String>[];
  final removed = <String>[];

  @override
  Future<List<ConnectionItem>> listConnections({String? territoryId, String? status}) async =>
      items;

  @override
  Future<void> accept(String connectionId) async {
    accepted.add(connectionId);
    items = [
      for (final i in items)
        i.id == connectionId
            ? _item(i.id,
                status: 'Accepted',
                direction: 'Incoming',
                other: i.otherUserId!,
                name: i.otherDisplayName!)
            : i,
    ];
  }

  @override
  Future<void> reject(String connectionId) async {
    rejected.add(connectionId);
    items = items.where((i) => i.id != connectionId).toList();
  }

  @override
  Future<void> remove(String connectionId) async {
    removed.add(connectionId);
    items = items.where((i) => i.id != connectionId).toList();
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(ConnectionsRepository repo) => ProviderScope(
      overrides: [
        connectionsRepositoryProvider.overrideWithValue(repo),
        currentUserIdProvider.overrideWithValue('me'),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: ConnectionsScreen(),
      ),
    );

void main() {
  testWidgets('separa recebidos, conexões e enviados, com nomes e status em português',
      (tester) async {
    final repo = _FakeConnections([
      _item('c1', status: 'Pending', direction: 'Incoming', other: 'u1', name: 'Dona Lúcia'),
      _item('c2', status: 'Accepted', direction: 'Outgoing', other: 'u2', name: 'Seu Tonho'),
      _item('c3', status: 'Pending', direction: 'Outgoing', other: 'u3', name: 'Marina'),
    ]);
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.text('Pedidos recebidos · 1'), findsOneWidget);
    expect(find.text('Suas conexões · 1'), findsOneWidget);
    expect(find.text('Pedidos enviados · 1'), findsOneWidget);
    expect(find.text('Dona Lúcia'), findsOneWidget);
    expect(find.text('Seu Tonho'), findsOneWidget);
    expect(find.text('Marina'), findsOneWidget);
    expect(find.text('Quer se conectar com você'), findsOneWidget);
    expect(find.text('Aguardando resposta'), findsOneWidget);
    // Pedido enviado não aparece mais como "Conexão ativa", nem status cru em inglês.
    expect(find.text('Conexão ativa'), findsNothing);
    expect(find.textContaining('Pending'), findsNothing);
    expect(find.textContaining('Accepted'), findsNothing);
  });

  testWidgets('aceitar move o pedido para as conexões', (tester) async {
    final repo = _FakeConnections([
      _item('c1', status: 'Pending', direction: 'Incoming', other: 'u1', name: 'Dona Lúcia'),
    ]);
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Aceitar'));
    await tester.pumpAndSettle();

    expect(repo.accepted, ['c1']);
    expect(find.text('Pedidos recebidos · 1'), findsNothing);
    expect(find.text('Suas conexões · 1'), findsOneWidget);
  });

  testWidgets('cancelar pedido enviado pede confirmação', (tester) async {
    final repo = _FakeConnections([
      _item('c3', status: 'Pending', direction: 'Outgoing', other: 'u3', name: 'Marina'),
    ]);
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Cancelar pedido'));
    await tester.pumpAndSettle();
    expect(find.text('Cancelar o pedido de conexão para Marina?'), findsOneWidget);

    // Mantém: nada acontece.
    await tester.tap(find.text('Manter'));
    await tester.pumpAndSettle();
    expect(repo.removed, isEmpty);

    await tester.tap(find.text('Cancelar pedido'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Cancelar pedido'));
    await tester.pumpAndSettle();
    expect(repo.removed, ['c3']);
    expect(find.text('Marina'), findsNothing);
  });

  testWidgets('desfazer conexão pede confirmação', (tester) async {
    final repo = _FakeConnections([
      _item('c2', status: 'Accepted', direction: 'Outgoing', other: 'u2', name: 'Seu Tonho'),
    ]);
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    await tester.tap(find.byTooltip('Desfazer conexão'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Desfazer a conexão com Seu Tonho?'), findsOneWidget);
    await tester.tap(find.widgetWithText(FilledButton, 'Desfazer conexão'));
    await tester.pumpAndSettle();
    expect(repo.removed, ['c2']);
  });
}
