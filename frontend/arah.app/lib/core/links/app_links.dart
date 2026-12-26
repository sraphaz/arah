import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../config/brand_config.dart';

/// Endereço público do app nos links que saem dele. Vem da configuração do build (`APP_SITE_URL`); na
/// web, sem ela, é o próprio endereço aberto. Muda junto com o domínio, sem mexer no código.
String appSiteOrigin() {
  const configured = String.fromEnvironment('APP_SITE_URL');
  if (configured.isNotEmpty) return configured.replaceAll(RegExp(r'/+$'), '');
  if (kIsWeb && Uri.base.scheme.startsWith('http')) return Uri.base.origin;
  return BrandConfig.siteUrl;
}

/// Link que abre o app no território certo e, com [to], no conteúdo compartilhado. Quem ainda não
/// entrou passa pelo login e volta para cá.
String territoryLink(String territoryId, {String? to, String? origin}) =>
    Uri.parse(origin ?? appSiteOrigin()).replace(path: '/join', queryParameters: {
      'territoryId': territoryId,
      if (to != null) 'to': to,
    }).toString();

/// Página de leitura de um projeto que a organização tornou pública: abre sem conta.
String publicProjectLink(String projectId, {String? origin}) =>
    Uri.parse(origin ?? appSiteOrigin()).replace(path: '/p/projects/$projectId').toString();

/// Só caminhos do próprio app: um link de fora não pode levar para outro site nem voltar ao convite.
String? safeAppPath(String? path) {
  final value = path?.trim() ?? '';
  if (!value.startsWith('/') || value.startsWith('//') || value.contains(r'\')) return null;
  final uri = Uri.tryParse(value);
  if (uri == null || uri.hasScheme || uri.hasAuthority) return null;
  const blocked = {'join', 'login', 'onboarding'};
  if (uri.pathSegments.isEmpty || blocked.contains(uri.pathSegments.first)) return null;
  return value;
}

/// Para onde a pessoa ia quando o login (ou a entrada no território) interrompeu. Objeto simples, e não
/// estado do Riverpod, porque é lido e limpo dentro do redirect do roteador.
class PendingLink {
  String? _value;

  void keep(String value) => _value = value;

  bool get isEmpty => _value == null;

  /// Devolve uma vez só.
  String? take() {
    final value = _value;
    _value = null;
    return value;
  }
}

final pendingLinkProvider = Provider<PendingLink>((ref) => PendingLink());
