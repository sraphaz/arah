import 'dart:io';

import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../providers/app_providers.dart';
import 'push_messaging.dart';

/// O aparelho registrado para push na conta logada (id no servidor e token), para tirar o registro
/// ao sair da conta: depois de sair, os avisos daquela conta não chegam mais neste aparelho.
class PushDeviceRegistry {
  PushDeviceRegistry(this._ref);

  final Ref _ref;
  static const _idKey = 'push_device_id';
  static const _tokenKey = 'push_device_token';

  /// Token registrado nesta sessão do app (evita registrar o mesmo de novo).
  String? registeredToken;

  /// Registra o token na conta logada (POST me/devices) e guarda o id devolvido.
  Future<void> register(String token) async {
    if (registeredToken == token) return;
    final response = await _ref.read(bffClientProvider).post('me', 'devices', body: {
      'deviceToken': token,
      'platform': _platformName(),
      'deviceName': kIsWeb ? 'Web' : Platform.operatingSystem,
    });
    if (response.statusCode < 200 || response.statusCode >= 300) return;
    registeredToken = token;
    final data = response.data;
    final id = data is Map ? data['id']?.toString() : null;
    final prefs = await SharedPreferences.getInstance();
    if (id != null && id.isNotEmpty) await prefs.setString(_idKey, id);
    await prefs.setString(_tokenKey, token);
  }

  /// Tira o aparelho da conta (DELETE me/devices/{id}) e apaga o token no Firebase. Chamar antes de
  /// limpar a sessão (a chamada ainda precisa do login).
  Future<void> unregister() async {
    final prefs = await SharedPreferences.getInstance();
    final id = prefs.getString(_idKey);
    try {
      if (id != null && id.isNotEmpty) {
        await _ref.read(bffClientProvider).delete('me', 'devices/${Uri.encodeComponent(id)}');
      }
    } catch (e) {
      if (kDebugMode) debugPrint('[Push] unregister failed: $e');
    }
    // Mesmo sem rede: um token novo depois do login não fica preso à conta anterior.
    await _ref.read(pushMessagingClientProvider).deleteToken();
    await prefs.remove(_idKey);
    await prefs.remove(_tokenKey);
    registeredToken = null;
  }

  static String _platformName() {
    if (kIsWeb) return 'web';
    if (Platform.isAndroid) return 'android';
    if (Platform.isIOS) return 'ios';
    return Platform.operatingSystem;
  }
}

final pushDeviceRegistryProvider = Provider<PushDeviceRegistry>((ref) => PushDeviceRegistry(ref));
