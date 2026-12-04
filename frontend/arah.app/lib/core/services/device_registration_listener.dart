import 'dart:async';
import 'dart:io';

import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../app_router.dart';
import '../../features/auth/data/repositories/auth_repository.dart';
import '../../features/auth/presentation/providers/auth_state_provider.dart';
import '../../features/notifications/presentation/providers/notifications_provider.dart';
import '../providers/app_providers.dart';
import '../push/push_messaging.dart';

/// Push do aparelho: com a pessoa logada, registra no BFF (`me/devices`) o token real do Firebase
/// Cloud Messaging (e o novo, quando o Firebase troca). Tocar num push abre o assunto; push com o app
/// aberto atualiza os avisos. Sem Firebase configurado (ou na web), nada é registrado.
class DeviceRegistrationListener extends ConsumerStatefulWidget {
  const DeviceRegistrationListener({super.key, required this.child});

  final Widget child;

  @override
  ConsumerState<DeviceRegistrationListener> createState() => _DeviceRegistrationListenerState();
}

class _DeviceRegistrationListenerState extends ConsumerState<DeviceRegistrationListener> {
  String? _registeredToken;
  final _subscriptions = <StreamSubscription<Object?>>[];

  @override
  void initState() {
    super.initState();
    final push = ref.read(pushMessagingClientProvider);
    _subscriptions
      ..add(push.tokenRefreshes.listen((token) {
        final session = ref.read(authStateProvider).valueOrNull;
        if (session != null && session.accessToken.isNotEmpty) _register(token);
      }))
      ..add(push.openedFromBackground.listen(_open))
      ..add(push.receivedInForeground.listen((_) => _refreshNotifications()));
    // Push que abriu o app do zero: abre o assunto depois do primeiro quadro (o roteador já existe).
    WidgetsBinding.instance.addPostFrameCallback((_) async {
      final data = await push.initialOpen();
      if (data != null && mounted) _open(data);
    });
    final session = ref.read(authStateProvider).valueOrNull;
    if (session != null && session.accessToken.isNotEmpty) _registerCurrent();
  }

  @override
  void dispose() {
    for (final s in _subscriptions) {
      s.cancel();
    }
    super.dispose();
  }

  void _open(Map<String, dynamic> data) {
    final route = pushRouteFor(data);
    if (route == null) return;
    _refreshNotifications();
    ref.read(goRouterProvider).push(route);
  }

  /// Recarrega Avisos se a lista estiver aberta (se não estiver, ela carrega ao abrir).
  void _refreshNotifications() => ref.invalidate(notificationsProvider);

  Future<void> _registerCurrent() async {
    final token = await ref.read(pushMessagingClientProvider).token();
    if (token != null) await _register(token);
  }

  Future<void> _register(String token) async {
    if (_registeredToken == token) return;
    try {
      await ref.read(bffClientProvider).post('me', 'devices', body: {
        'deviceToken': token,
        'platform': _platformName(),
        'deviceName': kIsWeb ? 'Web' : Platform.operatingSystem,
      });
      _registeredToken = token;
    } catch (e) {
      if (kDebugMode) debugPrint('[Push] device registration failed: $e');
    }
  }

  String _platformName() {
    if (kIsWeb) return 'web';
    if (Platform.isAndroid) return 'android';
    if (Platform.isIOS) return 'ios';
    return Platform.operatingSystem;
  }

  @override
  Widget build(BuildContext context) {
    ref.listen<AsyncValue<AuthSession?>>(authStateProvider, (previous, next) {
      final session = next.valueOrNull;
      if (session != null && session.accessToken.isNotEmpty) {
        // Outra conta no mesmo aparelho: registra de novo (o servidor passa o token para ela).
        if (previous?.valueOrNull?.user?.id != session.user?.id) _registeredToken = null;
        _registerCurrent();
      } else {
        _registeredToken = null;
      }
    });

    return widget.child;
  }
}
