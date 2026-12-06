import 'dart:convert';
import 'dart:typed_data';

import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

/// Responde 401 ao token velho e 200 ao novo.
class _TokenAdapter implements HttpClientAdapter {
  int calls = 0;

  @override
  Future<ResponseBody> fetch(RequestOptions options, Stream<Uint8List>? requestStream, Future<void>? cancelFuture) async {
    calls++;
    final auth = options.headers['Authorization']?.toString() ?? '';
    final ok = auth == 'Bearer novo';
    return ResponseBody.fromString(
      jsonEncode(ok ? {'ok': true} : {'error': 'expired'}),
      ok ? 200 : 401,
      headers: {
        Headers.contentTypeHeader: ['application/json'],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

void main() {
  const config = AppConfig(bffBaseUrl: 'http://bff');

  test('401 com token vencido renova o acesso e repete o pedido, sem deslogar', () async {
    var loggedOut = false;
    var refreshes = 0;
    final client = BffClient(
      config: config,
      accessToken: 'velho',
      onUnauthorized: () => loggedOut = true,
      onRefreshToken: () async {
        refreshes++;
        return 'novo';
      },
    );
    final adapter = _TokenAdapter();
    client.dio.httpClientAdapter = adapter;

    final response = await client.get('feed', 'territory-feed');

    expect(response.statusCode, 200);
    expect(refreshes, 1);
    expect(adapter.calls, 2);
    expect(loggedOut, isFalse);
  });

  test('renovação que falha desloga', () async {
    var loggedOut = false;
    final client = BffClient(
      config: config,
      accessToken: 'velho',
      onUnauthorized: () => loggedOut = true,
      onRefreshToken: () async => null,
    );
    client.dio.httpClientAdapter = _TokenAdapter();

    await expectLater(client.get('feed', 'territory-feed'), throwsA(anything));
    expect(loggedOut, isTrue);
  });

  test('upload multipart com token vencido é reenviado com o token novo', () async {
    final client = BffClient(
      config: config,
      accessToken: 'velho',
      onRefreshToken: () async => 'novo',
    );
    final adapter = _TokenAdapter();
    client.dio.httpClientAdapter = adapter;

    final response = await client.postMultipart(
      'media',
      'upload',
      formData: FormData.fromMap({'file': MultipartFile.fromBytes([1, 2, 3], filename: 'a.jpg')}),
    );

    expect(response.statusCode, 200);
    expect(adapter.calls, 2);
  });
}
