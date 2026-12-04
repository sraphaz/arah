import '../../../../core/network/bff_client.dart';
import '../models/person_profile.dart';

/// Perfil público de outra pessoa, pela jornada `people` do BFF.
class PersonProfileRepository {
  PersonProfileRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// GET people/{id}/profile. A API responde 403 quando o perfil é privado
  /// para quem está vendo, e 404 quando a pessoa não existe.
  Future<PersonProfile> getProfile(String userId) async {
    final response =
        await _client.get('people', '${Uri.encodeComponent(userId)}/profile');
    final profile = PersonProfile.fromJson(response.data);
    if (profile == null) {
      throw StateError('Perfil inválido');
    }
    return profile;
  }

  /// GET people/{id}/profile/stats. Sem números, devolve zeros.
  Future<PersonStats> getStats(String userId) async {
    final response = await _client.get(
        'people', '${Uri.encodeComponent(userId)}/profile/stats');
    return PersonStats.fromJson(response.data);
  }
}
