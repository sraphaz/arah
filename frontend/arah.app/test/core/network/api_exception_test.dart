import 'package:arah_app/core/network/api_exception.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('ApiException', () {
    test('userMessage returns session expired for 401', () {
      final e = ApiException('Unauthorized', statusCode: 401);
      expect(e.isUnauthorized, isTrue);
      expect(e.userMessage, contains('Sessão expirada'));
    });

    test('userMessage returns rate limit message for 429', () {
      final e = ApiException('Too many requests', statusCode: 429);
      expect(e.isRateLimited, isTrue);
      expect(e.userMessage, contains('Muitas tentativas'));
    });

    test('userMessage returns forbidden message for 403', () {
      final e = ApiException('Forbidden', statusCode: 403);
      expect(e.isForbidden, isTrue);
      expect(e.userMessage, contains('permissão'));
    });

    test('userMessage returns server error for 500', () {
      final e = ApiException('Error', statusCode: 500);
      expect(e.userMessage, contains('instável'));
    });

    test('userMessage returns server error for 502', () {
      final e = ApiException('Bad gateway', statusCode: 502);
      expect(e.userMessage, contains('instável'));
    });

    test('404 sem texto da API vira mensagem em português', () {
      final e = ApiException('Not found', statusCode: 404);
      expect(e.userMessage, contains('Não encontramos'));
    });

    test('sem conexão não fala de BFF nem de localhost', () {
      final e = ApiException('Erro de rede: connection refused');
      expect(e.userMessage, isNot(contains('BFF')));
      expect(e.userMessage, isNot(contains('localhost')));
      expect(e.userMessage, contains('conexão'));
    });

    test('resposta 2xx ilegível não mostra "HTTP 200"', () {
      final e = ApiException('HTTP 200', statusCode: 200);
      expect(e.userMessage, isNot(contains('HTTP')));
    });

    test('mensagem técnica sem status vira genérica', () {
      expect(ApiException("type 'List<dynamic>' is not a subtype of type 'Map'").userMessage, ApiException.genericMessage);
      expect(ApiException('Resposta inválida').userMessage, ApiException.unreadableMessage);
      expect(ApiException('Título é obrigatório.').userMessage, 'Título é obrigatório.');
    });

    test('toString includes message and statusCode', () {
      final e = ApiException('Fail', statusCode: 400);
      expect(e.toString(), contains('ApiException'));
      expect(e.toString(), contains('Fail'));
      expect(e.toString(), contains('400'));
    });
  });
}
