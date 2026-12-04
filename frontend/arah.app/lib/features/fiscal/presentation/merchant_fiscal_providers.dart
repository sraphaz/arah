import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../data/merchant_fiscal.dart';

final merchantFiscalRepositoryProvider = Provider<MerchantFiscalRepository>(
  (ref) => MerchantFiscalRepository(client: ref.watch(bffClientProvider)),
);

/// Situação fiscal da loja (só a dona vê).
final merchantFiscalProvider = FutureProvider.autoDispose.family<MerchantFiscalStatus, String>(
  (ref, storeId) => ref.watch(merchantFiscalRepositoryProvider).status(storeId),
);
