import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/policy_document.dart';
import '../providers/legal_providers.dart';

/// Leitura do documento vigente (termos de uso ou política de privacidade).
/// Abre de Configurações e do aceite; com [document] mostra esse texto sem
/// buscar de novo.
class PolicyScreen extends ConsumerWidget {
  const PolicyScreen({super.key, required this.kind, this.document});

  final PolicyKind kind;
  final PolicyDocument? document;

  static String titleFor(AppLocalizations l10n, PolicyKind kind) =>
      kind == PolicyKind.terms ? l10n.termsOfUse : l10n.privacyPolicy;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final given = document;
    final body = given != null
        ? PolicyBody(document: given)
        : ref.watch(activePolicyProvider(kind)).when(
              loading: () => const Center(child: ArahLoadingIndicator()),
              error: (_, __) => ArahErrorState(
                message: l10n.policyLoadError,
                retryLabel: l10n.tryAgain,
                onRetry: () => ref.invalidate(activePolicyProvider(kind)),
              ),
              data: (doc) => doc == null
                  ? ArahEmptyState(
                      symbol: 'article',
                      title: l10n.policyUnavailable,
                    )
                  : PolicyBody(document: doc),
            );
    return ArahPage(title: titleFor(l10n, kind), body: body);
  }
}

/// Título, versão/vigência e texto do documento, rolável.
class PolicyBody extends StatelessWidget {
  const PolicyBody({super.key, required this.document});

  final PolicyDocument document;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final locale = Localizations.localeOf(context).toLanguageTag();
    final effective = document.effectiveDate;
    final meta = effective == null
        ? document.version
        : l10n.policyVersionLabel(
            document.version,
            DateFormat.yMMMd(locale).format(effective),
          );
    return SelectionArea(
      child: ListView(
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xxl),
        children: [
          if (document.title.isNotEmpty)
            Text(document.title, style: context.type.cardTitle),
          if (meta.isNotEmpty) ...[
            const SizedBox(height: ArahSpace.xs),
            Text(meta, style: context.type.meta),
          ],
          const SizedBox(height: ArahSpace.lg),
          Text(document.content, style: context.type.body),
        ],
      ),
    );
  }
}
