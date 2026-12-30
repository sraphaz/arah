import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../demands/presentation/create_demand_sheet.dart';

/// Ação central "Criar" (redesign B, ADR-026): a pessoa diz o que quer fazer
/// antes de cair num formulário. As três intenções principais vêm primeiro;
/// organizar e trocar ficam num segundo nível (revelação progressiva).
///
/// Cada opção abre direto o formulário dela (oferta, pedido, troca, evento,
/// projeto, proposta, produto); sem território escolhido, cai na lista da
/// jornada, que pede o território. [onShare] abre o compositor da própria aba.
Future<void> showCreateIntentSheet(
  BuildContext context, {
  required VoidCallback onShare,
  String? territoryId,
}) {
  return showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    showDragHandle: true,
    builder: (sheetContext) => CreateIntentSheet(
      territoryId: territoryId,
      onSelect: (intent) {
        Navigator.of(sheetContext).pop();
        _open(context, intent, onShare: onShare, territoryId: territoryId);
      },
    ),
  );
}

/// Intenções da folha "Criar".
enum CreateIntent { share, offer, ask, event, project, proposal, trade, sell, warn, groupBuy }

void _open(
  BuildContext context,
  CreateIntent intent, {
  required VoidCallback onShare,
  String? territoryId,
}) {
  final tid = territoryId ?? '';
  switch (intent) {
    case CreateIntent.share:
      onShare();
    case CreateIntent.offer:
    case CreateIntent.ask:
      if (tid.isEmpty) {
        context.push('/demands');
      } else {
        _openDemandForm(context, tid, direction: intent == CreateIntent.offer ? 'Offer' : 'Need');
      }
    case CreateIntent.event:
      if (tid.isEmpty) {
        context.push('/events');
      } else {
        context.push('/events/new?territoryId=$tid');
      }
    case CreateIntent.project:
      context.push('/projects?create=1');
    case CreateIntent.proposal:
      context.push('/governance/new');
    case CreateIntent.trade:
      if (tid.isEmpty) {
        context.push('/trades');
      } else {
        _openDemandForm(context, tid, trade: true);
      }
    case CreateIntent.warn:
      context.push('/alerts?create=1');
    case CreateIntent.groupBuy:
      context.push('/group-buys?create=1');
    case CreateIntent.sell:
      context.push('/add-product-journey');
  }
}

/// Formulário de pedido, oferta ou troca direto da folha "Criar"; publicado,
/// abre o que acabou de ser criado.
Future<void> _openDemandForm(BuildContext context, String territoryId, {String? direction, bool trade = false}) async {
  final created = await showCreateDemandSheet(
    context,
    territoryId: territoryId,
    trade: trade,
    initialDirection: direction,
  );
  if (created != null && context.mounted) {
    context.push('/demands/${created.demand.id}');
  }
}

class CreateIntentSheet extends StatelessWidget {
  const CreateIntentSheet({super.key, required this.onSelect, this.territoryId});

  final ValueChanged<CreateIntent> onSelect;
  final String? territoryId;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final primary = <(CreateIntent, String, String, String, ArahTone)>[
      (CreateIntent.share, 'photo_camera', l10n.createShareTitle, l10n.createShareHint, ArahTone.canopy),
      (CreateIntent.offer, 'redeem', l10n.createOfferTitle, l10n.createOfferHint, ArahTone.alert),
      (CreateIntent.ask, 'volunteer_activism', l10n.createAskTitle, l10n.createAskHint, ArahTone.water),
    ];
    final organize = <(CreateIntent, String, String)>[
      (CreateIntent.event, 'event', l10n.createIntentEvent),
      (CreateIntent.project, 'forest', l10n.createProject),
      (CreateIntent.proposal, 'how_to_vote', l10n.createProposal),
    ];
    final trade = <(CreateIntent, String, String)>[
      (CreateIntent.trade, 'handshake', l10n.createTrade),
      (CreateIntent.sell, 'storefront', l10n.createSell),
      (CreateIntent.groupBuy, 'groups', l10n.createGroupBuy),
    ];
    final warn = <(CreateIntent, String, String)>[
      (CreateIntent.warn, 'warning', l10n.createWarnDanger),
    ];

    Widget group(String title, List<(CreateIntent, String, String)> items) {
      return Padding(
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, 0),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(title, style: context.type.meta),
            const SizedBox(height: ArahSpace.sm),
            Wrap(
              spacing: ArahSpace.sm,
              runSpacing: ArahSpace.sm,
              children: [
                for (final (intent, symbol, label) in items)
                  ArahChip(
                    key: ValueKey('create-intent-${intent.name}'),
                    label: label,
                    symbol: symbol,
                    onTap: () => onSelect(intent),
                  ),
              ],
            ),
          ],
        ),
      );
    }

    return SafeArea(
      top: false,
      child: SingleChildScrollView(
        padding: const EdgeInsets.only(bottom: ArahSpace.xl),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          mainAxisSize: MainAxisSize.min,
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, ArahSpace.md),
              child: Semantics(
                header: true,
                child: Text(l10n.createSheetTitle, style: context.type.section),
              ),
            ),
            for (final (intent, symbol, title, hint, tone) in primary)
              Padding(
                padding: const EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, ArahSpace.sm),
                child: ArahListItem(
                  key: ValueKey('create-intent-${intent.name}'),
                  leading: ArahIconTile(symbol: symbol, tone: tone),
                  title: title,
                  subtitle: hint,
                  trailing: const ArahChevron(),
                  onTap: () => onSelect(intent),
                ),
              ),
            group(l10n.createGroupOrganize, organize),
            group(l10n.createGroupTrade, trade),
            group(l10n.createGroupWarn, warn),
          ],
        ),
      ),
    );
  }
}
