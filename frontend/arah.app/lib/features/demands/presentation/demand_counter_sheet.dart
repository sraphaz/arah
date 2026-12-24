import 'package:flutter/material.dart';

import '../../../core/design_system.dart';
import '../../../l10n/app_localizations.dart';
import '../data/demand.dart';
import 'demand_labels.dart';

/// Abre a contraproposta de uma oferta; devolve o que muda (ou null se a pessoa fechar sem enviar).
/// [withPrice]: só pedidos negociam valor; em ofertas ("ofereço") e trocas, só o "quando".
Future<DemandCounter?> showDemandCounterSheet(BuildContext context, {required DemandOffer offer, required bool withPrice}) {
  return showModalBottomSheet<DemandCounter>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    builder: (_) => DemandCounterSheet(offer: offer, withPrice: withPrice),
  );
}

class DemandCounterSheet extends StatefulWidget {
  const DemandCounterSheet({super.key, required this.offer, required this.withPrice});

  final DemandOffer offer;
  final bool withPrice;

  @override
  State<DemandCounterSheet> createState() => _DemandCounterSheetState();
}

class _DemandCounterSheetState extends State<DemandCounterSheet> {
  final _price = TextEditingController();
  final _availability = TextEditingController();
  String? _priceError;
  String? _availabilityError;

  @override
  void dispose() {
    _price.dispose();
    _availability.dispose();
    super.dispose();
  }

  void _send() {
    // Segundo toque enquanto a folha fecha: não pode fechar também a tela de baixo.
    if (ModalRoute.of(context)?.isCurrent != true) return;
    final l10n = AppLocalizations.of(context)!;
    final validPrice = isValidOptionalAmount(_price.text);
    // Repetir o que já está na oferta não muda nada.
    final cents = parseCents(_price.text);
    final when = _availability.text.trim();
    final counter = DemandCounter(
      priceCents: cents == widget.offer.priceCents ? null : cents,
      availability: when.isEmpty || when == widget.offer.availability ? null : when,
    );
    final nothing = counter.priceCents == null && counter.availability == null;
    setState(() {
      _priceError = validPrice ? null : l10n.demandInvalidAmount;
      _availabilityError = validPrice && nothing ? l10n.demandCounterNothing : null;
    });
    if (validPrice && !nothing) Navigator.of(context).pop(counter);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.demandCounterTitle, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.xs),
          Text(
            widget.withPrice ? l10n.demandCounterHint(widget.offer.offererName) : l10n.demandCounterWhenHint(widget.offer.offererName),
            style: context.type.bodySm,
          ),
          const SizedBox(height: ArahSpace.lg),
          if (widget.withPrice)
            TextField(
              controller: _price,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: InputDecoration(
                labelText: l10n.demandCounterPriceLabel,
                prefixText: 'R\$ ',
                errorText: _priceError,
              ),
            ),
          TextField(
            controller: _availability,
            maxLength: 120,
            decoration: InputDecoration(
              labelText: l10n.demandCounterWhenLabel,
              errorText: _availabilityError,
            ),
          ),
          const SizedBox(height: ArahSpace.lg),
          ArahButton(label: l10n.demandCounterSend, symbol: 'send', expand: true, onPressed: _send),
        ],
      ),
    );
  }
}
