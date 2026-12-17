import 'dart:typed_data';

import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

/// Responde sempre o mesmo status, sem corpo (como a API no 404 do carrinho com o Mercado desligado).
class _StatusAdapter implements HttpClientAdapter {
  _StatusAdapter(this.status);
  final int status;

  @override
  Future<ResponseBody> fetch(RequestOptions options, Stream<Uint8List>? requestStream, Future<void>? cancelFuture) async =>
      ResponseBody.fromString('', status);

  @override
  void close({bool force = false}) {}
}

Future<ApiException> _errorFor(int status) async {
  final client = BffClient(config: const AppConfig(bffBaseUrl: 'http://bff'), accessToken: 't');
  client.dio.httpClientAdapter = _StatusAdapter(status);
  try {
    await client.get('marketplace-v1', 'cart');
  } on ApiException catch (e) {
    return e;
  }
  fail('esperava ApiException');
}

void main() {
  test('404 sem texto da API não mostra a mensagem técnica do Dio', () async {
    final e = await _errorFor(404);
    expect(e.statusCode, 404);
    expect(e.userMessage, isNot(contains('RequestOptions')));
    expect(e.userMessage, contains('Não encontramos'));
  });

  test('outro 4xx sem texto da API vira mensagem curta em português', () async {
    final e = await _errorFor(409);
    expect(e.userMessage, isNot(contains('exception')));
    expect(e.userMessage, contains('Tente de novo'));
  });
}
