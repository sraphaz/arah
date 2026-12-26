/// Projetos do território (FASE63) — modelos da jornada `projects` do BFF.
library;

import '../../media/data/media_item.dart';

String? _text(Object? v) {
  final s = v?.toString().trim();
  return s == null || s.isEmpty ? null : s;
}

int _int(Object? v) => (v as num?)?.toInt() ?? 0;

DateTime? _date(Object? v) => DateTime.tryParse(v?.toString() ?? '');

List<Map<String, dynamic>> _maps(Object? v) =>
    v is List ? v.whereType<Map>().map((m) => Map<String, dynamic>.from(m)).toList() : const [];

/// Onde o projeto acontece (põe o projeto no mapa).
class ProjectLocation {
  const ProjectLocation({required this.latitude, required this.longitude, this.label});

  final double latitude;
  final double longitude;
  final String? label;

  static ProjectLocation? fromJson(Object? raw) {
    if (raw is! Map) return null;
    final lat = raw['latitude'];
    final lng = raw['longitude'];
    if (lat is! num || lng is! num) return null;
    return ProjectLocation(latitude: lat.toDouble(), longitude: lng.toDouble(), label: _text(raw['label']));
  }

  Map<String, dynamic> toJson() => {'latitude': latitude, 'longitude': longitude, if (label != null) 'label': label};
}

/// Uma etapa: `Planned`, `Now` ou `Done`.
class ProjectStep {
  const ProjectStep({required this.title, required this.status});

  final String title;
  final String status;

  bool get isDone => status == 'Done';
  bool get isNow => status == 'Now';

  static ProjectStep? fromJson(Map<String, dynamic> json) {
    final title = _text(json['title']);
    if (title == null) return null;
    final status = json['status']?.toString();
    return ProjectStep(title: title, status: status == 'Now' || status == 'Done' ? status! : 'Planned');
  }

  Map<String, dynamic> toJson() => {'title': title, 'status': status};
}

/// Um projeto como aparece na lista e no topo do detalhe.
class Project {
  const Project({
    required this.id,
    required this.territoryId,
    required this.title,
    required this.goal,
    required this.area,
    required this.status,
    required this.creatorName,
    this.participantCount = 0,
    this.openNeedCount = 0,
    this.progressPercent = 0,
    this.isParticipant = false,
    this.isOrganizer = false,
    this.isFollowing = false,
    this.steps = const [],
    this.createdAt,
    this.media = const [],
    this.location,
    this.isPublic = false,
  });

  final String id;
  final String territoryId;
  final String title;
  final String goal;

  /// Regeneration | Food | Care | Culture | Knowledge | Infrastructure | Other.
  final String area;

  /// Forming | Active | Completed | Closed.
  final String status;
  final String creatorName;
  final int participantCount;
  final int openNeedCount;
  final int progressPercent;
  final bool isParticipant;
  final bool isOrganizer;
  final bool isFollowing;
  final List<ProjectStep> steps;
  final DateTime? createdAt;

  /// Fotos e vídeo, na ordem; a primeira foto é a capa.
  final List<MediaItem> media;

  String? get coverUrl => mediaCoverUrl(media);

  /// Onde acontece; sem local, o projeto não aparece no mapa.
  final ProjectLocation? location;

  /// A organização abriu a página que quem não tem conta pode ler.
  final bool isPublic;

  bool get isForming => status == 'Forming';
  bool get isOpen => status == 'Forming' || status == 'Active';

  ProjectStep? get currentStep => steps.where((s) => s.isNow).firstOrNull;

  static Project? fromJson(Object? raw) {
    if (raw is! Map) return null;
    final json = Map<String, dynamic>.from(raw);
    final id = _text(json['id']);
    final title = _text(json['title']);
    if (id == null || title == null) return null;
    final createdBy = json['createdBy'];
    return Project(
      id: id,
      territoryId: json['territoryId']?.toString() ?? '',
      title: title,
      goal: json['goal']?.toString() ?? '',
      area: _text(json['area']) ?? 'Other',
      status: _text(json['status']) ?? 'Forming',
      creatorName: createdBy is Map ? createdBy['displayName']?.toString() ?? '' : '',
      participantCount: _int(json['participantCount']),
      openNeedCount: _int(json['openNeedCount']),
      progressPercent: _int(json['progressPercent']).clamp(0, 100),
      isParticipant: json['isParticipant'] == true,
      isOrganizer: json['isOrganizer'] == true,
      isFollowing: json['isFollowing'] == true,
      steps: _maps(json['steps']).map(ProjectStep.fromJson).whereType<ProjectStep>().toList(),
      createdAt: _date(json['createdAtUtc']),
      media: MediaItem.listFrom(json['media']),
      location: ProjectLocation.fromJson(json['location']),
      isPublic: json['isPublic'] == true,
    );
  }
}

/// Uma necessidade: o pedido e quanto já foi comprometido.
class ProjectNeed {
  const ProjectNeed({
    required this.id,
    required this.title,
    required this.kind,
    required this.requested,
    required this.committed,
    required this.unit,
  });

  final String id;
  final String title;

  /// Material | Tool | People | Transport | Knowledge | Other.
  final String kind;
  final int requested;
  final int committed;
  final String unit;

  int get missing => (requested - committed).clamp(0, requested);
  bool get isCovered => requested > 0 && committed >= requested;
  double get progress => requested <= 0 ? 0 : (committed / requested).clamp(0, 1).toDouble();

  static ProjectNeed? fromJson(Map<String, dynamic> json) {
    final id = _text(json['id']);
    final title = _text(json['title']);
    if (id == null || title == null) return null;
    return ProjectNeed(
      id: id,
      title: title,
      kind: _text(json['kind']) ?? 'Other',
      requested: _int(json['requested']),
      committed: _int(json['committed']),
      unit: json['unit']?.toString() ?? '',
    );
  }
}

class ProjectParticipant {
  const ProjectParticipant({required this.userId, required this.displayName, required this.isOrganizer});

  final String userId;
  final String displayName;
  final bool isOrganizer;

  static ProjectParticipant fromJson(Map<String, dynamic> json) => ProjectParticipant(
        userId: json['userId']?.toString() ?? '',
        displayName: json['displayName']?.toString() ?? '',
        isOrganizer: json['role']?.toString() == 'Organizer',
      );
}

/// Ajuda oferecida a uma necessidade. Status: Offered | Confirmed | Fulfilled | Withdrawn.
class ProjectCommitment {
  const ProjectCommitment({
    required this.id,
    required this.needId,
    required this.userName,
    required this.quantity,
    required this.status,
    this.note,
    this.isMine = false,
  });

  final String id;
  final String needId;
  final String userName;
  final int quantity;
  final String status;
  final String? note;
  final bool isMine;

  bool get isOpen => status == 'Offered' || status == 'Confirmed';

  static ProjectCommitment? fromJson(Map<String, dynamic> json) {
    final id = _text(json['id']);
    if (id == null) return null;
    final user = json['user'];
    return ProjectCommitment(
      id: id,
      needId: json['needId']?.toString() ?? '',
      userName: user is Map ? user['displayName']?.toString() ?? '' : '',
      quantity: _int(json['quantity']),
      status: _text(json['status']) ?? 'Offered',
      note: _text(json['note']),
      isMine: json['isMine'] == true,
    );
  }
}

class ProjectHistoryEntry {
  const ProjectHistoryEntry({required this.change, this.at});

  final String change;
  final DateTime? at;
}

/// Detalhe: projeto, necessidades, participantes, meus compromissos e histórico.
class ProjectDetail {
  const ProjectDetail({
    required this.project,
    this.needs = const [],
    this.participants = const [],
    this.myCommitments = const [],
    this.history = const [],
    this.participantsToActivate = 3,
  });

  final Project project;
  final List<ProjectNeed> needs;
  final List<ProjectParticipant> participants;
  final List<ProjectCommitment> myCommitments;
  final List<ProjectHistoryEntry> history;
  final int participantsToActivate;

  /// Pessoas que ainda faltam para o projeto sair da formação.
  int get missingParticipants =>
      project.isForming ? (participantsToActivate - project.participantCount).clamp(0, participantsToActivate) : 0;

  ProjectCommitment? myOpenCommitmentFor(String needId) =>
      myCommitments.where((c) => c.needId == needId && c.isOpen).firstOrNull;

  static ProjectDetail? fromJson(Object? raw) {
    if (raw is! Map) return null;
    final json = Map<String, dynamic>.from(raw);
    final project = Project.fromJson(json['project']);
    if (project == null) return null;
    return ProjectDetail(
      project: project,
      needs: _maps(json['needs']).map(ProjectNeed.fromJson).whereType<ProjectNeed>().toList(),
      participants: _maps(json['participants']).map(ProjectParticipant.fromJson).toList(),
      myCommitments: _maps(json['myCommitments']).map(ProjectCommitment.fromJson).whereType<ProjectCommitment>().toList(),
      history: _maps(json['history'])
          .map((h) => ProjectHistoryEntry(change: h['change']?.toString() ?? '', at: _date(h['atUtc'])))
          .where((h) => h.change.isNotEmpty)
          .toList(),
      participantsToActivate: json['participantsToActivate'] is num ? _int(json['participantsToActivate']) : 3,
    );
  }
}

class ProjectPage {
  const ProjectPage({this.items = const [], this.hasMore = false});

  final List<Project> items;
  final bool hasMore;

  static ProjectPage fromJson(Object? raw) {
    if (raw is! Map) return const ProjectPage();
    final items = raw['items'];
    return ProjectPage(
      items: items is List ? items.map(Project.fromJson).whereType<Project>().toList() : const [],
      hasMore: raw['hasMore'] == true,
    );
  }
}
