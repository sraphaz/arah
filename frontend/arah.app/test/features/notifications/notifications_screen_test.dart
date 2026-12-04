import 'dart:async';
import 'dart:convert';

import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/features/notifications/data/repositories/notifications_repository.dart';
import 'package:arah_app/features/notifications/presentation/providers/notifications_provider.dart';
import 'package:arah_app/features/notifications/presentation/screens/notifications_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _FakeNotificationsRepository implements NotificationsRepository {
  _FakeNotificationsRepository(this.items);

  final List<NotificationItem> items;
  final readIds = <String>[];
  var readAllCalls = 0;

  @override
  Future<NotificationsPage> getPaged({int pageNumber = 1, int pageSize = 20}) async =>
      NotificationsPage(items: items, hasMore: false, pageNumber: pageNumber);

  @override
  Future<void> markAsRead(String id) async => readIds.add(id);

  @override
  Future<int> markAllAsRead() async {
    readAllCalls++;
    return items.where((n) => !n.isRead).length;
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

/// Marcar uma falha (quando [failRead] completa); marcar todas funciona.
class _FailingReadRepository extends _FakeNotificationsRepository {
  _FailingReadRepository(super.items);

  final failRead = Completer<void>();

  @override
  Future<void> markAsRead(String id) async {
    await failRead.future;
    throw Exception('falhou');
  }
}

NotificationItem _item(String id, String kind, {Map<String, String>? data, bool read = false, Duration age = const Duration(hours: 3)}) =>
    NotificationItem(
      id: id,
      title: 'Título $id',
      body: 'Corpo $id',
      kind: kind,
      dataJson: data == null ? null : jsonEncode(data),
      createdAtUtc: DateTime.now().toUtc().subtract(age),
      readAtUtc: read ? DateTime.now().toUtc() : null,
    );

void main() {
  setUp(() => SharedPreferences.setMockInitialValues({}));

  group('NotificationItem.route', () {
    test('post abre o detalhe com território', () {
      final item = _item('n1', 'post.created', data: {'postId': 'p1', 'territoryId': 't1'});
      expect(item.family, 'post');
      expect(item.route, '/post?territoryId=t1&postId=p1');
    });

    test('sem ids do post não tem destino', () {
      expect(_item('n1', 'comment.created').route, isNull);
    });

    test('famílias conhecidas vão para a tela do assunto', () {
      expect(_item('a', 'event.created').route, '/events');
      expect(_item('b', 'connection.request').route, '/connections');
      expect(_item('c', 'terms.published').route, '/legal/terms');
      expect(_item('d', 'payment.approved').route, '/subscriptions');
      expect(_item('e', 'algo.novo').route, isNull);
    });

    test('dataJson inválido vira mapa vazio', () {
      final item = NotificationItem(
        id: 'x',
        title: 't',
        kind: 'post.created',
        dataJson: '{oops',
        createdAtUtc: DateTime.utc(2026, 1, 1),
      );
      expect(item.data, isEmpty);
    });
  });

  testWidgets('hora relativa, marcar todas e abrir o post', (tester) async {
    final repo = _FakeNotificationsRepository([
      _item('n1', 'post.created', data: {'postId': 'p1', 'territoryId': 't1'}),
      _item('n2', 'event.created', read: true, age: const Duration(minutes: 5)),
    ]);
    final router = GoRouter(
      initialLocation: '/notifications',
      routes: [
        GoRoute(path: '/notifications', builder: (_, __) => const NotificationsScreen()),
        GoRoute(
          path: '/post',
          builder: (_, state) => Text('POST ${state.uri.queryParameters['postId']}'),
        ),
      ],
    );
    await tester.pumpWidget(ProviderScope(
      overrides: [notificationsRepositoryProvider.overrideWithValue(repo)],
      child: MaterialApp.router(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        routerConfig: router,
      ),
    ));
    await tester.pumpAndSettle();

    expect(find.text('3h'), findsOneWidget);
    expect(find.text('5min'), findsOneWidget);

    await tester.tap(find.byTooltip('Marcar todas como lidas'));
    await tester.pumpAndSettle();
    expect(repo.readAllCalls, 1);
    // Sem não lidas, o botão sai do cabeçalho.
    expect(find.byTooltip('Marcar todas como lidas'), findsNothing);

    await tester.tap(find.text('Título n1'));
    await tester.pumpAndSettle();
    expect(find.text('POST p1'), findsOneWidget);
  });

  test('falha ao marcar uma não desfaz o que o "marcar todas" confirmou', () async {
    final repo = _FailingReadRepository([
      _item('n1', 'post.created'),
      _item('n2', 'event.created'),
    ]);
    final container = ProviderContainer(
      overrides: [notificationsRepositoryProvider.overrideWithValue(repo)],
    );
    addTearDown(container.dispose);
    final sub = container.listen(notificationsProvider, (_, __) {});
    addTearDown(sub.close);
    final notifier = container.read(notificationsProvider.notifier);
    // Espera a carga inicial terminar (um único giro do loop não basta em máquina lenta).
    await pumpEventQueue();

    final items = container.read(notificationsProvider).items;
    final pending = notifier.markAsRead(items.first);
    // n2 já foi lida de outro jeito enquanto a n1 esperava a API.
    await notifier.markAllAsRead();
    repo.failRead.complete();
    await pending;

    final after = container.read(notificationsProvider).items;
    expect(after.every((n) => n.isRead), isTrue);
  });

  test('falha ao marcar uma, sozinha, volta só ela para não lida', () async {
    final repo = _FailingReadRepository([
      _item('n1', 'post.created'),
      _item('n2', 'event.created', read: true),
    ]);
    final container = ProviderContainer(
      overrides: [notificationsRepositoryProvider.overrideWithValue(repo)],
    );
    addTearDown(container.dispose);
    final sub = container.listen(notificationsProvider, (_, __) {});
    addTearDown(sub.close);
    final notifier = container.read(notificationsProvider.notifier);
    await Future<void>.delayed(Duration.zero);

    final pending =
        notifier.markAsRead(container.read(notificationsProvider).items.first);
    expect(container.read(notificationsProvider).items.first.isRead, isTrue);
    repo.failRead.complete();
    await pending;

    final after = container.read(notificationsProvider).items;
    expect(after.firstWhere((n) => n.id == 'n1').isRead, isFalse);
    expect(after.firstWhere((n) => n.id == 'n2').isRead, isTrue);
  });
}

