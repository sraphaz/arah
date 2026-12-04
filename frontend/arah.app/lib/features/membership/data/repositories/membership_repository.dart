import 'package:dio/dio.dart';
import 'package:http_parser/http_parser.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/network/bff_client.dart';
import '../models/membership_info.dart';

class MembershipRepository {
  MembershipRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  Future<MembershipInfo?> getTerritoryMembership(String territoryId) async {
    final response = await _client.get('membership', '$territoryId/me');
    if (response.statusCode == 404) return null;
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    final data = response.data as Map<String, dynamic>?;
    if (data == null) return null;
    return MembershipInfo.fromJson(data);
  }

  Future<List<MembershipInfo>> listMyMemberships() async {
    final response = await _client.get('membership', 'me');
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    final data = response.data as Map<String, dynamic>?;
    final list = data?['memberships'] as List? ?? [];
    return list.whereType<Map<String, dynamic>>().map(MembershipInfo.fromJson).toList();
  }

  Future<Map<String, dynamic>> becomeResident({
    required String territoryId,
    String? message,
  }) async {
    final response = await _client.post(
      'membership',
      '$territoryId/become-resident',
      body: {'message': message, 'recipientUserIds': null},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
    return response.data as Map<String, dynamic>? ?? {};
  }

  Future<void> verifyResidencyByGeo({
    required String territoryId,
    required double lat,
    required double lng,
  }) async {
    final response = await _client.post(
      'membership',
      '$territoryId/verify-residency/geo',
      body: {'lat': lat, 'lng': lng},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode);
    }
  }

  /// Envia o comprovante de residência (fica privado: só a curadoria vê) e
  /// abre a verificação para a curadoria do território.
  Future<void> uploadResidencyDocument({
    required String territoryId,
    required List<int> bytes,
    required String fileName,
    required String mimeType,
  }) async {
    final formData = FormData.fromMap({
      'file': MultipartFile.fromBytes(
        bytes,
        filename: fileName,
        contentType: MediaType.parse(mimeType),
      ),
    });
    await _client.postMultipart(
      'membership',
      '$territoryId/verify-residency/document/upload',
      formData: formData,
    );
  }

  /// Comprovante do pedido para morar: vira evidência privada (só a curadoria
  /// baixa) e vale para quem ainda é visitante. Devolve o id da evidência,
  /// que vai na mensagem do pedido.
  Future<String> uploadResidencyRequestDocument({
    required String territoryId,
    required List<int> bytes,
    required String fileName,
    required String mimeType,
  }) async {
    final formData = FormData.fromMap({
      'file': MultipartFile.fromBytes(
        bytes,
        filename: fileName,
        contentType: MediaType.parse(mimeType),
      ),
    });
    final response = await _client.postMultipart(
      'membership',
      '$territoryId/residency-request/document',
      formData: formData,
    );
    final data = response.data;
    final id = data is Map ? data['evidenceId']?.toString() : null;
    if (id == null || id.isEmpty) {
      throw ApiException('Resposta inválida', statusCode: response.statusCode);
    }
    return id;
  }
}
