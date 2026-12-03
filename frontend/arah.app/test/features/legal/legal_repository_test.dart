import 'dart:convert';

import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/features/legal/data/models/policy_document.dart';
import 'package:arah_app/features/legal/data/repositories/legal_repository.dart';
import 'package:arah_app/features/legal/presentation/widgets/account_data_actions.dart';
import 'package:arah_app/features/safety/data/safety_repository.dart';
import 'package:flutter_test/flutter_test.dart';

/// Cliente que grava as chamadas e devolve respostas fixas por caminho.
class _RecordingClient implements BffClient {
  _RecordingClient([this.responses = const {}]);

  final Map<String, Object?> responses;
  final calls = <String>[];
  final bodies = <String, Map<String, dynamic>?>{};

  @override
  Future<BffResponse> get(String journey, String pathAndQuery,
      {String? sessionIdOverride, Map<String, dynamic>? queryParameters}) async {
    calls.add('GET $journey/$pathAndQuery');
    return BffResponse(
        statusCode: 200, data: responses['$journey/$pathAndQuery']);
  }

  @override
  Future<BffResponse> post(String journey, String pathAndQuery,
      {Map<String, dynamic>? body,
      String? sessionIdOverride,
      Map<String, dynamic>? queryParameters}) async {
    calls.add('POST $journey/$pathAndQuery');
    bodies['$journey/$pathAndQuery'] = body;
    return BffResponse(
        statusCode: 200, data: responses['$journey/$pathAndQuery']);
  }

  @override
  Future<BffResponse> delete(String journey, String pathAndQuery,
      {String? sessionIdOverride}) async {
    calls.add('DELETE $journey/$pathAndQuery');
    return BffResponse(statusCode: 200);
  }

  @override
  Future<List<int>> getBytes(String journey, String pathAndQuery,
      {String? sessionIdOverride,
      Map<String, dynamic>? queryParameters}) async {
    calls.add('BYTES $journey/$pathAndQuery');
    return utf8.encode(responses['$journey/$pathAndQuery']! as String);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Map<String, dynamic> _doc(String id, String version, String date) => {
      'id': id,
      'version': version,
      'title': 'Termos $version',
      'content': 'Texto',
      'effectiveDate': date,
      'isActive': true,
    };

void main() {
  group('PolicyDocument', () {
    test('lista ignora itens sem id e põe o mais recente primeiro', () {
      final docs = PolicyDocument.listFromJson(PolicyKind.terms, [
        _doc('a', '1.0', '2025-01-01T00:00:00Z'),
        {'version': 'sem id'},
        _doc('b', '2.0', '2026-06-01T00:00:00Z'),
      ]);
      expect(docs.map((d) => d.id), ['b', 'a']);
      expect(docs.first.kind, PolicyKind.terms);
    });

    test('resposta que não é lista vira lista vazia', () {
      expect(PolicyDocument.listFromJson(PolicyKind.privacy, {}), isEmpty);
    });
  });

  group('LegalRepository', () {
    test('aceite repete o id no corpo, no campo de cada documento', () async {
      final client = _RecordingClient();
      final repo = LegalRepository(client: client);
      await repo.accept(PolicyDocument.fromJson(
          PolicyKind.terms, _doc('t1', '1.0', '2026-01-01T00:00:00Z'))!);
      await repo.accept(PolicyDocument.fromJson(
          PolicyKind.privacy, _doc('p1', '1.0', '2026-01-01T00:00:00Z'))!);

      expect(client.calls, ['POST terms/t1/accept', 'POST privacy/p1/accept']);
      expect(client.bodies['terms/t1/accept'], {'termsId': 't1'});
      expect(client.bodies['privacy/p1/accept'], {'policyId': 'p1'});
    });

    test('vigente pega o documento mais recente', () async {
      final repo = LegalRepository(
        client: _RecordingClient({
          'terms/active': [
            _doc('old', '1.0', '2025-01-01T00:00:00Z'),
            _doc('new', '2.0', '2026-01-01T00:00:00Z'),
          ],
        }),
      );
      final doc = await repo.getActive(PolicyKind.terms);
      expect(doc?.id, 'new');
    });

    test('exportação e exclusão usam a jornada me', () async {
      final client = _RecordingClient({'me/export': '{"posts":[1,2]}'});
      final repo = LegalRepository(client: client);
      expect(await repo.exportMyData(), '{"posts":[1,2]}');
      await repo.deleteAccount();
      expect(client.calls, ['BYTES me/export', 'DELETE me/']);
    });
  });

  test('summarizeExport mostra tamanho e seções com contagem', () {
    final summary = summarizeExport(jsonEncode({
      'user': {'id': 'u1'},
      'posts': [1, 2, 3],
      'exportedAtUtc': '2026-12-03T00:00:00Z',
    }));
    expect(summary.size, endsWith(' B'));
    expect(summary.sections, ['user', 'posts (3)']);
    expect(summarizeExport('não é json').sections, isEmpty);
  });

  group('SafetyRepository', () {
    test('denúncia envia o código do motivo e detalhes aparados', () async {
      final client = _RecordingClient({
        'reports/posts/p1': {'isDuplicate': true},
      });
      final repo = SafetyRepository(client: client);
      final outcome = await repo.reportPost('p1',
          reason: ReportReason.harassment, details: '  ofendeu a vizinha  ');
      expect(outcome, ReportOutcome.alreadyReported);
      expect(client.bodies['reports/posts/p1'],
          {'reason': 'HARASSMENT', 'details': 'ofendeu a vizinha'});

      final created =
          await repo.reportUser('u9', reason: ReportReason.spam, details: ' ');
      expect(created, ReportOutcome.created);
      expect(client.bodies['reports/users/u9'], {'reason': 'SPAM'});
    });

    test('bloquear e desbloquear usam a jornada blocks', () async {
      final client = _RecordingClient();
      final repo = SafetyRepository(client: client);
      await repo.blockUser('u9');
      await repo.unblockUser('u9');
      expect(client.calls, ['POST blocks/users/u9', 'DELETE blocks/users/u9']);
    });
  });
}
