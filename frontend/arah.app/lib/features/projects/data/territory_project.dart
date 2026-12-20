import '../../../core/network/bff_client.dart';

DateTime _date(Object? value) =>
    DateTime.tryParse(value?.toString() ?? '') ?? DateTime.fromMillisecondsSinceEpoch(0, isUtc: true);

DateTime? _dateOrNull(Object? value) => value == null ? null : DateTime.tryParse(value.toString());

String? _text(Object? value) {
  final s = value?.toString();
  return s == null || s.trim().isEmpty ? null : s;
}

double _number(Object? value) => value is num ? value.toDouble() : double.tryParse(value?.toString() ?? '') ?? 0;

List<Map<String, dynamic>> _list(Object? value) =>
    value is List ? value.whereType<Map<String, dynamic>>().toList() : const [];

/// Projeto na lista (ProjectSummaryResponse).
class ProjectSummary {
  const ProjectSummary({
    required this.id,
    required this.title,
    required this.objective,
    required this.category,
    required this.origin,
    required this.status,
    required this.visibility,
    required this.requestsTerritoryFund,
    required this.participantCount,
    required this.openNeedCount,
    required this.stepCount,
    required this.stepsDone,
    required this.updatedAt,
    this.myRole,
  });

  final String id;
  final String title;
  final String objective;

  /// Regeneration | Care | Community | Economy | Culture | Education | Infrastructure | Other
  final String category;

  /// Personal | Organization | Community
  final String origin;

  /// Proposed | Active | Completed | Cancelled | Archived
  final String status;
  final String visibility;
  final bool requestsTerritoryFund;
  final int participantCount;
  final int openNeedCount;
  final int stepCount;
  final int stepsDone;
  final DateTime updatedAt;

  /// Lead | Collaborator | Participant, ou nulo se a pessoa não participa.
  final String? myRole;

  static ProjectSummary? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return ProjectSummary(
      id: id,
      title: json['title']?.toString() ?? '',
      objective: json['objective']?.toString() ?? '',
      category: json['category']?.toString() ?? 'Other',
      origin: json['origin']?.toString() ?? 'Personal',
      status: json['status']?.toString() ?? 'Active',
      visibility: json['visibility']?.toString() ?? 'Public',
      requestsTerritoryFund: json['requestsTerritoryFund'] == true,
      participantCount: (json['participantCount'] as num?)?.toInt() ?? 0,
      openNeedCount: (json['openNeedCount'] as num?)?.toInt() ?? 0,
      stepCount: (json['stepCount'] as num?)?.toInt() ?? 0,
      stepsDone: (json['stepsDone'] as num?)?.toInt() ?? 0,
      updatedAt: _date(json['updatedAtUtc']),
      myRole: _text(json['myRole']),
    );
  }
}

class ProjectParticipant {
  const ProjectParticipant({required this.userId, required this.displayName, required this.role});

  final String userId;
  final String displayName;
  final String role;
}

class ProjectStep {
  const ProjectStep({
    required this.id,
    required this.kind,
    required this.title,
    required this.status,
    this.dueAt,
    this.assigneeUserId,
    this.dependsOnStepId,
  });

  final String id;

  /// Milestone | Task
  final String kind;
  final String title;

  /// Open | InProgress | Done | Cancelled
  final String status;
  final DateTime? dueAt;
  final String? assigneeUserId;
  final String? dependsOnStepId;

  bool get isDone => status == 'Done';
}

class ProjectNeed {
  const ProjectNeed({
    required this.id,
    required this.kind,
    required this.title,
    required this.quantity,
    required this.coveredQuantity,
    required this.status,
    this.description,
    this.unit,
  });

  final String id;

  /// Material | Tool | Service | Knowledge | Transport | Volunteers | Other
  final String kind;
  final String title;
  final String? description;
  final double quantity;
  final String? unit;
  final double coveredQuantity;

  /// Open | Covered | Cancelled
  final String status;

  bool get isOpen => status == 'Open';
}

class ProjectContribution {
  const ProjectContribution({
    required this.id,
    required this.userId,
    required this.displayName,
    required this.description,
    required this.status,
    this.needId,
    this.quantity,
  });

  final String id;
  final String? needId;
  final String userId;
  final String displayName;
  final String description;
  final double? quantity;

  /// Offered | Confirmed | Declined | Withdrawn
  final String status;

  bool get isOffered => status == 'Offered';
}

class ProjectLink {
  const ProjectLink({required this.id, required this.kind, required this.targetId, required this.available, this.title});

  final String id;

  /// Event | Demand | GroupBuy | Voting | NaturalAsset | Place | Alert
  final String kind;
  final String targetId;
  final String? title;

  /// Falso quando o alvo saiu do território ou deixou de existir.
  final bool available;
}

class ProjectUpdate {
  const ProjectUpdate({
    required this.id,
    required this.kind,
    required this.authorName,
    required this.text,
    required this.createdAt,
    this.evidenceUrl,
  });

  final String id;

  /// Created | Note | Evidence | StatusChanged | StepDone | ContributionConfirmed | Decision
  final String kind;
  final String authorName;
  final String text;
  final String? evidenceUrl;
  final DateTime createdAt;
}

/// Projeto completo, como quem pede o vê (ProjectDetailResponse).
class ProjectDetail {
  const ProjectDetail({
    required this.id,
    required this.territoryId,
    required this.title,
    required this.objective,
    required this.category,
    required this.origin,
    required this.status,
    required this.visibility,
    required this.requestsTerritoryFund,
    required this.version,
    required this.canManage,
    required this.canDecide,
    required this.canJoin,
    required this.participants,
    required this.steps,
    required this.needs,
    required this.contributions,
    required this.links,
    required this.updates,
    this.justification,
    this.organizationName,
    this.fundRequestNote,
    this.outcomeSummary,
    this.learnings,
    this.closeReason,
    this.myRole,
  });

  final String id;
  final String territoryId;
  final String title;
  final String objective;
  final String? justification;
  final String category;
  final String origin;
  final String? organizationName;
  final String status;
  final String visibility;
  final bool requestsTerritoryFund;
  final String? fundRequestNote;
  final String? outcomeSummary;
  final String? learnings;
  final String? closeReason;
  final int version;
  final String? myRole;
  final bool canManage;
  final bool canDecide;
  final bool canJoin;
  final List<ProjectParticipant> participants;
  final List<ProjectStep> steps;
  final List<ProjectNeed> needs;
  final List<ProjectContribution> contributions;
  final List<ProjectLink> links;
  final List<ProjectUpdate> updates;

  bool get isActive => status == 'Active';
  bool get isClosed => status == 'Completed' || status == 'Cancelled' || status == 'Archived';
  bool get isParticipant => myRole != null;
  bool get isLead => myRole == 'Lead';

  static ProjectDetail? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    return ProjectDetail(
      id: id,
      territoryId: json['territoryId']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      objective: json['objective']?.toString() ?? '',
      justification: _text(json['justification']),
      category: json['category']?.toString() ?? 'Other',
      origin: json['origin']?.toString() ?? 'Personal',
      organizationName: _text(json['organizationName']),
      status: json['status']?.toString() ?? 'Active',
      visibility: json['visibility']?.toString() ?? 'Public',
      requestsTerritoryFund: json['requestsTerritoryFund'] == true,
      fundRequestNote: _text(json['fundRequestNote']),
      outcomeSummary: _text(json['outcomeSummary']),
      learnings: _text(json['learnings']),
      closeReason: _text(json['closeReason']),
      version: (json['version'] as num?)?.toInt() ?? 0,
      myRole: _text(json['myRole']),
      canManage: json['canManage'] == true,
      canDecide: json['canDecide'] == true,
      canJoin: json['canJoin'] == true,
      participants: _list(json['participants'])
          .map((p) => ProjectParticipant(
                userId: p['userId']?.toString() ?? '',
                displayName: p['displayName']?.toString() ?? '',
                role: p['role']?.toString() ?? 'Participant',
              ))
          .toList(),
      steps: _list(json['steps'])
          .map((s) => ProjectStep(
                id: s['id']?.toString() ?? '',
                kind: s['kind']?.toString() ?? 'Task',
                title: s['title']?.toString() ?? '',
                status: s['status']?.toString() ?? 'Open',
                dueAt: _dateOrNull(s['dueAtUtc']),
                assigneeUserId: _text(s['assigneeUserId']),
                dependsOnStepId: _text(s['dependsOnStepId']),
              ))
          .toList(),
      needs: _list(json['needs'])
          .map((n) => ProjectNeed(
                id: n['id']?.toString() ?? '',
                kind: n['kind']?.toString() ?? 'Other',
                title: n['title']?.toString() ?? '',
                description: _text(n['description']),
                quantity: _number(n['quantity']),
                unit: _text(n['unit']),
                coveredQuantity: _number(n['coveredQuantity']),
                status: n['status']?.toString() ?? 'Open',
              ))
          .toList(),
      contributions: _list(json['contributions'])
          .map((c) => ProjectContribution(
                id: c['id']?.toString() ?? '',
                needId: _text(c['needId']),
                userId: c['userId']?.toString() ?? '',
                displayName: c['displayName']?.toString() ?? '',
                description: c['description']?.toString() ?? '',
                quantity: c['quantity'] == null ? null : _number(c['quantity']),
                status: c['status']?.toString() ?? 'Offered',
              ))
          .toList(),
      links: _list(json['links'])
          .map((l) => ProjectLink(
                id: l['id']?.toString() ?? '',
                kind: l['kind']?.toString() ?? '',
                targetId: l['targetId']?.toString() ?? '',
                title: _text(l['title']),
                available: l['available'] == true,
              ))
          .toList(),
      updates: _list(json['updates'])
          .map((u) => ProjectUpdate(
                id: u['id']?.toString() ?? '',
                kind: u['kind']?.toString() ?? 'Note',
                authorName: u['authorName']?.toString() ?? '',
                text: u['text']?.toString() ?? '',
                evidenceUrl: _text(u['evidenceUrl']),
                createdAt: _date(u['createdAtUtc']),
              ))
          .toList(),
    );
  }
}

/// Uma ou mais páginas da lista e o total do filtro (para "ver mais").
class ProjectsPage {
  const ProjectsPage({required this.items, required this.total});

  final List<ProjectSummary> items;
  final int total;

  bool get hasMore => items.length < total;
}

/// Projetos do território (jornada `territories` do BFF → api/v1/territories/{id}/projects).
class ProjectsRepository {
  ProjectsRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'territories';

  String _base(String territoryId) => '${Uri.encodeComponent(territoryId)}/projects';

  String _project(String territoryId, String projectId) => '${_base(territoryId)}/${Uri.encodeComponent(projectId)}';

  static const pageSize = 50;

  /// GET projects — ativos (ou `status`, ex. `Completed`) e por categoria, uma página e o total do filtro.
  Future<ProjectsPage> list(String territoryId, {String? status, String? category, int skip = 0}) async {
    final response = await _client.get(_journey, _base(territoryId), queryParameters: {
      if (status != null) 'status': status,
      if (category != null) 'category': category,
      'skip': skip,
      'take': pageSize,
    });
    final data = response.data;
    if (data is! Map<String, dynamic>) return const ProjectsPage(items: [], total: 0);
    final items = data['items'] is List ? data['items'] as List : const [];
    return ProjectsPage(
      items: items.map(ProjectSummary.fromJson).whereType<ProjectSummary>().toList(),
      total: (data['total'] as num?)?.toInt() ?? items.length,
    );
  }

  /// GET projects/me — projetos em que participo.
  Future<List<ProjectSummary>> mine(String territoryId) async {
    final response = await _client.get(_journey, '${_base(territoryId)}/me');
    final data = response.data;
    if (data is! List) return const [];
    return data.map(ProjectSummary.fromJson).whereType<ProjectSummary>().toList();
  }

  Future<ProjectDetail> get(String territoryId, String projectId) async {
    final response = await _client.get(_journey, _project(territoryId, projectId));
    return _detail(response.data);
  }

  Future<ProjectDetail> create(
    String territoryId, {
    required String title,
    required String objective,
    String? justification,
    required String category,
    required String origin,
    String? organizationName,
    bool requestsTerritoryFund = false,
    String? fundRequestNote,
    String visibility = 'Public',
  }) async {
    final response = await _client.post(_journey, _base(territoryId), body: {
      'title': title.trim(),
      'objective': objective.trim(),
      if (_text(justification) != null) 'justification': justification!.trim(),
      'category': category,
      'origin': origin,
      if (_text(organizationName) != null) 'organizationName': organizationName!.trim(),
      'requestsTerritoryFund': requestsTerritoryFund,
      if (requestsTerritoryFund && _text(fundRequestNote) != null) 'fundRequestNote': fundRequestNote!.trim(),
      'visibility': visibility,
    });
    return _detail(response.data);
  }

  Future<ProjectDetail> join(String territoryId, String projectId) => _post(territoryId, projectId, 'join');

  Future<ProjectDetail> leave(String territoryId, String projectId) => _post(territoryId, projectId, 'leave');

  Future<ProjectDetail> addStep(String territoryId, String projectId, {required String title, String kind = 'Task', DateTime? dueAt}) =>
      _post(territoryId, projectId, 'steps', {
        'title': title.trim(),
        'kind': kind,
        if (dueAt != null) 'dueAtUtc': dueAt.toUtc().toIso8601String(),
      });

  Future<ProjectDetail> setStepStatus(String territoryId, String projectId, String stepId, String status) =>
      _post(territoryId, projectId, 'steps/${Uri.encodeComponent(stepId)}/status', {'status': status});

  Future<ProjectDetail> addNeed(
    String territoryId,
    String projectId, {
    required String kind,
    required String title,
    required double quantity,
    String? unit,
    String? description,
  }) =>
      _post(territoryId, projectId, 'needs', {
        'kind': kind,
        'title': title.trim(),
        'quantity': quantity,
        if (_text(unit) != null) 'unit': unit!.trim(),
        if (_text(description) != null) 'description': description!.trim(),
      });

  Future<ProjectDetail> cancelNeed(String territoryId, String projectId, String needId) =>
      _post(territoryId, projectId, 'needs/${Uri.encodeComponent(needId)}/cancel');

  Future<ProjectDetail> offer(String territoryId, String projectId, {String? needId, required String description, double? quantity}) =>
      _post(territoryId, projectId, 'contributions', {
        if (needId != null) 'needId': needId,
        'description': description.trim(),
        if (quantity != null) 'quantity': quantity,
      });

  /// `action`: confirm | decline | withdraw
  Future<ProjectDetail> contribution(String territoryId, String projectId, String contributionId, String action) =>
      _post(territoryId, projectId, 'contributions/${Uri.encodeComponent(contributionId)}/$action');

  Future<ProjectDetail> addLink(String territoryId, String projectId, {required String kind, required String targetId}) =>
      _post(territoryId, projectId, 'links', {'kind': kind, 'targetId': targetId});

  Future<ProjectDetail> addUpdate(String territoryId, String projectId, {required String text, String kind = 'Note', String? evidenceUrl}) =>
      _post(territoryId, projectId, 'updates', {
        'kind': kind,
        'text': text.trim(),
        if (_text(evidenceUrl) != null) 'evidenceUrl': evidenceUrl!.trim(),
      });

  Future<ProjectDetail> complete(String territoryId, String projectId, {required String outcome, String? learnings}) =>
      _post(territoryId, projectId, 'complete', {
        'outcome': outcome.trim(),
        if (_text(learnings) != null) 'learnings': learnings!.trim(),
      });

  Future<ProjectDetail> cancel(String territoryId, String projectId, {required String reason}) =>
      _post(territoryId, projectId, 'cancel', {'reason': reason.trim()});

  Future<ProjectDetail> decide(String territoryId, String projectId, {required bool approve, String? reason}) =>
      _post(territoryId, projectId, 'decision', {
        'approve': approve,
        if (_text(reason) != null) 'reason': reason!.trim(),
      });

  Future<ProjectDetail> _post(String territoryId, String projectId, String path, [Map<String, dynamic>? body]) async {
    final response = await _client.post(_journey, '${_project(territoryId, projectId)}/$path', body: body ?? const {});
    return _detail(response.data);
  }

  ProjectDetail _detail(Object? data) {
    final detail = ProjectDetail.fromJson(data);
    if (detail == null) throw const FormatException('Projeto inválido.');
    return detail;
  }
}
