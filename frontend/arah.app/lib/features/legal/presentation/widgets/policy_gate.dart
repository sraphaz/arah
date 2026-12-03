import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/policy_document.dart';
import '../providers/legal_providers.dart';
import '../screens/policy_screen.dart';

/// Antes do app: se houver termos ou política de privacidade a aceitar, mostra
/// o aceite no lugar de [child]. Sem pendência (ou sem rede), segue direto.
class PolicyGate extends ConsumerWidget {
  const PolicyGate({super.key, required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final pending = ref.watch(pendingPoliciesProvider);
    // Ao reconsultar (troca de conta, aceite), mantém o que já está na tela:
    // trocar por um carregando desmontaria o app e perderia o estado dele.
    return pending.when(
      skipLoadingOnReload: true,
      skipLoadingOnRefresh: true,
      loading: () => const ArahScaffold(
        showWatermark: true,
        body: Center(child: ArahLoadingIndicator()),
      ),
      // Servidor respondeu com erro: não entra sem saber o que falta aceitar.
      error: (_, __) => ArahScaffold(
        showWatermark: true,
        body: Center(
          child: ArahErrorState(
            message: AppLocalizations.of(context)!.policyLoadError,
            retryLabel: AppLocalizations.of(context)!.tryAgain,
            onRetry: () => ref.invalidate(pendingPoliciesProvider),
          ),
        ),
      ),
      data: (docs) => docs.isEmpty
          ? child
          : PolicyAcceptanceScreen(
              documents: docs,
              onAccepted: () => ref.invalidate(pendingPoliciesProvider),
            ),
    );
  }
}

/// Aceite dos documentos pendentes: cada um pode ser lido por inteiro, e um
/// botão registra o aceite de todos.
class PolicyAcceptanceScreen extends ConsumerStatefulWidget {
  const PolicyAcceptanceScreen({
    super.key,
    required this.documents,
    required this.onAccepted,
  });

  final List<PolicyDocument> documents;
  final VoidCallback onAccepted;

  @override
  ConsumerState<PolicyAcceptanceScreen> createState() =>
      _PolicyAcceptanceScreenState();
}

class _PolicyAcceptanceScreenState
    extends ConsumerState<PolicyAcceptanceScreen> {
  bool _saving = false;

  Future<void> _acceptAll() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _saving = true);
    try {
      final repo = ref.read(legalRepositoryProvider);
      for (final doc in widget.documents) {
        await repo.accept(doc);
      }
      if (!mounted) return;
      widget.onAccepted();
    } catch (_) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, l10n.policyGateAcceptError);
    }
  }

  void _read(PolicyDocument doc) {
    Navigator.of(context).push(MaterialPageRoute<void>(
      builder: (_) => PolicyScreen(kind: doc.kind, document: doc),
    ));
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahPage(
      title: l10n.policyGateTitle,
      showBack: false,
      body: ListView(
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xxl),
        children: [
          Text(l10n.policyGateIntro, style: context.type.body),
          const SizedBox(height: ArahSpace.lg),
          for (final doc in widget.documents) ...[
            ArahListItem(
              leading: ArahIconTile(
                symbol: doc.kind == PolicyKind.terms ? 'article' : 'shield',
              ),
              title: doc.title.isNotEmpty
                  ? doc.title
                  : PolicyScreen.titleFor(l10n, doc.kind),
              subtitle: doc.version.isEmpty ? null : doc.version,
              trailing: Text(l10n.policyGateRead, style: context.type.action),
              onTap: () => _read(doc),
            ),
            const SizedBox(height: ArahSpace.sm),
          ],
          const SizedBox(height: ArahSpace.lg),
          ArahButton(
            label: l10n.policyGateAccept,
            symbol: 'check',
            expand: true,
            loading: _saving,
            onPressed: _saving ? null : _acceptAll,
          ),
        ],
      ),
    );
  }
}
