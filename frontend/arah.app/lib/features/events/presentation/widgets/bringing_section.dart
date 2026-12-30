import 'package:flutter/material.dart';

import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';

/// Numa feira de trocas, o que eu vou levar, com o botão para dizer ou mudar.
class BringingSection extends StatelessWidget {
  const BringingSection({super.key, required this.bringing, required this.enabled, required this.onChanged});

  final String? bringing;
  final bool enabled;

  /// Recebe o texto novo; vazio apaga.
  final ValueChanged<String> onChanged;

  Future<void> _edit(BuildContext context) async {
    final text = await showDialog<String>(
      context: context,
      builder: (_) => _BringingDialog(initial: bringing ?? ''),
    );
    if (text != null) onChanged(text);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final said = bringing;
    return ArahCard(
      padding: const EdgeInsets.all(ArahSpace.md),
      child: Row(
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(l10n.eventBringingTitle, style: context.type.label),
                const SizedBox(height: ArahSpace.xxs),
                Text(said ?? l10n.eventBringingEmpty, style: said == null ? context.type.caption : context.type.body),
              ],
            ),
          ),
          const SizedBox(width: ArahSpace.sm),
          ArahButton(
            label: said == null ? l10n.eventBringingAdd : l10n.eventBringingChange,
            kind: ArahButtonKind.secondary,
            size: ArahButtonSize.sm,
            onPressed: enabled ? () => _edit(context) : null,
          ),
        ],
      ),
    );
  }
}

class _BringingDialog extends StatefulWidget {
  const _BringingDialog({required this.initial});

  final String initial;

  @override
  State<_BringingDialog> createState() => _BringingDialogState();
}

class _BringingDialogState extends State<_BringingDialog> {
  late final _text = TextEditingController(text: widget.initial);

  @override
  void dispose() {
    _text.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return AlertDialog(
      title: Text(l10n.eventBringingTitle),
      content: TextField(
        controller: _text,
        autofocus: true,
        // O limite da API.
        maxLength: 200,
        minLines: 1,
        maxLines: 4,
        textCapitalization: TextCapitalization.sentences,
        decoration: InputDecoration(hintText: l10n.eventBringingHint),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: Text(l10n.cancel)),
        FilledButton(onPressed: () => Navigator.pop(context, _text.text.trim()), child: Text(l10n.save)),
      ],
    );
  }
}
