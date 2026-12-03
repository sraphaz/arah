import 'dart:convert';

import '../../../../core/network/bff_client.dart';
import '../models/policy_document.dart';

/// Termos, privacidade e direitos do titular (LGPD) pelas jornadas do BFF:
/// `terms`, `privacy` e `me` (export / exclusão de conta).
class LegalRepository {
  LegalRepository({required this.client});

  final BffClient client;

  /// GET {terms|privacy}/active — documento vigente mais recente.
  Future<PolicyDocument?> getActive(PolicyKind kind) async {
    final response = await client.get(kind.journey, 'active');
    final docs = PolicyDocument.listFromJson(kind, response.data);
    return docs.isEmpty ? null : docs.first;
  }

  /// GET {terms|privacy}/pending — o que o usuário ainda não aceitou (exigido
  /// pelo papel dele + a versão vigente que vale para todos). O BFF nunca
  /// serve esse path do cache.
  Future<List<PolicyDocument>> getPending(PolicyKind kind) async {
    final response = await client.get(kind.journey, 'pending');
    return PolicyDocument.listFromJson(kind, response.data);
  }

  /// POST {terms|privacy}/{id}/accept. Aceitar de novo a mesma versão é
  /// idempotente na API.
  Future<void> accept(PolicyDocument doc) async {
    await client.post(
      doc.kind.journey,
      '${Uri.encodeComponent(doc.id)}/accept',
      body: {doc.kind.acceptIdField: doc.id},
    );
  }

  /// GET me/export — JSON com todos os dados do usuário (LGPD, art. 18).
  Future<String> exportMyData() async {
    final bytes = await client.getBytes('me', 'export');
    // Estrito: uma exportação corrompida falha (FormatException) em vez de
    // virar uma cópia "completa" com caracteres trocados.
    return utf8.decode(bytes);
  }

  /// DELETE me — exclui a conta (anonimiza os dados pessoais na API).
  Future<void> deleteAccount() async {
    await client.delete('me', '');
  }
}
