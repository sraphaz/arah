import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/providers/app_providers.dart';
import '../../data/models/market_fees.dart';
import '../../data/repositories/market_fees_repository.dart';

final marketFeesRepositoryProvider = Provider<MarketFeesRepository>(
  (ref) => MarketFeesRepository(client: ref.watch(bffClientProvider)),
);

final marketFeesProvider = FutureProvider.autoDispose.family<MarketFees, String>(
  (ref, territoryId) => ref.watch(marketFeesRepositoryProvider).fees(territoryId),
);
