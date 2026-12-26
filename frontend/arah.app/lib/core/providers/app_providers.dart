import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../config/app_config.dart';
import '../network/bff_client.dart';
import '../geo/geo_location_provider.dart';
import '../../features/auth/data/repositories/auth_repository.dart';
import '../../features/auth/presentation/providers/auth_state_provider.dart';
import 'territory_provider.dart';

final bffClientProvider = Provider<BffClient>((ref) {
  final config = ref.watch(appConfigProvider);
  final token = ref.watch(accessTokenProvider);
  final sessionId = ref.watch(selectedTerritoryIdValueProvider);
  final geo = ref.watch(geoLocationStateProvider);
  // Um pedido que ficou pendente enquanto a pessoa trocava de conta não pode ser refeito com o acesso da outra nem
  // tirá-la da sessão. Sem saber de quem é o acesso, vale o de sempre.
  final owner = ref.read(currentUserIdProvider);
  bool sameAccount() => owner == null || ref.read(currentUserIdProvider) == owner;
  return BffClient(
    config: config,
    accessToken: token,
    sessionId: sessionId,
    latitude: geo?.latitude,
    longitude: geo?.longitude,
    onUnauthorized: () {
      if (sameAccount()) ref.read(authStateProvider.notifier).logout();
    },
    onRefreshToken: () async => sameAccount() ? ref.read(authStateProvider.notifier).refreshAccessToken() : null,
    isRefreshTransient: () => ref.read(authRepositoryProvider).lastRefreshWasTransient,
  );
});
