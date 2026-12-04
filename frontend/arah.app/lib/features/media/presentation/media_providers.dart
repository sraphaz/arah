import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../data/repositories/media_repository.dart';

/// Upload de mídia e troca das fotos de pedidos, hospedagens e compras coletivas.
final mediaRepositoryProvider = Provider<MediaRepository>((ref) {
  return MediaRepository(client: ref.watch(bffClientProvider));
});
