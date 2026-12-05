import 'package:arah_app/core/config/firebase_config.dart';
import 'package:arah_app/core/push/push_messaging.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('AC-PUSH-4: tocar no push abre o mesmo assunto do aviso', () {
    expect(pushRouteFor({'kind': 'wallet.received', 'territoryId': 't1'}), '/wallet');
    expect(pushRouteFor({'kind': 'delivery.accepted', 'deliveryId': 'd1'}), '/deliveries/d1');
    expect(pushRouteFor({'kind': 'merchant.kyc.rejected', 'storeId': 's1'}), '/store-fiscal?storeId=s1');
    // Tipo sem tela própria, ou sem tipo: abre Avisos.
    expect(pushRouteFor({'kind': 'system.unknown'}), '/notifications');
    expect(pushRouteFor(const {}), '/notifications');
  });

  test('AC-PUSH-4: sem Firebase (testes, web ou build sem configuração), o push fica desligado', () async {
    final client = FirebasePushMessagingClient();
    expect(await client.token(), isNull);
    expect(await client.initialOpen(), isNull);
    expect(FirebaseConfig.currentPlatform(), isNull);
  });
}
