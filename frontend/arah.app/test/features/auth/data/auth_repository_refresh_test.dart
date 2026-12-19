import 'dart:convert';

import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/storage/secure_storage_service.dart';
import 'package:arah_app/features/auth/data/repositories/auth_repository.dart';
import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:flutter_test/flutter_test.dart';

/// JWT só com o `sub` (o app lê sem validar assinatura).
String _jwt(String sub) =>
    'h.${base64Url.encode(utf8.encode('{"sub":"$sub"}')).replaceAll('=', '')}.s';

/// Armazenamento compartilhado entre "abas": [rotateAfterFirstRead] simula outra aba renovando
/// a sessão logo depois que esta leu o refresh token.
class _SharedStorage extends SecureStorageService {
  _SharedStorage({this.rotateAfterFirstRead = false, this.otherTabUser = 'u1'});

  final bool rotateAfterFirstRead;

  /// Conta com que a outra aba gravou a sessão nova.
  final String otherTabUser;
  String refresh = 'refresh-antigo';
  String access = _jwt('u1');
  String expiry = DateTime.now().subtract(const Duration(minutes: 30)).toIso8601String();
  int refreshReads = 0;
  int clears = 0;

  @override
  Future<String?> readRefreshToken() async {
    refreshReads++;
    final value = refresh;
    if (rotateAfterFirstRead && refreshReads == 1) {
      refresh = 'refresh-novo';
      access = _jwt(otherTabUser);
      expiry = DateTime.now().add(const Duration(minutes: 15)).toIso8601String();
    }
    return value;
  }

  @override
  Future<String?> readAccessToken() async => access;

  @override
  Future<String?> readTokenExpiry() async => expiry;

  @override
  Future<void> clearAuth() async => clears++;
}

// Porta fechada: a renovação falha sem resposta do servidor.
AuthRepository _repo(SecureStorageService storage) =>
    AuthRepository(config: const AppConfig(bffBaseUrl: 'http://127.0.0.1:9'), secureStorage: storage)
      ..adoptAttempts = 2
      ..adoptPollInterval = const Duration(milliseconds: 10);

void main() {
  test('outra aba renovou primeiro: esta aba usa a sessão nova em vez de sair', () async {
    final storage = _SharedStorage(rotateAfterFirstRead: true);

    final session = await _repo(storage).refresh();

    expect(jwtSubject(session?.accessToken), 'u1');
    expect(storage.clears, 0);
  });

  test('outra aba entrou com OUTRA conta: não adota a sessão dela', () async {
    final storage = _SharedStorage(rotateAfterFirstRead: true, otherTabUser: 'u2');

    final session = await _repo(storage).refresh();

    expect(session, isNull);
  });

  test('sem rede ao renovar: falha passageira, não fim de sessão', () async {
    final storage = _SharedStorage();
    final repo = _repo(storage);

    expect(await repo.refresh(), isNull);
    expect(repo.lastRefreshWasTransient, isTrue);
  });

  test('abrir o app sem conseguir falar com o servidor mantém a pessoa logada', () async {
    final storage = _SharedStorage();

    final session = await _repo(storage).restoreSession();

    expect(jwtSubject(session?.accessToken), 'u1');
    expect(storage.clears, 0);
  });

  test('falha passageira seguida de saída em outra aba: não fica marcada como passageira', () async {
    final storage = _SharedStorage();
    final repo = _repo(storage);
    await repo.refresh();
    expect(repo.lastRefreshWasTransient, isTrue);

    storage.refresh = '';
    expect(await repo.refresh(), isNull);
    expect(repo.lastRefreshWasTransient, isFalse);
  });
}
