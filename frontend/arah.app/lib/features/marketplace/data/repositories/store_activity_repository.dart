import '../../../../core/network/bff_client.dart';
import '../models/store_activity.dart';

/// Vendas e perguntas recebidas pela minha loja.
class StoreActivityRepository {
  StoreActivityRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// GET territories/{id}/seller-balance/me/transactions — mais recentes primeiro.
  Future<List<SellerSale>> sales(String territoryId) async {
    final response = await _client.get(
        'territories', '${Uri.encodeComponent(territoryId)}/seller-balance/me/transactions');
    final data = response.data;
    if (data is! List) return const [];
    return data.map(SellerSale.fromJson).whereType<SellerSale>().toList()
      ..sort((a, b) => b.createdAt.compareTo(a.createdAt));
  }

  /// GET marketplace-v1/inquiries/received — só as da loja deste território,
  /// mais recentes primeiro (a API devolve as de todas as lojas do dono).
  Future<List<ReceivedInquiry>> receivedInquiries(String territoryId) async {
    final response = await _client.get('marketplace-v1', 'inquiries/received');
    final data = response.data;
    if (data is! List) return const [];
    return data
        .map(ReceivedInquiry.fromJson)
        .whereType<ReceivedInquiry>()
        .where((q) => q.territoryId.isEmpty || q.territoryId == territoryId)
        .toList()
      ..sort((a, b) => b.createdAt.compareTo(a.createdAt));
  }

  /// POST marketplace-v1/inquiries/{id}/reply — responde (ou corrige a resposta).
  Future<void> reply(String inquiryId, String message) async {
    await _client.post(
      'marketplace-v1',
      'inquiries/${Uri.encodeComponent(inquiryId)}/reply',
      body: {'message': message.trim()},
    );
  }
}
