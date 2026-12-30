import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';

/// Inteiro vindo do JSON, número ou texto; 0 se não der para ler.
int walletInt(Object? v) => v is num ? v.toInt() : int.tryParse(v?.toString() ?? '') ?? 0;

/// Limites e atalhos de valor do território (a curadoria ajusta; sem ajuste, padrões do deploy).
class WalletLimits {
  const WalletLimits({
    this.maxTransfer = 10000,
    this.maxCredit = 500,
    this.transferPresets = const [20, 50, 80, 120],
    this.creditPresets = const [10, 30, 50, 100],
  });

  final int maxTransfer;
  final int maxCredit;
  final List<int> transferPresets;
  final List<int> creditPresets;

  static List<int> _ints(Object? v) =>
      v is List ? v.map(walletInt).where((n) => n > 0).toList() : const [];

  static WalletLimits fromJson(Object? json) {
    if (json is! Map) return const WalletLimits();
    final maxTransfer = walletInt(json['maxTransfer']);
    final maxCredit = walletInt(json['maxCredit']);
    return WalletLimits(
      maxTransfer: maxTransfer > 0 ? maxTransfer : 10000,
      maxCredit: maxCredit > 0 ? maxCredit : 500,
      transferPresets: _ints(json['transferPresets']),
      creditPresets: _ints(json['creditPresets']),
    );
  }
}

/// Os ajustes da moeda do território.
class WalletSettings {
  const WalletSettings({
    required this.territoryId,
    required this.currencyName,
    required this.currencySymbol,
    required this.monthlyCreditCap,
    required this.limits,
    this.customized = false,
    this.updatedAt,
  });

  final String territoryId;
  final String currencyName;
  final String currencySymbol;
  final int monthlyCreditCap;
  final WalletLimits limits;

  /// Falso: valem os padrões do deploy.
  final bool customized;
  final DateTime? updatedAt;

  static WalletSettings? fromJson(Object? json) {
    if (json is! Map) return null;
    final currency = json['currency'];
    return WalletSettings(
      territoryId: json['territoryId']?.toString() ?? '',
      currencyName: currency is Map ? currency['name']?.toString() ?? '' : '',
      currencySymbol: currency is Map ? currency['symbol']?.toString() ?? '' : '',
      monthlyCreditCap: walletInt(json['monthlyCreditCap']),
      limits: WalletLimits.fromJson(json['limits']),
      customized: json['customized'] == true,
      updatedAt: DateTime.tryParse(json['updatedAtUtc']?.toString() ?? ''),
    );
  }
}

/// A carteira da pessoa no território (FASE22).
class WalletSummary {
  const WalletSummary({
    required this.territoryId,
    this.currencyName = 'Aratá',
    this.currencySymbol = 'A̧',
    this.balance = 0,
    this.inCirculation = 0,
    this.creditedThisMonth = 0,
    this.monthlyCreditCap = 0,
    this.canCredit = false,
    this.topUpAvailable = false,
    this.limits = const WalletLimits(),
  });

  final String territoryId;
  final String currencyName;
  final String currencySymbol;
  final int balance;
  final int inCirculation;
  final int creditedThisMonth;
  final int monthlyCreditCap;
  final bool canCredit;
  final bool topUpAvailable;
  final WalletLimits limits;

  int get creditLeftThisMonth => (monthlyCreditCap - creditedThisMonth).clamp(0, monthlyCreditCap);

  static WalletSummary? fromJson(Object? json) {
    if (json is! Map) return null;
    final currency = json['currency'];
    return WalletSummary(
      territoryId: json['territoryId']?.toString() ?? '',
      currencyName: currency is Map ? currency['name']?.toString() ?? 'Aratá' : 'Aratá',
      currencySymbol: currency is Map ? currency['symbol']?.toString() ?? 'A̧' : 'A̧',
      balance: walletInt(json['balance']),
      inCirculation: walletInt(json['inCirculation']),
      creditedThisMonth: walletInt(json['creditedThisMonth']),
      monthlyCreditCap: walletInt(json['monthlyCreditCap']),
      canCredit: json['canCredit'] == true,
      topUpAvailable: json['topUpAvailable'] == true,
      limits: WalletLimits.fromJson(json['limits']),
    );
  }
}

/// Uma movimentação: positivo entrou, negativo saiu.
class WalletEntry {
  const WalletEntry({
    required this.id,
    required this.kind,
    required this.amount,
    this.counterpartyId,
    this.counterpartyName,
    this.note,
    this.createdAt,
  });

  final String id;

  /// `Transfer`, `Credit`, `Reversal`, `FundContribution` ou `FundAllocation`.
  final String kind;
  final int amount;
  final String? counterpartyId;
  final String? counterpartyName;
  final String? note;
  final DateTime? createdAt;

  bool get isIncoming => amount > 0;
  bool get isCredit => kind == 'Credit';

  static WalletEntry? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return WalletEntry(
      id: id,
      kind: json['kind']?.toString() ?? 'Transfer',
      amount: walletInt(json['amount']),
      counterpartyId: json['counterpartyUserId']?.toString(),
      counterpartyName: json['counterpartyName']?.toString(),
      note: json['note']?.toString(),
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? ''),
    );
  }
}

/// Crédito comunitário na lista pública.
class WalletCredit {
  const WalletCredit({
    required this.id,
    required this.amount,
    required this.recipientName,
    required this.curatorName,
    required this.reason,
    this.createdAt,
  });

  final String id;
  final int amount;
  final String recipientName;
  final String curatorName;
  final String reason;
  final DateTime? createdAt;

  static WalletCredit? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return WalletCredit(
      id: id,
      amount: walletInt(json['amount']),
      recipientName: json['recipientName']?.toString() ?? '',
      curatorName: json['curatorName']?.toString() ?? '',
      reason: json['reason']?.toString() ?? '',
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? ''),
    );
  }
}

/// Alguém do território para quem dá para enviar.
class WalletRecipient {
  const WalletRecipient({required this.userId, required this.displayName, this.isResident = false});

  final String userId;
  final String displayName;
  final bool isResident;

  static WalletRecipient? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['userId']?.toString() ?? '';
    if (id.isEmpty) return null;
    return WalletRecipient(
      userId: id,
      displayName: json['displayName']?.toString() ?? '',
      isResident: json['isResident'] == true,
    );
  }
}

/// Uma regra da moeda que mudou. Os atalhos vêm separados por vírgula.
class CurrencyRuleChange {
  const CurrencyRuleChange({required this.rule, required this.from, required this.to});

  /// `CurrencyName`, `CurrencySymbol`, `MonthlyCreditCap`, `MaxTransfer`, `MaxCredit`, `TransferPresets` ou `CreditPresets`.
  final String rule;
  final String from;
  final String to;

  static CurrencyRuleChange? fromJson(Object? json) => json is! Map
      ? null
      : CurrencyRuleChange(
          rule: json['rule']?.toString() ?? '',
          from: json['from']?.toString() ?? '',
          to: json['to']?.toString() ?? '',
        );
}

/// Um ajuste da curadoria nas regras da moeda: o que mudou, quem mudou e quando.
class CurrencyRulesRevision {
  const CurrencyRulesRevision({required this.id, required this.changes, this.curatorName, this.changedAt});

  final String id;
  final List<CurrencyRuleChange> changes;
  final String? curatorName;
  final DateTime? changedAt;

  static CurrencyRulesRevision? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    final changes = json['changes'];
    return CurrencyRulesRevision(
      id: id,
      changes: changes is List ? changes.map(CurrencyRuleChange.fromJson).whereType<CurrencyRuleChange>().toList() : const [],
      curatorName: json['curatorName']?.toString(),
      changedAt: DateTime.tryParse(json['changedAtUtc']?.toString() ?? ''),
    );
  }
}

class WalletPage<T> {
  const WalletPage({this.items = const [], this.hasMore = false});

  final List<T> items;
  final bool hasMore;
}

/// Jornada `community-wallet` do BFF → api/v1/community-wallet.
class WalletRepository {
  WalletRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'community-wallet';
  static const pageSize = 30;

  Future<WalletSummary> summary(String territoryId) async {
    final response = await _client.get(_journey, '', queryParameters: {'territoryId': territoryId});
    _ensure(response.statusCode);
    final summary = WalletSummary.fromJson(response.data);
    if (summary == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return summary;
  }

  Future<WalletPage<WalletEntry>> entries(String territoryId, {int page = 1}) =>
      _page('entries', territoryId, page, WalletEntry.fromJson);

  Future<WalletPage<WalletCredit>> credits(String territoryId, {int page = 1}) =>
      _page('credits', territoryId, page, WalletCredit.fromJson);

  Future<List<WalletRecipient>> recipients(String territoryId, {String? query}) async {
    final response = await _client.get(_journey, 'recipients', queryParameters: {
      'territoryId': territoryId,
      if (query != null && query.trim().isNotEmpty) 'q': query.trim(),
    });
    _ensure(response.statusCode);
    final data = response.data;
    return data is List ? data.map(WalletRecipient.fromJson).whereType<WalletRecipient>().toList() : const [];
  }

  /// [idempotencyKey]: uma por envio; repetir (rede caiu) não envia de novo.
  Future<WalletEntry> transfer({
    required String territoryId,
    required String toUserId,
    required int amount,
    String? note,
    required String idempotencyKey,
  }) async {
    final response = await _client.post(_journey, 'transfers', body: {
      'territoryId': territoryId,
      'toUserId': toUserId,
      'amount': amount,
      if (note != null && note.trim().isNotEmpty) 'note': note.trim(),
      'idempotencyKey': idempotencyKey,
    });
    _ensure(response.statusCode);
    final entry = WalletEntry.fromJson(response.data);
    if (entry == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return entry;
  }

  Future<WalletCredit> credit({
    required String territoryId,
    required String toUserId,
    required int amount,
    required String reason,
    required String idempotencyKey,
  }) async {
    final response = await _client.post(_journey, 'credits', body: {
      'territoryId': territoryId,
      'toUserId': toUserId,
      'amount': amount,
      'reason': reason.trim(),
      'idempotencyKey': idempotencyKey,
    });
    _ensure(response.statusCode);
    final credit = WalletCredit.fromJson(response.data);
    if (credit == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return credit;
  }

  Future<WalletSettings> settings(String territoryId) async {
    final response = await _client.get(_journey, 'settings', queryParameters: {'territoryId': territoryId});
    _ensure(response.statusCode);
    final settings = WalletSettings.fromJson(response.data);
    if (settings == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return settings;
  }

  /// O que a curadoria mudou nas regras da moeda; qualquer membro vê.
  Future<WalletPage<CurrencyRulesRevision>> rulesHistory(String territoryId, {int page = 1}) =>
      _page('settings/history', territoryId, page, CurrencyRulesRevision.fromJson);

  /// Só a curadoria (403 para os demais).
  Future<WalletSettings> updateSettings({
    required String territoryId,
    required String currencyName,
    required String currencySymbol,
    required int monthlyCreditCap,
    required int maxTransfer,
    required int maxCredit,
    required List<int> transferPresets,
    required List<int> creditPresets,
  }) async {
    final response = await _client.put(
      _journey,
      'settings?territoryId=${Uri.encodeQueryComponent(territoryId)}',
      body: {
        'currencyName': currencyName.trim(),
        'currencySymbol': currencySymbol.trim(),
        'monthlyCreditCap': monthlyCreditCap,
        'maxTransfer': maxTransfer,
        'maxCredit': maxCredit,
        'transferPresets': transferPresets,
        'creditPresets': creditPresets,
      },
    );
    _ensure(response.statusCode);
    final settings = WalletSettings.fromJson(response.data);
    if (settings == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return settings;
  }

  Future<WalletPage<T>> _page<T>(String path, String territoryId, int page, T? Function(Object?) parse) async {
    final response = await _client.get(_journey, path, queryParameters: {
      'territoryId': territoryId,
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    final data = response.data;
    if (data is! Map) return WalletPage<T>();
    final items = data['items'];
    return WalletPage<T>(
      items: items is List ? items.map(parse).whereType<T>().toList() : const [],
      hasMore: data['hasMore'] == true,
    );
  }

  void _ensure(int statusCode) {
    if (statusCode < 200 || statusCode >= 300) throw ApiException('HTTP $statusCode', statusCode: statusCode);
  }
}
