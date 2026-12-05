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
      iosBundleId: defaultTargetPlatform == TargetPlatform.iOS ? iosBundleId : null,
    );
  }
}
