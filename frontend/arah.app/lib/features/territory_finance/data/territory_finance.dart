import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';

/// Pessoa na gestão financeira do território.
class FinanceManager {
  const FinanceManager({required this.userId, required this.displayName, required this.since, required this.isMe});

  final String userId;
  final String displayName;
  final DateTime? since;
  final bool isMe;

  factory FinanceManager.fromJson(Map<String, dynamic> json) => FinanceManager(
        userId: json['userId']?.toString() ?? '',
        displayName: json['displayName']?.toString() ?? '',
        since: DateTime.tryParse(json['sinceUtc']?.toString() ?? ''),
        isMe: json['isMe'] == true,
      );
}

/// Quem faz a gestão e o que eu posso fazer.
class FinanceTeam {
  const FinanceTeam({required this.managers, required this.maxManagers, required this.canManageTeam, required this.canViewFinance});

  final List<FinanceManager> managers;
  final int maxManagers;
  final bool canManageTeam;
  final bool canViewFinance;

  bool get isFull => managers.length >= maxManagers;

  factory FinanceTeam.fromJson(Map<String, dynamic> json) => FinanceTeam(
        managers: (json['managers'] as List? ?? const [])
            .whereType<Map<String, dynamic>>()
            .map(FinanceManager.fromJson)
            .toList(),
        maxManagers: (json['maxManagers'] as num?)?.toInt() ?? 0,
        canManageTeam: json['canManageTeam'] == true,
        canViewFinance: json['canViewFinance'] == true,
      );
}

/// Uma parte da divisão da taxa (ex.: plataforma, território).
class FinanceLine {
  const FinanceLine(this.recipient, this.amount);
  final String recipient;
  final double amount;
}

/// Resumo do período.
class FinanceOverview {
  const FinanceOverview({
    required this.days,
    required this.currency,
    required this.salesCount,
    required this.grossAmount,
    required this.feeAmount,
    required this.lines,
    required this.balanceNetCents,
    required this.canManageTeam,
  });

  final int days;
  final String currency;
  final int salesCount;
  final double grossAmount;
  final double feeAmount;
  final List<FinanceLine> lines;
  final int? balanceNetCents;
  final bool canManageTeam;

  factory FinanceOverview.fromJson(Map<String, dynamic> json) {
    final balance = json['balance'];
    return FinanceOverview(
      days: (json['days'] as num?)?.toInt() ?? 30,
      currency: json['currency']?.toString() ?? 'BRL',
      salesCount: (json['salesCount'] as num?)?.toInt() ?? 0,
      grossAmount: (json['grossAmount'] as num?)?.toDouble() ?? 0,
      feeAmount: (json['feeAmount'] as num?)?.toDouble() ?? 0,
      lines: (json['lines'] as List? ?? const [])
          .whereType<Map<String, dynamic>>()
          .map((l) => FinanceLine(l['recipient']?.toString() ?? '', (l['amount'] as num?)?.toDouble() ?? 0))
          .toList(),
      balanceNetCents: balance is Map<String, dynamic> ? (balance['netCents'] as num?)?.toInt() : null,
      canManageTeam: json['canManageTeam'] == true,
    );
  }
}

class FinanceCandidate {
  const FinanceCandidate(this.userId, this.displayName);
  final String userId;
  final String displayName;
}

/// Finanças do território pela jornada `territories` do BFF.
class TerritoryFinanceRepository {
  TerritoryFinanceRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  String _base(String territoryId) => '${Uri.encodeComponent(territoryId)}/finance';

  /// Gestão atual; null quando a pessoa não é curadoria nem gestão (403).
  Future<FinanceTeam?> team(String territoryId) async {
    try {
      final response = await _client.get('territories', '${_base(territoryId)}/managers');
      return FinanceTeam.fromJson(response.data as Map<String, dynamic>);
    } on ApiException catch (e) {
      if (e.isForbidden) return null;
      rethrow;
    }
  }

  Future<FinanceOverview> overview(String territoryId, {int? days}) async {
    final response = await _client.get('territories', _base(territoryId),
        queryParameters: days == null ? null : {'days': '$days'});
    return FinanceOverview.fromJson(response.data as Map<String, dynamic>);
  }

  Future<List<FinanceCandidate>> candidates(String territoryId, String query) async {
    final response = await _client.get('territories', '${_base(territoryId)}/managers/candidates',
        queryParameters: {'q': query});
    return (response.data as List? ?? const [])
        .whereType<Map<String, dynamic>>()
        .map((c) => FinanceCandidate(c['userId']?.toString() ?? '', c['displayName']?.toString() ?? ''))
        .toList();
  }

  Future<FinanceTeam> appoint(String territoryId, String userId) async {
    final response = await _client.post('territories', '${_base(territoryId)}/managers', body: {'userId': userId});
    return FinanceTeam.fromJson(response.data as Map<String, dynamic>);
  }

  Future<FinanceTeam> remove(String territoryId, String userId) async {
    final response = await _client.delete('territories', '${_base(territoryId)}/managers/${Uri.encodeComponent(userId)}');
    return FinanceTeam.fromJson(response.data as Map<String, dynamic>);
  }
}
