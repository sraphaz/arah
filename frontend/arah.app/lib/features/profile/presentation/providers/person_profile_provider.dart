import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/providers/app_providers.dart';
import '../../../connections/presentation/providers/connection_privacy_provider.dart';
import '../../data/models/person_profile.dart';
import '../../data/repositories/person_profile_repository.dart';

final personProfileRepositoryProvider = Provider<PersonProfileRepository>(
  (ref) => PersonProfileRepository(client: ref.watch(bffClientProvider)),
);

/// Perfil público de outra pessoa.
final personProfileProvider =
    FutureProvider.autoDispose.family<PersonProfile, String>((ref, userId) {
  return ref.watch(personProfileRepositoryProvider).getProfile(userId);
});

/// Números da pessoa. Falhar aqui não derruba a tela: some a linha.
final personStatsProvider =
    FutureProvider.autoDispose.family<PersonStats?, String>((ref, userId) async {
  try {
    return await ref.watch(personProfileRepositoryProvider).getStats(userId);
  } catch (_) {
    return null;
  }
});

/// Como estou ligado a essa pessoa nas conexões.
enum PersonConnection { none, requestSent, requestReceived, connected }

final personConnectionProvider =
    FutureProvider.autoDispose.family<PersonConnection, String>((ref, userId) async {
  final items = await ref.watch(connectionsRepositoryProvider).listConnections();
  for (final c in items) {
    final withPerson = c.requesterUserId == userId || c.targetUserId == userId;
    if (!withPerson) continue;
    switch (c.status.toLowerCase()) {
      case 'accepted':
        return PersonConnection.connected;
      case 'pending':
        return c.requesterUserId == userId
            ? PersonConnection.requestReceived
            : PersonConnection.requestSent;
    }
  }
  return PersonConnection.none;
});
