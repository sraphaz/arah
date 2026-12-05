import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/storage/secure_storage_service.dart';
import 'package:arah_app/features/auth/data/repositories/auth_repository.dart';
import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _CountingStorage extends SecureStorageService {
  _CountingStorage({this.fail = false});
  bool fail;
  int clears = 0;

  @override
  Future<String?> readAccessToken() async => null;

  @override
  Future<String?> readRefreshToken() async => null;

  @override
  Future<String?> readTokenExpiry() async => null;

  @override
  Future<void> clearAuth() async {
    clears++;
    if (fail) throw Exception('storage indisponível');
  }
}

AuthRepository _repo(SecureStorageService storage) =>
    AuthRepository(config: const AppConfig(bffBaseUrl: 'http://test'), secureStorage: storage);

void main() {
  test('sair da conta sem Firebase configurado limpa as credenciais e não lança', () async {
    final storage = _CountingStorage();

    await _repo(storage).logout();

    expect(storage.clears, 1);
  });

  test('se as credenciais não saem do aparelho, a sessão não é dada como encerrada', () async {
    // restoreSession() sem token também limpa: a falha só começa depois de a sessão abrir.
    final storage = _CountingStorage();
    final container = ProviderContainer(overrides: [
      authRepositoryProvider.overrideWithValue(_repo(storage)),
    ]);
    addTearDown(container.dispose);
    await container.read(authStateProvider.future);
    final notifier = container.read(authStateProvider.notifier);
    notifier.setSession(const AuthSession(accessToken: 'token'));
    storage.fail = true;

    await expectLater(notifier.logout(), throwsException);

    expect(container.read(authStateProvider).valueOrNull?.accessToken, 'token');
  });
}
