import 'dart:convert';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../data/models/auth_models.dart';
import '../../data/repositories/auth_repository.dart';
import '../../../../core/push/push_device_registry.dart';

/// Estado global de autenticação. Inicializa com restoreSession.
final authStateProvider = AsyncNotifierProvider<AuthStateNotifier, AuthSession?>(AuthStateNotifier.new);

class AuthStateNotifier extends AsyncNotifier<AuthSession?> {
  @override
  Future<AuthSession?> build() async {
    return ref.read(authRepositoryProvider).restoreSession();
  }

  /// Verifica se o e-mail existe na base (para decidir tela de senha ou criar conta).
  Future<bool> checkEmailExists(String email) async {
    return ref.read(authRepositoryProvider).checkEmailExists(email);
  }

  Future<void> login({required String email, required String password}) async {
    _sessionGeneration++;
    state = const AsyncLoading();
    state = await AsyncValue.guard(() async {
      final session = await ref.read(authRepositoryProvider).login(email: email, password: password);
      return session;
    });
  }

  /// Criar conta: signup com email + displayName + senha (auth/signup; senha armazenada em hash).
  Future<void> signUp({required String email, required String displayName, required String password}) async {
    _sessionGeneration++;
    state = const AsyncLoading();
    state = await AsyncValue.guard(() async {
      final session = await ref.read(authRepositoryProvider).signUp(email: email, displayName: displayName, password: password);
      return session;
    });
  }

  Future<void> loginWithGoogle() async {
    _sessionGeneration++;
    state = const AsyncLoading();
    state = await AsyncValue.guard(() async {
      final session = await ref.read(authRepositoryProvider).loginWithGoogle();
      return session;
    });
  }

  /// Sai de todos os aparelhos: o servidor encerra as sessões e este aparelho sai em seguida.
  Future<void> logoutAllDevices() async {
    if (state.valueOrNull?.accessToken case final current? when current.isNotEmpty) {
      // O push sai antes: depois do encerramento no servidor o token já não vale para isso.
      try {
        await ref.read(pushDeviceRegistryProvider).unregister();
      } catch (_) {}
      // Token novo (o atual pode ter vencido, ou ter sido trocado durante o passo acima): sem isso o pedido
      // voltaria 401 e as sessões continuariam abertas.
      final token = await refreshAccessToken() ?? state.valueOrNull?.accessToken ?? current;
      await ref.read(authRepositoryProvider).logoutAllDevices(token);
    }
    await logout();
  }

  Future<void> logout() async {
    _sessionGeneration++;
    // Antes de limpar a sessão: tira este aparelho do push da conta (a chamada precisa do login).
    try {
      await ref.read(pushDeviceRegistryProvider).unregister();
    } catch (_) {
      // Melhor esforço: sair da conta não pode falhar por causa do push.
    }
    // Só encerra a sessão quando o token saiu do aparelho: se a limpeza falhar, o erro sobe e a tela
    // avisa, em vez de mostrar o login enquanto o próximo acesso ainda restauraria a conta.
    await ref.read(authRepositoryProvider).logout();
    state = const AsyncData(null);
  }

  Future<String?>? _refreshing;

  /// Muda a cada login, cadastro, logout ou troca de sessão: uma renovação que voltar depois disso não
  /// pode reautenticar quem saiu nem misturar contas.
  int _sessionGeneration = 0;

  /// Renova o acesso uma vez só, mesmo com vários pedidos recebendo 401 ao mesmo tempo: o refresh
  /// token é trocado a cada uso, e duas renovações em paralelo invalidariam a sessão.
  Future<String?> refreshAccessToken() => _refreshing ??= _refresh().whenComplete(() => _refreshing = null);

  Future<String?> _refresh() async {
    final generation = _sessionGeneration;
    bool stillCurrent() => generation == _sessionGeneration;
    final repository = ref.read(authRepositoryProvider);
    final session = await repository.refresh(stillCurrent: stillCurrent);
    if (session == null && repository.lastRefreshWasTransient && stillCurrent()) {
      // Falha passageira: devolve o token atual. O pedido é refeito uma vez e, se falhar de novo,
      // mostra o erro sem tirar a pessoa da conta.
      return state.valueOrNull?.accessToken;
    }
    if (session == null || session.accessToken.isEmpty || !stillCurrent()) return null;
    final user = state.valueOrNull?.user ?? session.user;
    state = AsyncData(AuthSession(user: user, accessToken: session.accessToken));
    return session.accessToken;
  }

  void setSession(AuthSession? session) {
    _sessionGeneration++;
    state = AsyncData(session);
  }
}

/// Token atual (para injetar no BffClient). Null se não autenticado.
final accessTokenProvider = Provider<String?>((ref) {
  final auth = ref.watch(authStateProvider);
  return auth.valueOrNull?.accessToken;
});

/// Usuário atual (pode ser null se restaurado só por token).
final currentUserProvider = Provider<AuthUser?>((ref) {
  final auth = ref.watch(authStateProvider);
  return auth.valueOrNull?.user;
});

/// Id do usuário logado: o do login ou, numa sessão restaurada só pelo token,
/// o `sub` do JWT (lido localmente, sem validar assinatura — só identifica).
final currentUserIdProvider = Provider<String?>((ref) {
  final auth = ref.watch(authStateProvider).valueOrNull;
  final id = auth?.user?.id;
  if (id != null && id.isNotEmpty) return id;
  return jwtSubject(auth?.accessToken);
});

/// `sub` do payload de um JWT, ou null se o token não for um JWT legível.
String? jwtSubject(String? token) {
  final parts = token?.split('.');
  if (parts == null || parts.length != 3) return null;
  try {
    final payload = utf8.decode(base64Url.decode(base64Url.normalize(parts[1])));
    final data = jsonDecode(payload);
    final sub = data is Map<String, dynamic> ? data['sub']?.toString() : null;
    return sub == null || sub.isEmpty ? null : sub;
  } catch (_) {
    return null;
  }
}
