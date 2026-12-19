import '../../../../core/network/bff_client.dart';
import '../models/market_fees.dart';

/// Taxas públicas do Mercado no território.
class MarketFeesRepository {
  MarketFeesRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// GET territories/{id}/market-fees — sem login.
  Future<MarketFees> fees(String territoryId) async {
    final response = await _client.get('territories', '${Uri.encodeComponent(territoryId)}/market-fees');
    return MarketFees.fromJson(response.data);
  }

  /// PUT territories/{id}/market-fees/split — nova divisão (soma 100). Devolve as taxas atualizadas.
  Future<MarketFees> updateSplit(String territoryId,
      {required double implementer, required double territoryFund, required double platform}) async {
    final response = await _client.put('territories', '${Uri.encodeComponent(territoryId)}/market-fees/split', body: {
      'implementerPercent': implementer,
      'territoryFundPercent': territoryFund,
      'platformPercent': platform,
    });
    return MarketFees.fromJson(response.data);
  }

  /// PUT territories/{id}/market-fees/rates — taxa percentual de produtos e serviços (0 a 50).
  Future<MarketFees> updateRates(String territoryId, {double? productPercent, double? servicePercent}) async {
    final response = await _client.put('territories', '${Uri.encodeComponent(territoryId)}/market-fees/rates', body: {
      'productPercent': productPercent,
      'servicePercent': servicePercent,
    });
    return MarketFees.fromJson(response.data);
  }
}
