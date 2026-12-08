import 'dart:convert';
import 'dart:typed_data';

import 'package:arah_app/app_router.dart';
import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/network/email_confirmation_signal.dart';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

/// Responde sempre com o mesmo status e corpo.
class _FixedAdapter implements HttpClientAdapter {
  _FixedAdapter(this.status, this.body);
  final int status;
  final Map<String, dynamic> body;

  @override
  Future<ResponseBody> fetch(RequestOptions options, Stream<Uint8List>? requestStream, Future<void>? cancelFuture) async =>
      ResponseBody.fromString(jsonEncode(body), status, headers: {
        Headers.contentTypeHeader: ['application/json'],
      });

  @override
  void close({bool force = false}) {}
}

void main() {
  const config = AppConfig(bffBaseUrl: 'http://bff');

  test('403 email_not_confirmed vira ApiException reconhecível e avisa o shell', () async {
    final before = emailNotConfirmedSignal.value;
    final client = BffClient(config: config, accessToken: 't');
    client.dio.httpClientAdapter = _FixedAdapter(403, {'error': 'Confirm your email before doing this.', 'code': emailNotConfirmedCode});

    final error = await client.post('feed', 'create-post', body: {}).then<Object?>((_) => null, onError: (Object e) => e);

    expect(error, isA<ApiException>());
    final api = error! as ApiException;
    expect(api.isEmailNotConfirmed, isTrue);
    expect(api.userMessage, contains('Confirme seu e-mail'));
    expect(emailNotConfirmedSignal.value, before + 1);
  });

  test('outros 403 não disparam o aviso de e-mail', () async {
    final before = emailNotConfirmedSignal.value;
    final client = BffClient(config: config, accessToken: 't');
    client.dio.httpClientAdapter = _FixedAdapter(403, {'error': 'Forbidden'});

    await expectLater(client.post('feed', 'create-post', body: {}), throwsA(isA<ApiException>()));
    expect(emailNotConfirmedSignal.value, before);
  });

  test('o link de confirmação do e-mail abre a tela própria', () {
    expect(initialLocationFor(Uri.parse('https://app.example/confirm-email?token=abc')), '/confirm-email?token=abc');
    expect(deepLinkRedirect(Uri.parse('/confirm-email?token=abc')), isNull);
  });
}
