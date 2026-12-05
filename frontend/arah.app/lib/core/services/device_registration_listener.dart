import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../app_router.dart';
import '../../features/auth/data/repositories/auth_repository.dart';
import '../../features/auth/presentation/providers/auth_state_provider.dart';
import '../../features/notifications/presentation/providers/notifications_provider.dart';
import '../providers/territory_provider.dart';
import '../push/push_device_registry.dart';
import '../push/push_messaging.dart';

/// Push do aparelho: com a pessoa logada, registra no BFF (`me/devices`) o token real do Firebase
/// Cloud Messaging (e o novo, quando o Firebase troca). Tocar num push abre o assunto; push com o app
/// aberto atualiza os avisos. Sem Firebase configurado (ou na web), nada é registrado. Sair da conta
/// tira o aparelho do push dela (`PushDeviceRegistry.unregister`, chamado no logout).
class DeviceRegistrationListener extends ConsumerStatefulWidget {
  const DeviceRegistrationListener({super.key, required this.child});

  final Widget child;

  @override
  ConsumerState<DeviceRegistrationListener> createState() => _DeviceRegistrationListenerState();
}

class _DeviceRegistrationListenerState extends ConsumerState<DeviceRegistrationListener> {
  final _subscriptions = <StreamSubscription<Object?>>[];

  /// Destino de um push que abriu o app enquanto a sessão ainda carregava.
  String? _pendingRoute;

  PushDeviceRegistry get _registry => ref.read(pushDeviceRegistryProvider);

  @override
  void initState() {
    super.initState();
    final push = ref.read(pushMessagingClientProvider);
    _subscriptions
      ..add(push.tokenRefreshes.listen((token) {
        if (_isLoggedIn()) _register(token);
      }))
      ..add(push.openedFromBackground.listen(_open))
      ..add(push.receivedInForeground.listen((_) => _refreshNotifications()));
    // Push que abriu o app do zero: guarda o destino e abre quando a sessão terminar de carregar.
    WidgetsBinding.instance.addPostFrameCallback((_) async {
      final data = await push.initialOpen();
      if (data != null && mounted) _open(data);
    });
    if (_isLoggedIn()) _registerCurrent();
  }

  @override
  void dispose() {
    for (final s in _subscriptions) {
      s.cancel();
    }
    super.dispose();
  }

  bool _isLoggedIn() {
    final session = ref.read(authStateProvider).valueOrNull;
    return session != null && session.accessToken.isNotEmpty;
  }

  /// O roteador muda enquanto login e território carregam; o push só navega depois disso.
  bool _sessionSettled() => !ref.read(authStateProvider).isLoading && !ref.read(selectedTerritoryIdProvider).isLoading;

  void _open(Map<String, dynamic> data) {
    final route = pushRouteFor(data);
    if (route == null) return;
    _refreshNotifications();
    _pendingRoute = route;
    _flushPendingRoute();
  }

  void _flushPendingRoute() {
    final route = _pendingRoute;
    if (route == null || !_sessionSettled()) return;
    _pendingRoute = null;
    // Depois do quadro: o roteador da sessão já foi montado.
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) ref.read(goRouterProvider).push(route);
    });
  }

  /// Recarrega Avisos se a lista estiver aberta (se não estiver, ela carrega ao abrir).
  void _refreshNotifications() => ref.invalidate(notificationsProvider);

  Future<void> _registerCurrent() async {
    final token = await ref.read(pushMessagingClientProvider).token();
    if (token != null) await _register(token);
  }

  Future<void> _register(String token) async {
    try {
      await _registry.register(token);
    } catch (e) {
      if (kDebugMode) debugPrint('[Push] device registration failed: $e');
    }
  }

  @override
  Widget build(BuildContext context) {
    ref.listen<AsyncValue<AuthSession?>>(authStateProvider, (previous, next) {
      final session = next.valueOrNull;
      if (session != null && session.accessToken.isNotEmpty) {
        // Outra conta no mesmo aparelho: registra de novo (o servidor passa o token para ela).
        if (previous?.valueOrNull?.user?.id != session.user?.id) _registry.registeredToken = null;
        _registerCurrent();
      }
      _flushPendingRoute();
    });
    ref.listen<AsyncValue<String?>>(selectedTerritoryIdProvider, (_, __) => _flushPendingRoute());

    return widget.child;
  }
}
