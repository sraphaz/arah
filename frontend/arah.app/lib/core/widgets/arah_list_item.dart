import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import '../theme/handoff_paint.dart';
import 'arah_card.dart';
import 'arah_material_symbol.dart';
import 'arah_tone.dart';

/// Quadrado 42×42 com o ícone preenchido sobre o fundo "dim" do tom, como nas
/// notificações e listas do UI kit.
class ArahIconTile extends StatelessWidget {
  const ArahIconTile({
    super.key,
    required this.symbol,
    this.tone = ArahTone.canopy,
    this.size = 42,
  });

  final String symbol;
  final ArahTone tone;
  final double size;

  @override
  Widget build(BuildContext context) {
    return SizedBox.square(
      dimension: size,
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: tone.dim,
          borderRadius: BorderRadius.circular(ArahRadius.icon),
        ),
        child: Center(
          child: ArahMaterialSymbol(
            symbol,
            size: size / 2,
            color: tone.color,
            fill: 1,
          ),
        ),
      ),
    );
  }
}

/// Linha de lista em card (notificações, conversas, votações, alertas):
/// ícone ou avatar, título em Sora, texto de apoio, metadado e ação.
class ArahListItem extends StatelessWidget {
  const ArahListItem({
    super.key,
    required this.title,
    this.leading,
    this.subtitle,
    this.meta,
    this.trailing,
    this.onTap,
    this.unread = false,
    this.tone,
  });

  final String title;
  final Widget? leading;
  final String? subtitle;
  final String? meta;
  final Widget? trailing;
  final VoidCallback? onTap;

  /// Não lido: card com borda verde, título forte e ponto verde.
  final bool unread;

  /// Superfície do card; padrão: `highlight` se não lido, senão `base`.
  final ArahCardTone? tone;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final titleStyle = context.type.displaySm
        .withWeight(unread || tone != ArahCardTone.outline
            ? FontWeight.w600
            : FontWeight.w500)
        .copyWith(color: colors.onSurface);
    return Semantics(
      container: true,
      button: onTap != null,
      child: ArahCard(
        tone: tone ?? (unread ? ArahCardTone.highlight : ArahCardTone.base),
        padding: const EdgeInsets.all(14),
        onTap: onTap,
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (leading != null) ...[leading!, const SizedBox(width: 13)],
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(title, style: titleStyle),
                  if (subtitle != null && subtitle!.isNotEmpty) ...[
                    const SizedBox(height: 3),
                    Text(subtitle!, style: context.type.bodySm),
                  ],
                  if (meta != null && meta!.isNotEmpty) ...[
                    const SizedBox(height: 6),
                    Text(meta!, style: context.type.caption),
                  ],
                ],
              ),
            ),
            if (trailing != null) ...[const SizedBox(width: 8), trailing!],
            if (unread && trailing == null)
              const Padding(
                padding: EdgeInsets.only(top: 4, left: 8),
                child: SizedBox.square(
                  dimension: 8,
                  child: DecoratedBox(
                    decoration: BoxDecoration(
                      color: ArahColors.canopy,
                      shape: BoxShape.circle,
                    ),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

/// Seta discreta para linhas que abrem outra tela.
class ArahChevron extends StatelessWidget {
  const ArahChevron({super.key});

  @override
  Widget build(BuildContext context) =>
      ArahMaterialSymbol('chevron_right',
          size: 20, color: context.appColors.onSurfaceSubtle);
}
