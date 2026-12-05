import 'dart:convert';

import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../features/notifications/data/models/notification_item.dart';

/// Rota do app para os dados de um push (os mesmos do aviso: `kind` e os dados do assunto).
String? pushRouteFor(Map<String, dynamic> data) {
  final kind = data['kind']?.toString() ?? '';
  if (kind.isEmpty) return '/notifications';
  final item = NotificationItem(
    id: data['notificationId']?.toString() ?? '',
    title: '',
    kind: kind,
    dataJson: jsonEncode(data.map((k, v) => MapEntry(k, v?.toString()))),
    createdAtUtc: DateTime.now().toUtc(),
  );
  return item.route ?? '/notifications';
}

/// O que o app usa do serviço de push (separado para testes).
abstract class PushMessagingClient {
  /// Token deste aparelho, ou null quando o push não está disponível (sem Firebase, sem permissão, web).
  Future<String?> token();

  Stream<String> get tokenRefreshes;

  /// Dados de um push tocado com o app aberto ou em segundo plano.
  Stream<Map<String, dynamic>> get openedFromBackground;

  /// Dados do push que abriu o app do zero (se foi isso).
  Future<Map<String, dynamic>?> initialOpen();

  /// Push que chegou com o app na frente (o sistema não mostra; o app atualiza os avisos).
  Stream<Map<String, dynamic>> get receivedInForeground;

  /// Apaga o token deste aparelho no Firebase (ao sair da conta).
  Future<void> deleteToken();
}

/// Push pelo Firebase Cloud Messaging (Android e iOS). Na web e sem Firebase configurado, fica desligado.
class FirebasePushMessagingClient implements PushMessagingClient {
  bool get _available {
    if (kIsWeb) return false;
    try {
      return Firebase.apps.isNotEmpty;
    } catch (_) {
      // Sem o plugin (testes) ou Firebase não iniciado.
      return false;
    }
  }

  @override
  Future<String?> token() async {
    if (!_available) return null;
    try {
      final settings = await FirebaseMessaging.instance.requestPermission();
      if (settings.authorizationStatus == AuthorizationStatus.denied) return null;
      return await FirebaseMessaging.instance.getToken();
    } catch (e) {
      if (kDebugMode) debugPrint('[Push] token unavailable: $e');
      return null;
    }
  }

  @override
  Stream<String> get tokenRefreshes => _available ? FirebaseMessaging.instance.onTokenRefresh : const Stream.empty();

  @override
  Stream<Map<String, dynamic>> get openedFromBackground =>
      _available ? FirebaseMessaging.onMessageOpenedApp.map((m) => m.data) : const Stream.empty();

  @override
  Future<Map<String, dynamic>?> initialOpen() async {
    if (!_available) return null;
    try {
      return (await FirebaseMessaging.instance.getInitialMessage())?.data;
    } catch (_) {
      return null;
    }
  }

  @override
  Stream<Map<String, dynamic>> get receivedInForeground =>
      _available ? FirebaseMessaging.onMessage.map((m) => m.data) : const Stream.empty();

  @override
  Future<void> deleteToken() async {
    if (!_available) return;
    try {
      await FirebaseMessaging.instance.deleteToken();
    } catch (_) {
      // Sem rede: o servidor já tirou o aparelho da conta.
    }
  }
}

final pushMessagingClientProvider = Provider<PushMessagingClient>((ref) => FirebasePushMessagingClient());
