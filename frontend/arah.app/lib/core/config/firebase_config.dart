import 'package:dio/dio.dart';
import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/foundation.dart';

/// Configuração do Firebase do app, vinda do build (`--dart-define`), sem arquivos de plataforma:
/// FIREBASE_API_KEY, FIREBASE_PROJECT_ID, FIREBASE_MESSAGING_SENDER_ID e o app id de cada
/// plataforma (FIREBASE_ANDROID_APP_ID, FIREBASE_IOS_APP_ID, FIREBASE_WEB_APP_ID). São dados públicos
/// do app (não são segredos); ficam nas variáveis do repositório.
class FirebaseConfig {
  static const apiKey = String.fromEnvironment('FIREBASE_API_KEY');
  static const projectId = String.fromEnvironment('FIREBASE_PROJECT_ID');
  static const messagingSenderId = String.fromEnvironment('FIREBASE_MESSAGING_SENDER_ID');
  static const androidAppId = String.fromEnvironment('FIREBASE_ANDROID_APP_ID');
  static const iosAppId = String.fromEnvironment('FIREBASE_IOS_APP_ID');
  static const webAppId = String.fromEnvironment('FIREBASE_WEB_APP_ID');
  static const iosBundleId = String.fromEnvironment('FIREBASE_IOS_BUNDLE_ID', defaultValue: 'com.arah.arahApp');
  static const authDomain = String.fromEnvironment('FIREBASE_AUTH_DOMAIN');

  /// No navegador, espera o Firebase iniciar só até [limit]: com os scripts bloqueados, `initializeApp` nunca
  /// responde, e esperar deixava a tela em branco. Lá ele só serve ao login com Google e, se terminar depois, passa a
  /// valer dali em diante. No celular não há limite: o push se liga uma vez, na abertura, e precisa dele pronto.
  static Future<void> start(
    Future<void> Function() initialize, {
    Duration? limit = kIsWeb ? const Duration(seconds: 5) : null,
  }) async {
    try {
      final started = initialize();
      await (limit == null ? started : started.timeout(limit));
    } catch (_) {
      // Não configurado (ex.: web sem options, google-services.json ausente) ou sem resposta a tempo.
    }
  }

  /// Opções para a plataforma atual, ou null quando o build não trouxe a configuração (o app tenta
  /// os arquivos padrão da plataforma, se existirem).
  static FirebaseOptions? currentPlatform() {
    if (apiKey.isEmpty || projectId.isEmpty || messagingSenderId.isEmpty) return null;
    final appId = kIsWeb
        ? webAppId
        : switch (defaultTargetPlatform) {
            TargetPlatform.android => androidAppId,
            TargetPlatform.iOS => iosAppId,
            _ => '',
          };
    if (appId.isEmpty) return null;
    return FirebaseOptions(
      apiKey: apiKey,
      appId: appId,
      messagingSenderId: messagingSenderId,
      projectId: projectId,
      // O login com Google no navegador (popup) precisa do domínio de autenticação.
      authDomain: kIsWeb ? (authDomain.isEmpty ? '$projectId.firebaseapp.com' : authDomain) : null,
      iosBundleId: defaultTargetPlatform == TargetPlatform.iOS ? iosBundleId : null,
    );
  }

  /// Web sem a configuração no build: lê a do próprio Firebase Hosting (`/__/firebase/init.json`,
  /// servido pelo Hosting quando o projeto tem um app web registrado). Null se não houver.
  static Future<FirebaseOptions?> webFromHosting() async {
    if (!kIsWeb) return null;
    try {
      final dio = Dio(BaseOptions(connectTimeout: const Duration(seconds: 5), receiveTimeout: const Duration(seconds: 5)));
      final response = await dio.getUri<Object?>(Uri.base.resolve('/__/firebase/init.json'));
      return fromInitJson(response.data);
    } catch (_) {
      return null;
    }
  }

  /// Opções a partir do `init.json` do Hosting (ou null se faltar algum campo obrigatório).
  static FirebaseOptions? fromInitJson(Object? data) {
    if (data is! Map) return null;
    String v(String key) => data[key]?.toString() ?? '';
    if (v('apiKey').isEmpty || v('appId').isEmpty || v('projectId').isEmpty || v('messagingSenderId').isEmpty) return null;
    return FirebaseOptions(
      apiKey: v('apiKey'),
      appId: v('appId'),
      messagingSenderId: v('messagingSenderId'),
      projectId: v('projectId'),
      authDomain: v('authDomain').isEmpty ? '${v('projectId')}.firebaseapp.com' : v('authDomain'),
      storageBucket: v('storageBucket').isEmpty ? null : v('storageBucket'),
    );
  }
}
