import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import '../theme/handoff_paint.dart';
import 'arah_material_symbol.dart';

/// Texto pequeno em maiúsculas acima de títulos (`Eyebrow` do UI kit).
class ArahEyebrow extends StatelessWidget {
  const ArahEyebrow(this.text, {super.key, this.color});

  final String text;
  final Color? color;

  @override
  Widget build(BuildContext context) => Text(
        text.toUpperCase(),
        style: color == null ? context.type.eyebrow : context.type.eyebrow.copyWith(color: color),
      );
}

/// Título de seção com ação opcional à direita ("Ver tudo").
class ArahSectionHeader extends StatelessWidget {
  const ArahSectionHeader({
    super.key,
    required this.title,
    this.eyebrow,
    this.actionLabel,
    this.onAction,
  });

  final String title;
  final String? eyebrow;
  final String? actionLabel;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return Padding(
      padding: const EdgeInsets.only(bottom: ArahSpace.md),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.end,
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (eyebrow != null) ...[
                  ArahEyebrow(eyebrow!),
                  const SizedBox(height: 6),
                ],
                Semantics(
                  header: true,
                  child: Text(
                    title,
                    style: context.type.displayMd.copyWith(color: colors.onSurface),
                  ),
                ),
              ],
            ),
          ),
          if (actionLabel != null && onAction != null)
            TextButton(onPressed: onAction, child: Text(actionLabel!)),
        ],
      ),
    );
  }
}

/// Campo de formulário com rótulo e dica (`JField` do UI kit). O campo em si
/// é um `TextField` comum: o visual vem do tema.
class ArahField extends StatelessWidget {
  const ArahField({
    super.key,
    required this.child,
    this.label,
    this.hint,
  });

  final Widget child;
  final String? label;
  final String? hint;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 18),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (label != null) ...[
            Text(label!, style: context.type.label),
            const SizedBox(height: 9),
          ],
          child,
          if (hint != null) ...[
            const SizedBox(height: 7),
            Text(hint!, style: context.type.caption),
          ],
        ],
      ),
    );
  }
}

/// Linha de contexto sob o cabeçalho ("Acontecendo em **Camburi**"): texto
/// secundário com um trecho em verde.
class ArahContextLine extends StatelessWidget {
  const ArahContextLine({
    super.key,
    required this.text,
    this.highlight,
    this.suffix,
  });

  final String text;
  final String? highlight;
  final String? suffix;

  @override
  Widget build(BuildContext context) {
    final base =
        context.type.body.copyWith(color: context.appColors.onSurfaceVariant);
    return Text.rich(
      TextSpan(
        style: base,
        children: [
          TextSpan(text: text),
          if (highlight != null)
            TextSpan(
              text: highlight,
              style: base
                  .withWeight(FontWeight.w600)
                  .copyWith(color: context.appColors.primary),
            ),
          if (suffix != null) TextSpan(text: suffix),
        ],
      ),
    );
  }
}

/// Metadados com ícone pequeno, lado a lado (hora, lugar, pessoas).
class ArahMetaRow extends StatelessWidget {
  const ArahMetaRow({super.key, required this.items});

  /// Pares (ícone Material Symbols, texto). Itens com texto vazio são omitidos.
  final List<(String, String)> items;

  @override
  Widget build(BuildContext context) {
    return Wrap(
      spacing: 10,
      runSpacing: 4,
      children: [
        for (final (symbol, text) in items)
          if (text.isNotEmpty)
            Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                ArahMaterialSymbol(symbol,
                    size: 14, color: context.appColors.onSurfaceSubtle),
                const SizedBox(width: 4),
                Flexible(child: Text(text, style: context.type.meta)),
              ],
            ),
      ],
    );
  }
}

/// Bloco de data dos cards de evento: dia grande e mês abreviado sobre o
/// fundo verde "dim".
class ArahDateBadge extends StatelessWidget {
  const ArahDateBadge({super.key, required this.day, required this.month});

  final String day;
  final String month;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 52,
      padding: const EdgeInsets.symmetric(vertical: 8),
      decoration: BoxDecoration(
        color: ArahColors.canopyDim,
        borderRadius: BorderRadius.circular(13),
      ),
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          Text(day, style: context.type.numeral),
          const SizedBox(height: 3),
          Text(
            month.toUpperCase(),
            style: context.type.tag
                .copyWith(color: context.appColors.primary, letterSpacing: 1),
          ),
        ],
      ),
    );
  }
}
