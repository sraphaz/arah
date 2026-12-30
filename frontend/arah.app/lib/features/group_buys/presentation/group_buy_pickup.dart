import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/group_buy.dart';
import 'group_buys_providers.dart';

/// Limite da API, o mesmo do lugar de retirada de uma entrega.
const groupBuyMaxPickupLength = 160;

/// "Onde e quando retirar", ao abrir a compra ou depois.
class GroupBuyPickupField extends StatelessWidget {
  const GroupBuyPickupField({super.key, required this.controller, this.enabled = true});

  final TextEditingController controller;
  final bool enabled;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return TextField(
      controller: controller,
      enabled: enabled,
      maxLength: groupBuyMaxPickupLength,
      textCapitalization: TextCapitalization.sentences,
      decoration: InputDecoration(labelText: l10n.groupBuyPickupLabel, helperText: l10n.groupBuyPickupHint, helperMaxLines: 2),
    );
  }
}

/// Muda onde e quando retirar (quem organizou).
Future<void> showPickupSheet(BuildContext context, GroupBuy groupBuy) => showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      enableDrag: false,
      builder: (_) => GroupBuyPickupSheet(groupBuy: groupBuy),
    );

class GroupBuyPickupSheet extends ConsumerStatefulWidget {
  const GroupBuyPickupSheet({super.key, required this.groupBuy});

  final GroupBuy groupBuy;

  @override
  ConsumerState<GroupBuyPickupSheet> createState() => _GroupBuyPickupSheetState();
}

class _GroupBuyPickupSheetState extends ConsumerState<GroupBuyPickupSheet> {
  late final _pickup = TextEditingController(text: widget.groupBuy.pickup);
  bool _saving = false;

  @override
  void dispose() {
    _pickup.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _saving = true);
    try {
      await ref.read(groupBuysActionsProvider).setPickup(widget.groupBuy.id, _pickup.text);
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.groupBuyPickupSavedMsg);
      Navigator.of(context).pop();
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.groupBuyActionError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return PopScope(
      canPop: !_saving,
      child: Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: ListView(
          shrinkWrap: true,
          padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
          children: [
            Text(l10n.groupBuyPickupLabel, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.md),
            GroupBuyPickupField(controller: _pickup, enabled: !_saving),
            const SizedBox(height: ArahSpace.md),
            ArahButton(
              label: l10n.groupBuyPickupSave,
              symbol: 'check',
              expand: true,
              loading: _saving,
              onPressed: _saving ? null : _save,
            ),
          ],
        ),
      ),
    );
  }
}
