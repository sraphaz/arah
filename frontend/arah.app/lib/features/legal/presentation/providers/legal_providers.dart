import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/app_providers.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../data/models/policy_document.dart';
import '../../data/repositories/legal_repository.dart';

final legalRepositoryProvider = Provider<LegalRepository>(
  (ref) => LegalRepository(client: ref.watch(bffClientProvider)),
);

/// Documento vigente (termos ou privacidade) para leitura em Configurações.
final activePolicyProvider =
    FutureProvider.autoDispose.family<PolicyDocument?, PolicyKind>(
  (ref, kind) => ref.watch(legalRepositoryProvider).getActive(kind),
);

/// Documentos que o usuário logado ainda precisa aceitar (termos + privacidade).
///
/// Sem rede (nenhuma resposta do servidor), o app segue e pergunta de novo na
/// próxima abertura. Qualquer resposta de erro do servidor vira erro aqui, e o
/// [PolicyGate] mostra "Tentar de novo" em vez de deixar entrar sem o aceite.
final pendingPoliciesProvider =
    FutureProvider.autoDispose<List<PolicyDocument>>((ref) async {
  // Refaz a consulta só quando a conta muda. O repositório é lido (não
  // observado): o cliente do BFF muda com localização e território, e isso
  // não pode recarregar o aceite nem remontar a tela que ele protege.
  ref.watch(currentUserIdProvider);
  final repo = ref.read(legalRepositoryProvider);
  Future<List<PolicyDocument>> pending(PolicyKind kind) async {
    try {
      return await repo.getPending(kind);
    } on ApiException catch (e) {
      if (e.statusCode == null) return const [];
      rethrow;
    }
  }

  final results = await Future.wait([
    pending(PolicyKind.terms),
    pending(PolicyKind.privacy),
  ]);
  return [...results[0], ...results[1]];
});
