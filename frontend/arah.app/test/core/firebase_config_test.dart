import 'dart:async';

import 'package:arah_app/core/config/firebase_config.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('init.json do Firebase Hosting vira as opções do app web', () {
    final options = FirebaseConfig.fromInitJson({
      'apiKey': 'AIza-teste',
      'appId': '1:123:web:abc',
      'projectId': 'arah-piloto',
      'messagingSenderId': '123',
      'authDomain': 'arah-piloto.firebaseapp.com',
      'storageBucket': 'arah-piloto.appspot.com',
    })!;
    expect(options.appId, '1:123:web:abc');
    expect(options.authDomain, 'arah-piloto.firebaseapp.com');
    expect(options.storageBucket, 'arah-piloto.appspot.com');
  });

  test('sem domínio de autenticação usa o padrão do projeto; incompleto não serve', () {
    final options = FirebaseConfig.fromInitJson({
      'apiKey': 'k',
      'appId': 'a',
      'projectId': 'arah-piloto',
      'messagingSenderId': '1',
    })!;
    expect(options.authDomain, 'arah-piloto.firebaseapp.com');
    expect(FirebaseConfig.fromInitJson({'apiKey': 'k', 'projectId': 'p'}), isNull);
    expect(FirebaseConfig.fromInitJson('não é json'), isNull);
  });

  test('o app não espera para sempre por um Firebase que não responde nem cai com o erro dele', () async {
    await FirebaseConfig.start(() => Completer<void>().future, limit: const Duration(milliseconds: 10));
    await FirebaseConfig.start(() async => throw StateError('sem configuração'));
  });

  test('com o Firebase respondendo, o app espera ele iniciar', () async {
    var started = false;
    await FirebaseConfig.start(() async {
      await Future<void>.delayed(const Duration(milliseconds: 10));
      started = true;
    });
    expect(started, isTrue);
  });
}
