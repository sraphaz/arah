import 'package:firebase_auth/firebase_auth.dart';
import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/foundation.dart' show kIsWeb, visibleForTesting;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:google_sign_in/google_sign_in.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/network/bff_client.dart';
import '../../../../core/storage/secure_storage_service.dart';
import '../../presentation/providers/auth_state_provider.dart' show jwtSubject;
import '../models/auth_models.dart';

/// Repositório de autenticação: login (social/dev), refresh, logout.
/// API usa auth/social; lookup por (authProvider, externalId). externalId = Firebase UID
/// preserva contas existentes (evita duplicar ao trocar para Google account.id).
class AuthRepository {
  AuthRepository({
    required this.config,
    required this.secureStorage,
  });

  final AppConfig config;
  final SecureStorageService secureStorage;

  BffClient _client() => BffClient(config: config);

  /// Verifica se o e-mail já está cadastrado (fluxo login vs criar conta).
  Future<bool> checkEmailExists(String email) async {
    final client = _client();
    final response = await client.post('auth', 'check-email', body: {'email': email.trim()});
    final data = response.data;
    if (data is! Map<String, dynamic>) return false;
    return data['exists'] == true;
  }

  /// Pede o link de nova senha (a resposta é a mesma exista ou não a conta).
  Future<void> forgotPassword(String email) async {
    await _client().post('auth', 'forgot-password', body: {'email': email.trim()});
  }

  /// Troca a senha com o código do link (uso único). Código inválido ou vencido: ApiException 400.
  Future<void> resetPassword({
    required String email,
    required String token,
    required String newPassword,
  }) async {
    await _client().post('auth', 'reset-password', body: {
      'email': email.trim(),
      'token': token.trim(),
      'newPassword': newPassword,
    });
  }

  /// Login com Google: Google Sign-In → Firebase Auth → BFF auth/social (externalId = Firebase UID).
  Future<AuthSession?> loginWithGoogle() async {
    // Sem Firebase configurado (build sem as variáveis), diz isso em vez de quebrar.
    if (Firebase.apps.isEmpty) {
      throw ApiException('Login com Google indisponível nesta versão. Entre com e-mail.');
    }

    final UserCredential userCredential;
    if (kIsWeb) {
      // Navegador: popup do próprio Firebase (não precisa de client ID no build).
      final provider = GoogleAuthProvider()
        ..addScope('email')
        ..addScope('profile')
        ..setCustomParameters({'prompt': 'select_account'});
      try {
        userCredential = await FirebaseAuth.instance.signInWithPopup(provider);
      } on FirebaseAuthException catch (e) {
        // Fechou o popup ou abriu outro: não é erro.
        if (e.code == 'popup-closed-by-user' || e.code == 'cancelled-popup-request') return null;
        // Navegador bloqueou a janela: antes nada aparecia (ou aparecia o código do Firebase).
        if (e.code == 'popup-blocked') {
          throw ApiException('O navegador bloqueou a janela do Google. Permita pop-ups para este site e toque de novo em Entrar com Google.');
        }
        if (e.code == 'network-request-failed') throw ApiException('Erro de rede ao falar com o Google');
        throw ApiException('Não foi possível entrar com o Google agora. Tente de novo ou entre com e-mail.');
      }
    } else {
      final googleSignIn = GoogleSignIn(
        scopes: ['email', 'profile'],
        clientId: config.googleSignInClientId,
      );
      final account = await googleSignIn.signIn();
      if (account == null) return null;

      final auth = await account.authentication;
      final credential = GoogleAuthProvider.credential(
        accessToken: auth.accessToken,
        idToken: auth.idToken,
      );
      userCredential = await FirebaseAuth.instance.signInWithCredential(credential);
    }
    final firebaseUser = userCredential.user;
    if (firebaseUser == null) throw ApiException('Firebase não retornou usuário');

    final displayName = firebaseUser.displayName ?? firebaseUser.email ?? 'User';
    // O backend confere este token no Firebase; sem ele o login social é recusado.
    final idToken = await firebaseUser.getIdToken();
    final body = <String, dynamic>{
      'idToken': idToken,
      'authProvider': 'google',
      'externalId': firebaseUser.uid,
      'displayName': displayName,
      'email': firebaseUser.email,
      'foreignDocument': 'google',
    };
    final client = _client();
    final response = await client.post('auth', 'social', body: body);
    final data = response.data as Map<String, dynamic>?;
    if (data == null) throw ApiException('Resposta inválida');
    final user = AuthUser.fromJson(data);
    final token = data['token'] as String? ?? '';
    final refreshToken = data['refreshToken'] as String? ?? '';
    final expiresIn = data['expiresInSeconds'] as int? ?? 900;
    if (token.isEmpty) throw ApiException('Token não retornado');
    await secureStorage.writeAccessToken(token);
    await secureStorage.writeRefreshToken(refreshToken);
    await secureStorage.writeTokenExpiry(
      DateTime.now().add(Duration(seconds: expiresIn)).toIso8601String(),
    );
    return AuthSession(user: user, accessToken: token);
  }

  /// Login com e-mail e senha: BFF auth/login. A senha é validada no backend (BCrypt).
  Future<AuthSession> login({required String email, required String password}) async {
    final body = <String, dynamic>{
      'email': email.trim(),
      'password': password,
    };
    final client = _client();
    final response = await client.post('auth', 'login', body: body);
    return _parseAuthResponse(response);
  }

  /// Criar conta (signup): BFF auth/signup. Senha armazenada em hash no backend.
  Future<AuthSession> signUp({
    required String email,
    required String displayName,
    required String password,
  }) async {
    final body = <String, dynamic>{
      'email': email.trim(),
      'displayName': displayName.trim(),
      'password': password,
    };
    final client = _client();
    final response = await client.post('auth', 'signup', body: body);
    return _parseAuthResponse(response);
  }

  Future<AuthSession> _parseAuthResponse(dynamic response) async {
    final data = response.data as Map<String, dynamic>?;
    if (data == null) throw ApiException('Resposta inválida');
    final user = AuthUser.fromJson(data);
    final token = data['token'] as String? ?? '';
    final refreshToken = data['refreshToken'] as String? ?? '';
    final expiresIn = data['expiresInSeconds'] as int? ?? 900;
    if (token.isEmpty) throw ApiException('Token não retornado');
    await secureStorage.writeAccessToken(token);
    await secureStorage.writeRefreshToken(refreshToken);
    await secureStorage.writeTokenExpiry(
      DateTime.now().add(Duration(seconds: expiresIn)).toIso8601String(),
    );
    return AuthSession(user: user, accessToken: token);
  }

  /// Refresh: BFF auth/refresh.
  /// [stillCurrent]: chamado antes de gravar; se a sessão mudou nesse meio-tempo (logout, outra
  /// conta), nada é gravado e devolve null.
  Future<AuthSession?> refresh({bool Function()? stillCurrent}) async {
    // Dono da sessão antes de renovar (lido antes do refresh token): só adotamos tokens de outra aba
    // se forem da mesma conta.
    // Cada tentativa começa sem marca de "passageira" (sem credenciais não é falha passageira).
    lastRefreshWasTransient = false;
    final owner = jwtSubject(await secureStorage.readAccessToken());
    final refreshToken = await secureStorage.readRefreshToken();
    if (refreshToken == null || refreshToken.isEmpty) return null;
    try {
      final client = _client();
      final response = await client.post('auth', 'refresh', body: {'refreshToken': refreshToken});
      final data = response.data as Map<String, dynamic>?;
      if (data == null) return null;
      if (stillCurrent != null && !stillCurrent()) return null;
      final user = AuthUser.fromJson(data);
      final token = data['token'] as String? ?? '';
      final newRefresh = data['refreshToken'] as String? ?? '';
      final expiresIn = data['expiresInSeconds'] as int? ?? 900;
      await secureStorage.writeAccessToken(token);
      await secureStorage.writeRefreshToken(newRefresh);
      await secureStorage.writeTokenExpiry(
        DateTime.now().add(Duration(seconds: expiresIn)).toIso8601String(),
      );
      lastRefreshWasTransient = false;
      return AuthSession(user: user, accessToken: token);
    } catch (e) {
      // Outra aba (ou janela) do mesmo navegador pode ter renovado primeiro: o refresh token é de uso
      // único e fica no mesmo armazenamento. Nesse caso a sessão continua, com os tokens que ela gravou.
      final adopted = await _adoptRotatedSession(refreshToken, owner);
      if (adopted != null) {
        lastRefreshWasTransient = false;
        return adopted;
      }
      // Sem rede, servidor acordando ou instável: não é fim de sessão.
      final status = e is ApiException ? e.statusCode : null;
      lastRefreshWasTransient = status == null || status >= 500 || status == 429 || status == 408;
      return null;
    }
  }

  /// Se a última renovação falhou por motivo passageiro (rede, 5xx), e não porque a sessão acabou.
  bool lastRefreshWasTransient = false;

  /// Quantas vezes conferir se outra aba gravou a sessão nova, e de quanto em quanto tempo.
  @visibleForTesting
  int adoptAttempts = 10;
  @visibleForTesting
  Duration adoptPollInterval = const Duration(milliseconds: 500);

  /// Tokens gravados por outra aba depois que esta leu o refresh token [used].
  Future<AuthSession?> _adoptRotatedSession(String used, String? owner) async {
    // A resposta da outra aba pode demorar: espera ela gravar (até ~5 s) antes de desistir.
    String? current;
    for (var attempt = 0; attempt < adoptAttempts; attempt++) {
      await Future<void>.delayed(adoptPollInterval);
      current = await secureStorage.readRefreshToken();
      if (current == null || current.isEmpty) return null;
      if (current != used) break;
    }
    if (current == null || current == used) return null;
    final token = await secureStorage.readAccessToken();
    final expiry = DateTime.tryParse(await secureStorage.readTokenExpiry() ?? '');
    if (token == null || token.isEmpty || expiry == null || !DateTime.now().isBefore(expiry)) return null;
    // Outra aba entrou com outra conta: não é renovação desta sessão.
    if (owner == null || jwtSubject(token) != owner) return null;
    return AuthSession(accessToken: token, user: null);
  }

  /// Restaura sessão a partir do storage (token ainda válido ou refresh).
  Future<AuthSession?> restoreSession() async {
    final token = await secureStorage.readAccessToken();
    if (token != null && token.isNotEmpty) {
      final expiry = await secureStorage.readTokenExpiry();
      final expiryDate = expiry != null ? DateTime.tryParse(expiry) : null;
      if (expiryDate != null && DateTime.now().isBefore(expiryDate.add(const Duration(minutes: 2)))) {
        return AuthSession(accessToken: token, user: null);
      }
      final refreshed = await refresh();
      if (refreshed != null) return refreshed;
      // Servidor fora ou sem rede ao abrir o app: mantém a sessão; a próxima chamada tenta renovar de novo.
      // (Antes saía da conta só porque a API demorou a acordar.)
      if (lastRefreshWasTransient) return AuthSession(accessToken: token, user: null);
    }
    await logout();
    return null;
  }

  /// Confirma o e-mail com o código do link (uso público: abre com ou sem sessão). Link inválido: ApiException 400.
  Future<void> confirmEmail(String token) async {
    await _client().post('auth', 'confirm-email', body: {'token': token.trim()});
  }

  /// Reenvia o link de confirmação para o e-mail da conta logada.
  Future<void> resendEmailConfirmation(String accessToken) async {
    await BffClient(config: config, accessToken: accessToken).post('auth', 'confirm-email/resend');
  }

  /// Se a conta logada ainda precisa confirmar o e-mail para publicar, vender e pedir residência.
  Future<bool> mustConfirmEmail(String accessToken) async {
    final response = await BffClient(config: config, accessToken: accessToken).get('auth', 'email-status');
    final data = response.data;
    return data is Map<String, dynamic> && data['mustConfirm'] == true;
  }

  /// Encerra todas as sessões da conta no servidor (tokens de acesso e renovações já emitidos).
  Future<void> logoutAllDevices(String accessToken) async {
    await BffClient(config: config, accessToken: accessToken).post('auth', 'logout-all');
  }

  Future<void> logout() async {
    // Encerra a sessão também no servidor: o refresh token deste aparelho deixa de valer
    // (quem copiou o armazenamento não renova mais). Melhor esforço: sem rede, sai do mesmo jeito.
    try {
      final refreshToken = await secureStorage.readRefreshToken();
      if (refreshToken != null && refreshToken.isNotEmpty) {
        await _client().post('auth', 'logout', body: {'refreshToken': refreshToken}).timeout(const Duration(seconds: 5));
      }
    } catch (_) {}
    // Sem Firebase configurado (ex.: piloto só com e-mail e senha), FirebaseAuth.instance
    // lança "no-app": sair da conta não pode depender disso.
    if (Firebase.apps.isNotEmpty) {
      try {
        await FirebaseAuth.instance.signOut();
        await GoogleSignIn().signOut();
      } catch (_) {
        // Melhor esforço: a sessão do Arah é limpa logo abaixo.
      }
    }
    await secureStorage.clearAuth();
  }
}

class AuthSession {
  const AuthSession({required this.accessToken, this.user});
  final String accessToken;
  final AuthUser? user;
}

final secureStorageProvider = Provider<SecureStorageService>((ref) => SecureStorageService());

final authRepositoryProvider = Provider<AuthRepository>((ref) {
  final config = ref.watch(appConfigProvider);
  final storage = ref.watch(secureStorageProvider);
  return AuthRepository(config: config, secureStorage: storage);
});
