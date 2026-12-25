import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../l10n/app_localizations.dart';
import '../data/demand.dart';
import 'demands_providers.dart';
import 'trades_screen.dart' show TradeCard;

/// No detalhe de uma troca minha: as trocas dos vizinhos que combinam com ela, cada uma com o motivo.
/// É um extra: sem combinação, carregando ou com erro, não ocupa a tela.
class TradeMatchesSection extends ConsumerWidget {
  const TradeMatchesSection({super.key, required this.tradeId});

  final String tradeId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final matches = ref.watch(tradeMatchesProvider(tradeId)).valueOrNull ?? const <TradeMatch>[];
    if (matches.isEmpty) return const SizedBox.shrink();
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahEyebrow(l10n.tradeMatchesTitle),
        for (final match in matches) ...[
          const SizedBox(height: ArahSpace.md),
          Text(_reason(l10n, match.fit), style: context.type.caption),
          const SizedBox(height: ArahSpace.xs),
          TradeCard(trade: match.trade, onTap: () => context.push('/demands/${match.trade.id}')),
        ],
      ],
    );
  }

  String _reason(AppLocalizations l10n, TradeFit fit) => switch (fit) {
        TradeFit.both => l10n.tradeMatchBoth,
        TradeFit.givesWhatIWant => l10n.tradeMatchGives,
        TradeFit.wantsWhatIGive => l10n.tradeMatchWants,
      };
}
