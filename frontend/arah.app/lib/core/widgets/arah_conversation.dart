import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import '../theme/handoff_paint.dart';
import 'arah_card.dart';
import 'arah_list_item.dart';
import 'arah_material_symbol.dart';
import 'arah_tap_target.dart';
import 'arah_tiles.dart';
import 'arah_tone.dart';

/// Campo de escrita das conversas (comentários e chat): campo arredondado e
/// botão redondo de enviar com o gradiente verde, como no UI kit.
class ArahComposer extends StatelessWidget {
  const ArahComposer({
    super.key,
    required this.controller,
    required this.hint,
    required this.onSend,
    required this.sendLabel,
    this.sending = false,
    this.leading,
  });

  final TextEditingController controller;
  final String hint;
  final VoidCallback onSend;

  /// Rótulo do botão de enviar para leitores de tela.
  final String sendLabel;
  final bool sending;

  /// Ação antes do campo (ex.: "+" de anexo no chat).
  final Widget? leading;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final pill = BorderRadius.circular(ArahRadius.pill);
    OutlineInputBorder border(Color color) => OutlineInputBorder(
          borderRadius: pill,
          borderSide: BorderSide(color: color),
        );
    return DecoratedBox(
      decoration: BoxDecoration(
        color: isDark ? ArahColors.surface : colors.surface,
        border: Border(
          top: BorderSide(color: isDark ? ArahColors.line : colors.outline),
        ),
      ),
      child: SafeArea(
        top: false,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(
              ArahSpace.page, ArahSpace.sm, ArahSpace.page, ArahSpace.sm),
          child: Row(
            children: [
              if (leading != null) ...[leading!, const SizedBox(width: 6)],
              Expanded(
                child: TextField(
                  controller: controller,
                  minLines: 1,
                  maxLines: 4,
                  textInputAction: TextInputAction.send,
                  onSubmitted: (_) => onSend(),
                  style: context.type.body.copyWith(color: colors.onSurface),
                  decoration: InputDecoration(
                    hintText: hint,
                    hintStyle: context.type.body.copyWith(
                        color: isDark ? ArahColors.fg3 : colors.onSurfaceSubtle),
                    isDense: true,
                    filled: true,
                    fillColor: isDark ? ArahColors.card : colors.surfaceContainer,
                    contentPadding: const EdgeInsets.symmetric(
                        horizontal: ArahSpace.lg, vertical: 12),
                    border: border(isDark ? ArahColors.line : colors.outline),
                    enabledBorder:
                        border(isDark ? ArahColors.line : colors.outline),
                    focusedBorder: border(ArahColors.canopyLine),
                  ),
                ),
              ),
              const SizedBox(width: ArahSpace.sm),
              _SendButton(
                label: sendLabel,
                sending: sending,
                onPressed: sending ? null : onSend,
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _SendButton extends StatelessWidget {
  const _SendButton({
    required this.label,
    required this.sending,
    required this.onPressed,
  });

  final String label;
  final bool sending;
  final VoidCallback? onPressed;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      button: true,
      label: label,
      excludeSemantics: true,
      child: Material(
        type: MaterialType.transparency,
        child: InkWell(
          onTap: onPressed,
          customBorder: const CircleBorder(),
          child: Ink(
            width: ArahSpace.touch,
            height: ArahSpace.touch,
            decoration: const BoxDecoration(
              shape: BoxShape.circle,
              gradient: ArahGradients.green,
            ),
            child: Center(
              child: sending
                  ? const SizedBox.square(
                      dimension: 18,
                      child: CircularProgressIndicator(
                        strokeWidth: 2,
                        color: ArahColors.onAccent,
                      ),
                    )
                  : const ArahMaterialSymbol('arrow_upward',
                      size: 22, color: ArahColors.onAccent),
            ),
          ),
        ),
      ),
    );
  }
}

/// Comentário de um post: avatar 34, nome em Sora, hora e texto.
class ArahCommentRow extends StatelessWidget {
  const ArahCommentRow({
    super.key,
    required this.name,
    required this.body,
    this.time,
    this.avatarUrl,
    this.avatarColor = ArahColors.canopyDeep,
    this.onMore,
    this.moreTooltip,
    this.onAuthorTap,
    this.authorTapLabel,
  });

  final String name;
  final String body;

  /// Toque no avatar ou no nome (abre o perfil de quem comentou).
  final VoidCallback? onAuthorTap;

  /// Rótulo do avatar tocável para leitores de tela.
  final String? authorTapLabel;
  final String? time;
  final String? avatarUrl;
  final Color avatarColor;

  /// Ações do comentário (denunciar, bloquear…): mostra "⋯" ao fim do nome.
  final VoidCallback? onMore;
  final String? moreTooltip;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return Semantics(
      container: true,
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // O avatar leva a área de toque (44px, o espaço até o texto incluso);
          // o nome repete a ação para o dedo, sem novo ponto de foco.
          if (onAuthorTap == null) ...[
            ArahAvatar(
                name: name, size: 34, color: avatarColor, imageUrl: avatarUrl),
            const SizedBox(width: 11),
          ] else
            ArahTapTarget(
              onTap: onAuthorTap,
              semanticLabel: authorTapLabel,
              alignment: Alignment.topLeft,
              child: Padding(
                padding: const EdgeInsets.only(right: 11),
                child: ArahAvatar(
                    name: name, size: 34, color: avatarColor, imageUrl: avatarUrl),
              ),
            ),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  crossAxisAlignment: CrossAxisAlignment.baseline,
                  textBaseline: TextBaseline.alphabetic,
                  children: [
                    Flexible(
                      child: ArahTapTarget(
                        onTap: onAuthorTap,
                        focusable: false,
                        minWidth: 0,
                        minHeight: 0,
                        child: Text(
                          name,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: context.type.commentName
                              .copyWith(color: colors.onSurface),
                        ),
                      ),
                    ),
                    if (time != null && time!.isNotEmpty) ...[
                      const SizedBox(width: 7),
                      Text(time!, style: context.type.caption),
                    ],
                  ],
                ),
                const SizedBox(height: 3),
                Text(body,
                    style: context.type.body.copyWith(color: colors.onSurface)),
              ],
            ),
          ),
          if (onMore != null)
            IconButton(
              visualDensity: VisualDensity.compact,
              iconSize: 18,
              tooltip: moreTooltip,
              onPressed: onMore,
              icon: Icon(Icons.more_horiz, color: colors.onSurfaceSubtle),
            ),
        ],
      ),
    );
  }
}

/// Balão de mensagem do chat. As minhas usam o gradiente verde e o canto de
/// baixo à direita mais fechado; as dos outros, o gradiente do card.
class ArahMessageBubble extends StatelessWidget {
  const ArahMessageBubble({
    super.key,
    required this.text,
    required this.mine,
    this.time,
    this.media,
  });

  final String text;
  final bool mine;
  final String? time;

  /// Foto da mensagem, acima do texto (a moldura arredondada é de quem chama).
  final Widget? media;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final isDark = Theme.of(context).brightness == Brightness.dark;
    const big = Radius.circular(ArahRadius.tile);
    const small = Radius.circular(ArahSpace.xs);
    final fg = mine ? ArahColors.onAccent : colors.onSurface;
    return Align(
      alignment: mine ? Alignment.centerRight : Alignment.centerLeft,
      child: ConstrainedBox(
        constraints: BoxConstraints(
            maxWidth: MediaQuery.sizeOf(context).width * 0.78),
        child: Container(
          margin: const EdgeInsets.only(bottom: ArahSpace.sm),
          padding: const EdgeInsets.fromLTRB(14, 10, 14, 8),
          decoration: BoxDecoration(
            gradient: mine
                ? ArahGradients.green
                : (isDark ? ArahGradients.card : null),
            color: mine || isDark ? null : colors.surfaceContainer,
            border: mine
                ? null
                : Border.all(color: isDark ? ArahColors.line : colors.outline),
            borderRadius: BorderRadius.only(
              topLeft: big,
              topRight: big,
              bottomLeft: mine ? big : small,
              bottomRight: mine ? small : big,
            ),
          ),
          child: Column(
            crossAxisAlignment:
                mine ? CrossAxisAlignment.end : CrossAxisAlignment.start,
            children: [
              if (media != null) ...[
                media!,
                if (text.isNotEmpty) const SizedBox(height: ArahSpace.xs),
              ],
              if (text.isNotEmpty) Text(text, style: context.type.bubble.copyWith(color: fg)),
              if (time != null && time!.isNotEmpty) ...[
                const SizedBox(height: 3),
                Text(
                  time!,
                  style: context.type.caption.copyWith(
                    color: mine ? ArahColors.onAccent.withValues(alpha: 0.65) : null,
                  ),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

/// Grupo de configurações: rótulo em maiúsculas e um card com as linhas
/// separadas por um fio, como na tela de Configurações do UI kit.
class ArahSettingsGroup extends StatelessWidget {
  const ArahSettingsGroup({
    super.key,
    required this.title,
    required this.children,
  });

  final String title;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final rows = <Widget>[];
    for (var i = 0; i < children.length; i++) {
      if (i > 0) {
        rows.add(Divider(
          height: 1,
          thickness: 1,
          indent: 62,
          color: isDark ? ArahColors.line : colors.outline,
        ));
      }
      rows.add(children[i]);
    }
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Padding(
          padding: const EdgeInsets.only(left: 4, bottom: ArahSpace.sm),
          child: Text(title.toUpperCase(), style: context.type.eyebrow),
        ),
        ArahCard(
          padding: EdgeInsets.zero,
          child: Column(children: rows),
        ),
      ],
    );
  }
}

/// Linha de configuração: ícone em quadrado, rótulo, detalhe e seta.
class ArahSettingsRow extends StatelessWidget {
  const ArahSettingsRow({
    super.key,
    required this.symbol,
    required this.label,
    this.detail,
    this.onTap,
    this.trailing,
    this.tone = ArahTone.canopy,
  });

  final String symbol;
  final String label;
  final String? detail;
  final VoidCallback? onTap;

  /// Substitui a seta (ex.: um switch).
  final Widget? trailing;
  final ArahTone tone;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return Semantics(
      button: onTap != null,
      child: InkWell(
        onTap: onTap,
        child: ConstrainedBox(
          constraints: const BoxConstraints(minHeight: 56),
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
            child: Row(
              children: [
                ArahIconTile(symbol: symbol, tone: tone, size: 34),
                const SizedBox(width: 14),
                // Rótulo em cima e detalhe embaixo: lado a lado, com um interruptor à direita, o rótulo
                // ficava estreito e quebrava no meio da palavra ("Inteligên/cia").
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Text(
                        label,
                        style: context.type.itemTitle
                            .withWeight(FontWeight.w500)
                            .copyWith(color: colors.onSurface),
                      ),
                      if (detail != null && detail!.isNotEmpty) ...[
                        const SizedBox(height: 2),
                        Text(
                          detail!,
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                          style: context.type.small,
                        ),
                      ],
                    ],
                  ),
                ),
                const SizedBox(width: ArahSpace.sm),
                trailing ?? (onTap != null ? const ArahChevron() : const SizedBox()),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
