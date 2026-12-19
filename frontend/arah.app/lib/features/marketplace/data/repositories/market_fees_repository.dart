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
}
