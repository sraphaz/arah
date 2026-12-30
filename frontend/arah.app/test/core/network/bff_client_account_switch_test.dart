import 'dart:convert';
import 'dart:typed_data';

import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/app_providers.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/core/storage/secure_storage_service.dart';
import 'package:arah_app/features/auth/data/models/auth_models.dart';
import 'package:arah_app/features/auth/data/repositories/auth_repository.dart';
import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

const _config = AppConfig(bffBaseUrl: 'http://bff');

AuthSession _session(String userId, String token) =>
    AuthSession(user: AuthUser(id: userId, displayName: userId), accessToken: token);

class _FakeAuthRepository extends AuthRepository {
  _FakeAuthRepository() : super(config: _config, secureStorage: SecureStorageService());

  int refreshes = 0;
  int logouts = 0;

  @override
  Future<AuthSession?> restoreSession() async => _session('ana', 'ana-1');

  @override
  Future<AuthSession?> refresh({bool Function()? stillCurrent}) async {
    refreshes++;
    return _session('ana', 'ana-2');
  }

  @override
  Future<void> logout() async => logouts++;
}

/// Recusa o primeiro acesso da Ana, depois de rodar [meanwhile], e aceita qualquer outro.
class _ExpiredAdapter implements HttpClientAdapter {
  _ExpiredAdapter([this.meanwhile]);

  final void Function()? meanwhile;
  final tokens = <String?>[];

  @override
  Future<ResponseBody> fetch(RequestOptions options, Stream<Uint8List>? requestStream, Future<void>? cancelFuture) async {
    final token = options.headers['Authorization']?.toString();
    tokens.add(token);
    final expired = token == 'Bearer ana-1';
    if (expired) meanwhile?.call();
    return ResponseBody.fromString(
      jsonEncode({'ok': !expired}),
      expired ? 401 : 200,
      headers: {
        Headers.contentTypeHeader: ['application/json'],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

void main() {
  late _FakeAuthRepository auth;
  late ProviderContainer container;

  setUp(() async {
    auth = _FakeAuthRepository();
    container = ProviderContainer(overrides: [
      appConfigProvider.overrideWithValue(_config),
      authRepositoryProvider.overrideWithValue(auth),
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
    ]);
    addTearDown(container.dispose);
    await container.read(authStateProvider.future);
  });

  BffClient client(_ExpiredAdapter adapter) => container.read(bffClientProvider)..dio.httpClientAdapter = adapter;

  test('na mesma conta, o acesso vencido é renovado e o pedido é refeito', () async {
    final adapter = _ExpiredAdapter();

    final response = await client(adapter).put('stays', 'l1/favorite');

    expect(response.statusCode, 200);
    expect(adapter.tokens, ['Bearer ana-1', 'Bearer ana-2']);
    expect(auth.logouts, 0);
  });

  test('se outra pessoa entrou no meio, o pedido antigo falha e não mexe na conta dela', () async {
    final adapter = _ExpiredAdapter(() {
      container.read(authStateProvider.notifier).setSession(_session('bia', 'bia-1'));
      container.read(bffClientProvider); // as telas passam a usar o cliente da conta nova
    });

    await expectLater(client(adapter).put('stays', 'l1/favorite'), throwsA(anything));

    expect(adapter.tokens, ['Bearer ana-1']);
    expect(auth.refreshes, 0);
    expect(auth.logouts, 0);
    expect(container.read(accessTokenProvider), 'bia-1');
  });
}
