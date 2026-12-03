import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import 'arah_material_symbol.dart';

/// Opção de uma votação (`ElectionsScreen` do UI kit): card plano com o
/// rótulo, a marcação de escolha e, quando há resultado, a barra de
/// porcentagem por trás e o número à direita.
class ArahPollOption extends StatelessWidget {
  const ArahPollOption({
    super.key,
    required this.label,
    this.leading,
    this.subtitle,
    this.selected = false,
    this.onTap,
    this.fraction,
    this.winner = false,
    this.winnerLabel,
  });

  final String label;
  final Widget? leading;
  final String? subtitle;
  final bool selected;

  /// Sem ação, a opção só mostra (votação encerrada, já votou, sem direito).
  final VoidCallback? onTap;

  /// Parte dos votos (0–1). Nulo = resultado ainda não visível.
  final double? fraction;

  /// Opção vencedora de uma votação encerrada.
  final bool winner;

  /// Texto do troféu para leitores de tela (ex.: "vencedora").
  final String? winnerLabel;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final shape = BorderRadius.circular(13);
    final borderColor = winner
        ? ArahColors.canopy
        : selected
            ? ArahColors.canopy.withValues(alpha: 0.4)
            : (isDark ? ArahColors.line : colors.outline);
    final share = fraction?.clamp(0.0, 1.0);
    final percent = share == null ? null : '${(share * 100).round()}%';

    return Semantics(
      button: onTap != null,
      selected: selected,
      inMutuallyExclusiveGroup: onTap != null,
      label: [
        label,
        if (winner && winnerLabel != null) winnerLabel!,
        if (subtitle != null && subtitle!.isNotEmpty) subtitle!,
      ].join(', '),
      value: percent,
      // A ação do InkWell fica de fora com excludeSemantics: repassa aqui
      // para TalkBack/VoiceOver conseguirem escolher a opção.
      onTap: onTap,
      excludeSemantics: true,
      child: Material(
        type: MaterialType.transparency,
        child: InkWell(
          onTap: onTap,
          borderRadius: shape,
          child: Ink(
            decoration: BoxDecoration(
              color: isDark ? ArahColors.card : colors.surfaceContainer,
              borderRadius: shape,
              border: Border.all(color: borderColor),
            ),
            child: ClipRRect(
              borderRadius: shape,
              child: Stack(
                children: [
                  if (share != null)
                    Positioned.fill(
                      child: FractionallySizedBox(
                        alignment: Alignment.centerLeft,
                        widthFactor: share,
                        child: ColoredBox(
                          color: ArahColors.canopy
                              .withValues(alpha: winner ? 0.16 : 0.08),
                        ),
                      ),
                    ),
                  ConstrainedBox(
                    constraints: const BoxConstraints(minHeight: ArahSpace.touch + 12),
                    child: Padding(
                      padding: const EdgeInsets.all(11),
                      child: Row(
                        children: [
                          if (leading != null) ...[leading!, const SizedBox(width: 11)],
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                Row(
                                  children: [
                                    Flexible(
                                      child: Text(
                                        label,
                                        style: context.type.pollOption
                                            .copyWith(color: colors.onSurface),
                                      ),
                                    ),
                                    if (winner) ...[
                                      const SizedBox(width: 6),
                                      const ArahMaterialSymbol('emoji_events',
                                          size: 15, color: ArahColors.canopy, fill: 1),
                                    ],
                                  ],
                                ),
                                if (subtitle != null && subtitle!.isNotEmpty) ...[
                                  const SizedBox(height: 1),
                                  Text(subtitle!, style: context.type.small),
                                ],
                              ],
                            ),
                          ),
                          if (percent != null) ...[
                            const SizedBox(width: ArahSpace.sm),
                            Text(
                              percent,
                              style: context.type.pollPercent.copyWith(
                                color: winner ? ArahColors.canopy : colors.onSurfaceVariant,
                              ),
                            ),
                          ],
                          if (onTap != null) ...[
                            const SizedBox(width: ArahSpace.sm),
                            ArahMaterialSymbol(
                              selected ? 'radio_button_checked' : 'radio_button_unchecked',
                              size: 22,
                              color: selected ? ArahColors.canopy : colors.onSurfaceSubtle,
                              fill: selected ? 1 : 0,
                            ),
                          ],
                        ],
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
