import 'dart:convert';

import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('notificação de alerta da inteligência abre o alerta no território dele', () {
    final item = NotificationItem(
      id: 'n1',
      title: 'Alerta: Rio do Peixe pode transbordar',
      kind: 'intelligence.alert',
      dataJson: jsonEncode({'territoryId': 'tA', 'alertId': 'a1', 'postId': 'p1'}),
      createdAtUtc: DateTime.utc(2026, 12, 18, 10),
    );
    expect(item.route, '/intelligence/alert?id=a1&territoryId=tA');
  });

  test('sem o id do alerta não há para onde ir', () {
    final item = NotificationItem(
      id: 'n2',
      title: 'Alerta',
      kind: 'intelligence.alert',
      dataJson: jsonEncode({'territoryId': 'tA'}),
      createdAtUtc: DateTime.utc(2026, 12, 18, 10),
    );
    expect(item.route, isNull);
  });
}
