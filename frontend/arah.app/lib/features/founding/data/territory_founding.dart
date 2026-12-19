import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';

/// Fundação do território: `Open` (ninguém fundou), `Founding` (fundadora com curadoria
/// provisória), `ElectionDue` (falta eleger a curadoria) ou `Established`.
class TerritoryFounding {
  const TerritoryFounding({
    required this.territoryId,
    this.phase = 'Established',
    this.enabled = true,
    this.residentCount = 0,
    this.residentGoal = 1,
    this.startedAt,
    this.endsAt,
    this.founderId,
    this.founderName,
    this.isFounder = false,
    this.canFound = false,
    this.foundingDays = 90,
  });

  final String territoryId;
  final String phase;
  final bool enabled;
  final int residentCount;
  final int residentGoal;
  final DateTime? startedAt;
  final DateTime? endsAt;
  final String? founderId;
  final String? founderName;
  final bool isFounder;
  final bool canFound;

  /// Dias de curadoria provisória (configuração do servidor).
  final int foundingDays;

  bool get isOpen => phase == 'Open';
  bool get isFounding => phase == 'Founding';
  bool get isElectionDue => phase == 'ElectionDue';

  /// Alguém já fundou (ou o território já passou da fundação): não dá mais para fundar.
  bool get isTaken => !canFound && !isOpen;

  static TerritoryFounding? fromJson(Object? json) {
    if (json is! Map) return null;
    int number(Object? v) => v is num ? v.toInt() : int.tryParse(v?.toString() ?? '') ?? 0;
    return TerritoryFounding(
      territoryId: json['territoryId']?.toString() ?? '',
      phase: json['phase']?.toString() ?? 'Established',
      enabled: json['enabled'] != false,
      residentCount: number(json['residentCount']),
      residentGoal: number(json['residentGoal']).clamp(1, 1 << 30),
      startedAt: DateTime.tryParse(json['startedAtUtc']?.toString() ?? ''),
      endsAt: DateTime.tryParse(json['endsAtUtc']?.toString() ?? ''),
      founderId: json['founderUserId']?.toString(),
      founderName: json['founderName']?.toString(),
      isFounder: json['isFounder'] == true,
      canFound: json['canFound'] == true,
      foundingDays: number(json['foundingDays']).clamp(1, 1 << 30),
    );
  }
}

/// Jornada `territories` do BFF → api/v1/territories/{id}/founding.
class TerritoryFoundingRepository {
  TerritoryFoundingRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  Future<TerritoryFounding> status(String territoryId) async {
    final response = await _client.get('territories', '${Uri.encodeComponent(territoryId)}/founding');
    return _parse(response.statusCode, response.data);
  }

  /// Funda com a localização de agora (precisa estar dentro do território).
  Future<TerritoryFounding> found(String territoryId, {required double latitude, required double longitude}) async {
    final response = await _client.post(
      'territories',
      '${Uri.encodeComponent(territoryId)}/founding',
      body: {'latitude': latitude, 'longitude': longitude},
    );
    return _parse(response.statusCode, response.data);
  }

  TerritoryFounding _parse(int statusCode, Object? data) {
    if (statusCode < 200 || statusCode >= 300) throw ApiException('HTTP $statusCode', statusCode: statusCode);
    final founding = TerritoryFounding.fromJson(data);
    if (founding == null) throw ApiException('Resposta inválida', statusCode: statusCode);
    return founding;
  }
}
