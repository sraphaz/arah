import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import 'project.dart';

/// Projetos do território (jornada `projects` do BFF → api/v1/projects, FASE63).
class ProjectsRepository {
  ProjectsRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'projects';
  static const pageSize = 20;

  /// GET projects — `filter`: `near` (todos do território), `featured` ou `mine`.
  Future<ProjectPage> list(String territoryId, {String filter = 'near', int page = 1}) async {
    final response = await _client.get(_journey, '', queryParameters: {
      'territoryId': territoryId,
      'filter': filter,
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    return ProjectPage.fromJson(response.data);
  }

  /// GET projects/{id}.
  Future<ProjectDetail> get(String projectId) async {
    final response = await _client.get(_journey, _id(projectId));
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// POST projects — propõe um projeto (só moradores).
  Future<ProjectDetail> create({
    required String territoryId,
    required String title,
    required String goal,
    String area = 'Other',
    List<ProjectStep> steps = const [],
    ProjectLocation? location,
  }) async {
    final response = await _client.post(_journey, '', body: {
      'territoryId': territoryId,
      'title': title.trim(),
      'goal': goal.trim(),
      'area': area,
      'steps': [for (final s in steps) s.toJson()],
      if (location != null) 'location': location.toJson(),
    });
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// PUT projects/{id}/location — onde acontece (organização). Null tira o local.
  Future<ProjectDetail> setLocation(String projectId, ProjectLocation? location) async {
    final path = '${_id(projectId)}/location';
    final response = location == null
        ? await _client.delete(_journey, path)
        : await _client.put(_journey, path, body: location.toJson());
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// Liga ou desliga a página que quem não tem conta pode ler.
  Future<ProjectDetail> setPublic(String projectId, bool isPublic) async {
    final path = '${_id(projectId)}/public-page';
    final response = isPublic ? await _client.put(_journey, path) : await _client.delete(_journey, path);
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  Future<ProjectDetail> join(String projectId) => _send('POST', '${_id(projectId)}/participants/me');

  Future<ProjectDetail> leave(String projectId) => _send('DELETE', '${_id(projectId)}/participants/me');

  Future<ProjectDetail> follow(String projectId) => _send('POST', '${_id(projectId)}/followers/me');

  Future<ProjectDetail> unfollow(String projectId) => _send('DELETE', '${_id(projectId)}/followers/me');

  /// POST projects/{id}/needs — a organização acrescenta uma necessidade.
  Future<ProjectDetail> addNeed(
    String projectId, {
    required String title,
    String kind = 'Material',
    required int requested,
    String? unit,
  }) async {
    final response = await _client.post(_journey, '${_id(projectId)}/needs', body: {
      'title': title.trim(),
      'kind': kind,
      'requested': requested,
      if (unit != null && unit.trim().isNotEmpty) 'unit': unit.trim(),
    });
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// POST projects/{id}/needs/{needId}/commitments — oferece ajuda.
  Future<ProjectCommitment> commit(String projectId, String needId, {required int quantity, String? note}) async {
    final response = await _client.post(_journey, '${_id(projectId)}/needs/${_id(needId)}/commitments', body: {
      'quantity': quantity,
      if (note != null && note.trim().isNotEmpty) 'note': note.trim(),
    });
    _ensure(response.statusCode);
    return _commitment(response.data, response.statusCode);
  }

  /// GET projects/{id}/commitments — todos para a organização; os seus para os demais.
  Future<List<ProjectCommitment>> commitments(String projectId) async {
    final response = await _client.get(_journey, '${_id(projectId)}/commitments');
    _ensure(response.statusCode);
    final data = response.data;
    final items = data is Map ? data['items'] : null;
    if (items is! List) return const [];
    return items
        .whereType<Map>()
        .map((m) => ProjectCommitment.fromJson(Map<String, dynamic>.from(m)))
        .whereType<ProjectCommitment>()
        .toList();
  }

  Future<ProjectCommitment> confirm(String projectId, String commitmentId) => _move(projectId, commitmentId, 'confirm');

  Future<ProjectCommitment> fulfill(String projectId, String commitmentId) => _move(projectId, commitmentId, 'fulfill');

  Future<ProjectCommitment> withdraw(String projectId, String commitmentId) => _move(projectId, commitmentId, 'withdraw');

  Future<ProjectCommitment> _move(String projectId, String commitmentId, String action) async {
    final response = await _client.post(_journey, '${_id(projectId)}/commitments/${_id(commitmentId)}/$action');
    _ensure(response.statusCode);
    return _commitment(response.data, response.statusCode);
  }

  Future<ProjectDetail> _send(String method, String path) async {
    final response = method == 'DELETE' ? await _client.delete(_journey, path) : await _client.post(_journey, path);
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  static String _id(String id) => Uri.encodeComponent(id);

  ProjectDetail _detail(Object? data, int? statusCode) {
    final detail = ProjectDetail.fromJson(data);
    if (detail == null) throw ApiException('Resposta inválida.', statusCode: statusCode);
    return detail;
  }

  ProjectCommitment _commitment(Object? data, int? statusCode) {
    final commitment = data is Map ? ProjectCommitment.fromJson(Map<String, dynamic>.from(data)) : null;
    if (commitment == null) throw ApiException('Resposta inválida.', statusCode: statusCode);
    return commitment;
  }

  void _ensure(int? statusCode) {
    final code = statusCode ?? 0;
    if (code < 200 || code >= 300) {
      throw ApiException('HTTP $code', statusCode: code);
    }
  }
}
