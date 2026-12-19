import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/storage/secure_storage_service.dart';
import 'package:arah_app/features/auth/data/repositories/auth_repository.dart';
import 'package:flutter_test/flutter_test.dart';

/// Armazenamento compartilhado entre "abas": [rotateAfterFirstRead] simula outra aba renovando
/// a sessão logo depois que esta leu o refresh token.
class _SharedStorage extends SecureStorageService {
  _SharedStorage({this.rotateAfterFirstRead = false});

  final bool rotateAfterFirstRead;
  String refresh = 'refresh-antigo';
  String access = 'acesso-vencido';
  String expiry = DateTime.now().subtract(const Duration(minutes: 30)).toIso8601String();
  int refreshReads = 0;
  int clears = 0;

  @override
  Future<String?> readRefreshToken() async {
    refreshReads++;
    final value = refresh;
    if (rotateAfterFirstRead && refreshReads == 1) {
      refresh = 'refresh-novo';
      access = 'acesso-novo';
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
    AuthRepository(config: const AppConfig(bffBaseUrl: 'http://127.0.0.1:9'), secureStorage: storage);

void main() {
  test('outra aba renovou primeiro: esta aba usa a sessão nova em vez de sair', () async {
    final storage = _SharedStorage(rotateAfterFirstRead: true);

    final session = await _repo(storage).refresh();

    expect(session?.accessToken, 'acesso-novo');
    expect(storage.clears, 0);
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

    expect(session?.accessToken, 'acesso-vencido');
    expect(storage.clears, 0);
  });
}
