import '../../../../core/network/api_exception.dart';
import '../../../../core/network/bff_client.dart';
import '../models/alert_item.dart';
import '../models/official_alert.dart';

class AlertsRepository {
  AlertsRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  Future<List<AlertItem>> listAlerts({required String territoryId}) async {
    if (territoryId.isEmpty) throw ArgumentError('territoryId is required');

    final response = await _client.get(
      'alerts',
      '',
      queryParameters: {'territoryId': territoryId},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException(
        'HTTP ${response.statusCode}',
        statusCode: response.statusCode,
        body: response.data?.toString(),
      );
    }

    final data = response.data;
    if (data is! List) return const [];
    return data
        .whereType<Map<String, dynamic>>()
        .map(AlertItem.fromJson)
        .toList();
  }

  /// Alertas oficiais em vigor: valem também para visitantes.
  Future<OfficialAlerts> listOfficial(String territoryId) async {
    final response = await _client.get('territories', '$territoryId/official-alerts');
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException('HTTP ${response.statusCode}', statusCode: response.statusCode, body: response.data?.toString());
    }
    return OfficialAlerts.fromJson(response.data);
  }

  Future<AlertItem> createAlert({
    required String territoryId,
    required String title,
    required String description,
  }) async {
    final response = await _client.post(
      'alerts',
      '',
      queryParameters: {'territoryId': territoryId},
      body: {'title': title, 'description': description},
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException(
        'HTTP ${response.statusCode}',
        statusCode: response.statusCode,
        body: response.data?.toString(),
      );
    }
    return AlertItem.fromJson(response.data as Map<String, dynamic>);
  }
}
