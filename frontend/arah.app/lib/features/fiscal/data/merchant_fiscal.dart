import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';

/// CPF ou CNPJ: só dígitos e dígitos verificadores (o servidor confere de novo).
class BrazilianDocument {
  static String digits(String? text) => (text ?? '').replaceAll(RegExp(r'[^0-9]'), '');

  static bool isValidCpf(String d) {
    if (d.length != 11 || d.split('').toSet().length == 1) return false;
    int check(int count, int startWeight) {
      var sum = 0;
      for (var i = 0; i < count; i++) {
        sum += int.parse(d[i]) * (startWeight - i);
      }
      final rest = sum % 11;
      return rest < 2 ? 0 : 11 - rest;
    }

    return check(9, 10) == int.parse(d[9]) && check(10, 11) == int.parse(d[10]);
  }

  static bool isValidCnpj(String d) {
    if (d.length != 14 || d.split('').toSet().length == 1) return false;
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
}

/// Cadastro fiscal enviado pela loja.
class MerchantFiscalProfile {
  const MerchantFiscalProfile({
    required this.taxIdType,
    required this.taxId,
    required this.legalName,
    required this.municipalityIbge,
    required this.taxRegime,
    this.cnae,
    required this.kycStatus,
    this.reviewNote,
    this.revision = 1,
  });

  /// `Cpf` ou `Cnpj`.
  final String taxIdType;
  final String taxId;
  final String legalName;
  final String municipalityIbge;

  /// `PessoaFisica`, `Mei`, `SimplesNacional`, `LucroPresumido` ou `LucroReal`.
  final String taxRegime;
  final String? cnae;

  /// `Pending`, `Approved` ou `Rejected`.
  final String kycStatus;
  final String? reviewNote;

  /// Versão dos dados enviados (sobe a cada reenvio).
  final int revision;

  bool get isApproved => kycStatus == 'Approved';
  bool get isRejected => kycStatus == 'Rejected';
  bool get isPending => kycStatus == 'Pending';

  static MerchantFiscalProfile? fromJson(Object? json) {
    if (json is! Map) return null;
    return MerchantFiscalProfile(
      taxIdType: json['taxIdType']?.toString() ?? 'Cpf',
      taxId: json['taxId']?.toString() ?? '',
      legalName: json['legalName']?.toString() ?? '',
      municipalityIbge: json['municipalityIbge']?.toString() ?? '',
      taxRegime: json['taxRegime']?.toString() ?? 'PessoaFisica',
      cnae: json['cnae']?.toString(),
      kycStatus: json['kycStatus']?.toString() ?? 'Pending',
      reviewNote: json['reviewNote']?.toString(),
      revision: json['revision'] is num ? (json['revision'] as num).toInt() : 1,
    );
  }
}

/// Situação fiscal da loja no território.
class MerchantFiscalStatus {
  const MerchantFiscalStatus({
    required this.storeId,
    this.required = false,
    this.canSell = true,
    this.defaultMunicipalityIbge,
    this.profile,
  });

  final String storeId;

  /// O território tem pacote fiscal ativo: a loja precisa do cadastro aprovado para vender.
  final bool required;
  final bool canSell;
  final String? defaultMunicipalityIbge;
  final MerchantFiscalProfile? profile;

  static MerchantFiscalStatus? fromJson(Object? json) {
    if (json is! Map) return null;
    return MerchantFiscalStatus(
      storeId: json['storeId']?.toString() ?? '',
      required: json['required'] == true,
      canSell: json['canSell'] != false,
      defaultMunicipalityIbge: json['defaultMunicipalityIbge']?.toString(),
      profile: MerchantFiscalProfile.fromJson(json['profile']),
    );
  }
}

/// marketplace-v1/stores/{id}/fiscal-profile (api/v1).
class MerchantFiscalRepository {
  MerchantFiscalRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'marketplace-v1';

  Future<MerchantFiscalStatus> status(String storeId) async {
    final response = await _client.get(_journey, 'stores/${Uri.encodeComponent(storeId)}/fiscal-profile');
    _ensure(response.statusCode);
    final status = MerchantFiscalStatus.fromJson(response.data);
    if (status == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return status;
  }

  Future<MerchantFiscalStatus> submit(
    String storeId, {
    required String taxIdType,
    required String taxId,
    required String legalName,
    required String municipalityIbge,
    required String taxRegime,
    String? cnae,
  }) async {
    final response = await _client.put(_journey, 'stores/${Uri.encodeComponent(storeId)}/fiscal-profile', body: {
      'taxIdType': taxIdType,
      'taxId': BrazilianDocument.digits(taxId),
      'legalName': legalName.trim(),
      'municipalityIbge': BrazilianDocument.digits(municipalityIbge),
      'taxRegime': taxRegime,
      if (cnae != null && cnae.trim().isNotEmpty) 'cnae': BrazilianDocument.digits(cnae),
    });
    _ensure(response.statusCode);
    final status = MerchantFiscalStatus.fromJson(response.data);
    if (status == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return status;
  }

  void _ensure(int statusCode) {
    if (statusCode < 200 || statusCode >= 300) throw ApiException('HTTP $statusCode', statusCode: statusCode);
  }
}
