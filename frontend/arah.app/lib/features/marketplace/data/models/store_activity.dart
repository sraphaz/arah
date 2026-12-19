/// Venda da minha loja (SellerTransactionResponse da API).
class SellerSale {
  const SellerSale({
    required this.id,
    required this.netAmountInCents,
    required this.grossAmountInCents,
    this.platformFeeInCents = 0,
    required this.currency,
    required this.status,
    required this.createdAt,
  });

  final String id;
  final int netAmountInCents;
  final int grossAmountInCents;

  /// Taxa da Arah nesta venda, descontada no repasse.
  final int platformFeeInCents;
  final String currency;

  /// Pending | ReadyForPayout | ProcessingPayout | Paid | Failed | Canceled
  final String status;
  final DateTime createdAt;

  static int _cents(Object? value) =>
      value is num ? value.toInt() : int.tryParse(value?.toString() ?? '') ?? 0;

  static SellerSale? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return SellerSale(
      id: id,
      netAmountInCents: _cents(json['netAmountInCents']),
      grossAmountInCents: _cents(json['grossAmountInCents']),
      platformFeeInCents: _cents(json['platformFeeInCents']),
      currency: json['currency']?.toString() ?? 'BRL',
      status: json['status']?.toString() ?? '',
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? '') ??
          DateTime.fromMillisecondsSinceEpoch(0, isUtc: true),
    );
  }
}

/// Pergunta recebida sobre um produto da minha loja (InquiryResponse).
class ReceivedInquiry {
  const ReceivedInquiry({
    required this.id,
    required this.listingId,
    this.territoryId = '',
    this.message,
    required this.createdAt,
    this.replyMessage,
  });

  final String id;
  final String listingId;

  /// Minha resposta, quando já respondi.
  final String? replyMessage;

  bool get isAnswered => (replyMessage ?? '').trim().isNotEmpty;

  /// Território da loja que recebeu (a API junta todas as lojas do dono).
  final String territoryId;
  final String? message;
  final DateTime createdAt;

  static ReceivedInquiry? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return ReceivedInquiry(
      id: id,
      listingId: json['listingId']?.toString() ?? '',
      territoryId: json['territoryId']?.toString() ?? '',
      message: json['message']?.toString(),
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? '') ??
          DateTime.fromMillisecondsSinceEpoch(0, isUtc: true),
      replyMessage: json['replyMessage']?.toString(),
    );
  }
}
