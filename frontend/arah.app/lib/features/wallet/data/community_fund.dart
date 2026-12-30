import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import 'wallet.dart';

/// Caixa comum do território (FASE22): os membros põem parte do saldo e a curadoria usa para apoiar alguém.
class CommunityFund {
  const CommunityFund({this.currencySymbol = 'A̧', this.balance = 0, this.canAllocate = false, this.maxContribution = 0});

  final String currencySymbol;
  final int balance;

  /// A pessoa é da curadoria e pode usar a caixa.
  final bool canAllocate;
  final int maxContribution;

  static CommunityFund? fromJson(Object? json) {
    if (json is! Map) return null;
    final currency = json['currency'];
    return CommunityFund(
      currencySymbol: currency is Map ? currency['symbol']?.toString() ?? 'A̧' : 'A̧',
      balance: walletInt(json['balance']),
      canAllocate: json['canAllocate'] == true,
      maxContribution: walletInt(json['maxContribution']),
    );
  }
}

/// Um movimento da caixa: positivo entrou, negativo saiu. Nas entradas não vem quem contribuiu, só se fui eu.
class FundEntry {
  const FundEntry({
    required this.id,
    required this.amount,
    this.mine = false,
    this.recipientName,
    this.curatorName,
    this.purpose,
    this.createdAt,
  });

  final String id;
  final int amount;
  final bool mine;
  final String? recipientName;
  final String? curatorName;
  final String? purpose;
  final DateTime? createdAt;

  bool get isContribution => amount > 0;

  static FundEntry? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return FundEntry(
      id: id,
      amount: walletInt(json['amount']),
      mine: json['mine'] == true,
      recipientName: json['recipientName']?.toString(),
      curatorName: json['curatorName']?.toString(),
      purpose: json['purpose']?.toString(),
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? ''),
    );
  }
}

/// Jornada `community-wallet/fund` do BFF → api/v1/community-wallet/fund.
class CommunityFundRepository {
  CommunityFundRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'community-wallet';
  static const pageSize = 30;

  Future<CommunityFund> get(String territoryId) async {
    final response = await _client.get(_journey, 'fund', queryParameters: {'territoryId': territoryId});
    _ensure(response.statusCode);
    final fund = CommunityFund.fromJson(response.data);
    if (fund == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return fund;
  }

  Future<WalletPage<FundEntry>> entries(String territoryId, {int page = 1}) async {
    final response = await _client.get(_journey, 'fund/entries', queryParameters: {
      'territoryId': territoryId,
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    final data = response.data;
    final items = data is Map ? data['items'] : null;
    return WalletPage<FundEntry>(
      items: items is List ? items.map(FundEntry.fromJson).whereType<FundEntry>().toList() : const [],
      hasMore: data is Map && data['hasMore'] == true,
    );
  }

  /// [idempotencyKey]: repetir (rede caiu) não põe de novo.
  Future<void> contribute({required String territoryId, required int amount, required String idempotencyKey}) async {
    final response = await _client.post(_journey, 'fund/contributions', body: {
      'territoryId': territoryId,
      'amount': amount,
      'idempotencyKey': idempotencyKey,
    });
    _ensure(response.statusCode);
  }

  /// Só a curadoria (403 para os demais); 409 se a caixa não tem o valor.
  Future<void> allocate({
    required String territoryId,
    required String toUserId,
    required int amount,
    required String purpose,
    required String idempotencyKey,
  }) async {
    final response = await _client.post(_journey, 'fund/allocations', body: {
      'territoryId': territoryId,
      'toUserId': toUserId,
      'amount': amount,
      'purpose': purpose.trim(),
      'idempotencyKey': idempotencyKey,
    });
    _ensure(response.statusCode);
  }

  void _ensure(int statusCode) {
    if (statusCode < 200 || statusCode >= 300) throw ApiException('HTTP $statusCode', statusCode: statusCode);
  }
}
