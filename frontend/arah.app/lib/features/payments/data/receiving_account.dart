import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';

/// Documento de quem recebe (`Cpf` ou `Cnpj`).
enum ReceivingDocumentType { cpf('Cpf'), cnpj('Cnpj');
  const ReceivingDocumentType(this.api);
  final String api;

  static ReceivingDocumentType parse(Object? value) =>
      values.firstWhere((t) => t.api == value?.toString(), orElse: () => cpf);
}

/// Tipo da chave Pix, como a API manda.
enum PixKeyType { cpf('Cpf'), cnpj('Cnpj'), email('Email'), phone('Phone'), random('Random');
  const PixKeyType(this.api);
  final String api;

  static PixKeyType parse(Object? value) => values.firstWhere((t) => t.api == value?.toString(), orElse: () => cpf);
}

/// "Receber pelo Arah": para onde vai o dinheiro do que a pessoa vende, hospeda ou organiza.
class ReceivingAccount {
  const ReceivingAccount({
    required this.holderName,
    required this.documentType,
    required this.documentMasked,
    required this.pixKeyType,
    required this.pixKey,
    required this.status,
    this.statusReason,
    this.canReceive = false,
  });

  final String holderName;
  final ReceivingDocumentType documentType;

  /// Ex.: ***.982.247-** (o documento inteiro não volta da API).
  final String documentMasked;
  final PixKeyType pixKeyType;
  final String pixKey;

  /// `Pending`, `Active` ou `Rejected`.
  final String status;
  final String? statusReason;
  final bool canReceive;

  bool get isRejected => status == 'Rejected';

  static ReceivingAccount? fromJson(Object? json) {
    if (json is! Map) return null;
    return ReceivingAccount(
      holderName: json['holderName']?.toString() ?? '',
      documentType: ReceivingDocumentType.parse(json['documentType']),
      documentMasked: json['documentMasked']?.toString() ?? '',
      pixKeyType: PixKeyType.parse(json['pixKeyType']),
      pixKey: json['pixKey']?.toString() ?? '',
      status: json['status']?.toString() ?? 'Pending',
      statusReason: json['statusReason']?.toString(),
      canReceive: json['canReceive'] == true,
    );
  }
}

/// Jornada `me` do BFF → api/v1/users/me/receiving-account.
class ReceivingAccountRepository {
  ReceivingAccountRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// A minha conta, ou null se ainda não cadastrei (204).
  Future<ReceivingAccount?> get() async {
    final response = await _client.get('me', 'receiving-account');
    if (response.statusCode == 204) return null;
    _ensure(response.statusCode);
    return ReceivingAccount.fromJson(response.data);
  }

  Future<ReceivingAccount> save({
    required String holderName,
    required ReceivingDocumentType documentType,
    required String document,
    required PixKeyType pixKeyType,
    required String pixKey,
  }) async {
    final response = await _client.put('me', 'receiving-account', body: {
      'holderName': holderName.trim(),
      'documentType': documentType.api,
      'document': document,
      'pixKeyType': pixKeyType.api,
      'pixKey': pixKey.trim(),
    });
    _ensure(response.statusCode);
    final account = ReceivingAccount.fromJson(response.data);
    if (account == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return account;
  }

  void _ensure(int statusCode) {
    if (statusCode < 200 || statusCode >= 300) throw ApiException('HTTP $statusCode', statusCode: statusCode);
  }
}

/// Só os dígitos.
String onlyDigits(String text) => text.replaceAll(RegExp(r'[^0-9]'), '');

/// CPF com dígitos verificadores certos.
bool isValidCpf(String text) {
  final d = onlyDigits(text);
  if (d.length != 11 || RegExp(r'^(\d)\1{10}$').hasMatch(d)) return false;
  int check(int count) {
    var sum = 0;
    for (var i = 0; i < count; i++) {
      sum += int.parse(d[i]) * (count + 1 - i);
    }
    final rest = sum % 11;
    return rest < 2 ? 0 : 11 - rest;
  }

  return check(9) == int.parse(d[9]) && check(10) == int.parse(d[10]);
}

/// CNPJ com dígitos verificadores certos.
bool isValidCnpj(String text) {
  final d = onlyDigits(text);
  if (d.length != 14 || RegExp(r'^(\d)\1{13}$').hasMatch(d)) return false;
  int check(List<int> weights) {
    var sum = 0;
    for (var i = 0; i < weights.length; i++) {
      sum += int.parse(d[i]) * weights[i];
    }
    final rest = sum % 11;
    return rest < 2 ? 0 : 11 - rest;
  }

  return check(const [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) == int.parse(d[12]) &&
      check(const [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) == int.parse(d[13]);
}

/// A chave vale para o tipo? (mesmas regras da API)
bool isValidPixKey(PixKeyType type, String key) {
  final raw = key.trim();
  switch (type) {
    case PixKeyType.cpf:
      return isValidCpf(raw);
    case PixKeyType.cnpj:
      return isValidCnpj(raw);
    case PixKeyType.email:
      return RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$').hasMatch(raw);
    case PixKeyType.phone:
      var d = onlyDigits(raw);
      if ((d.length == 12 || d.length == 13) && d.startsWith('55')) d = d.substring(2);
      return (d.length == 10 || d.length == 11) && !d.startsWith('0');
    case PixKeyType.random:
      return RegExp(r'^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$').hasMatch(raw);
  }
}
