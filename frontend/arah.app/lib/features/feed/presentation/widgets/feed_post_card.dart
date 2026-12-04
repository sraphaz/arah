import 'package:cached_network_image/cached_network_image.dart';
import 'package:flutter/material.dart';

import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/theme/handoff_paint.dart';
import '../../../../core/widgets/arah_material_symbol.dart';
import '../../../../core/widgets/arah_role_badge.dart';
import '../../../../core/widgets/arah_tap_target.dart';
import '../../../../l10n/app_localizations.dart';

enum FeedPostType {
  general,
  alert,
  event,
  tip,
}

/// (44 - 19) / 2: o que a linha de ações cresce acima e abaixo do ícone.
const double _actionSlack = 12.5;

const double _pinnedLineBox = 15.5;
const double _pinnedLabelTop = 0.5;

class FeedPostCard extends StatelessWidget {
  const FeedPostCard({
    super.key,
    required this.title,
    required this.authorName,
    this.content,
    this.authorInitial,
    this.authorHandle,
    this.authorRole,
    this.authorAvatarUrl,
    this.authorAvatarColor,
    this.timeLabel,
    this.type = FeedPostType.general,
    this.visibilityLabel,
    this.likeCount = 0,
    this.commentCount = 0,
    this.shareCount = 0,
    this.isLiked = false,
    this.isShared = false,
    this.isSaved = false,
    this.mediaUrls = const [],
    this.isPinned = false,
    this.onMorePressed,
    this.onLikePressed,
    this.onCommentPressed,
    this.onSharePressed,
    this.onSavePressed,
    this.onTap,
    this.onAuthorTap,
  });

  final String title;
  final String authorName;
  final String? content;
  final String? authorInitial;
  final String? authorHandle;
  final String? authorRole;
  final String? authorAvatarUrl;

  /// Cor do avatar de iniciais (`post.avatar` no handoff). Sem ela, a cor
  /// vem do nome, para cada autor manter sempre a mesma.
  final Color? authorAvatarColor;
  final String? timeLabel;
  final FeedPostType type;
  final String? visibilityLabel;
  final int likeCount;
  final int commentCount;
  final int shareCount;
  final bool isLiked;
  final bool isShared;

  /// Post guardado em "Salvos" (marcador preenchido).
  final bool isSaved;
  final List<String> mediaUrls;
  final bool isPinned;
  final VoidCallback? onMorePressed;
  final VoidCallback? onLikePressed;
  final VoidCallback? onCommentPressed;
  final VoidCallback? onSharePressed;
  final VoidCallback? onSavePressed;
  final VoidCallback? onTap;

  /// Toque no avatar ou no nome de quem postou (abre o perfil).
  final VoidCallback? onAuthorTap;

  static Color _colorForType(FeedPostType type) {
    switch (type) {
      case FeedPostType.alert:
        return AppDesignTokens.feedTypeAlert;
      case FeedPostType.event:
        return AppDesignTokens.feedTypeEvent;
      case FeedPostType.tip:
        return AppDesignTokens.feedTypeTip;
      case FeedPostType.general:
        return AppDesignTokens.primary;
    }
  }

  static FeedPostType typeFromString(String? value) {
    if (value == null) return FeedPostType.general;
    switch (value.toLowerCase()) {
      case 'alert':
        return FeedPostType.alert;
      case 'event':
        return FeedPostType.event;
      case 'tip':
        return FeedPostType.tip;
      default:
        return FeedPostType.general;
    }
  }

  @override
  Widget build(BuildContext context) {
    final isAlert = type == FeedPostType.alert;
    final accent = isAlert ? AppDesignTokens.warning : _colorForType(type);
    final isResidentAuthor = authorRole != null &&
        ArahRoleBadge.kindFrom(authorRole!) == ArahRoleKind.resident;
    const fg3 = AppDesignTokens.onSurfaceSubtle;
    final meta = ArahType.meta;
    final dot = Opacity(opacity: 0.5, child: Text('·', style: meta));

    // Handoff: PostCard (screens1.jsx) — Card glow, padding 16.
    // O toque no card inteiro abre o post; o InkWell também agrupa o texto do
    // card num nó de semântica (leitores de tela e testes e2e usam isso).
    final l10n = AppLocalizations.of(context)!;
    return HandoffCard(
      glow: true,
      onTap: onTap,
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 16 - _actionSlack),
      borderColor: isPinned ? ArahColors.pinnedBorder : ArahColors.line,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (isPinned) ...[
            // No handoff o selo é inline-flex dentro de um bloco: a caixa é a
            // linha da fonte do sistema. Valores medidos no Chromium do CI
            // (Linux): 15.5px, rótulo 0.5px abaixo do topo. No Windows são
            // 17.5px e 2.5px.
            SizedBox(
              height: _pinnedLineBox,
              child: Padding(
                padding: const EdgeInsets.only(top: _pinnedLabelTop),
                child: Row(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const ArahMaterialSymbol('push_pin',
                        size: 14, fill: 1, color: AppDesignTokens.warning),
                    const SizedBox(width: 5),
                    Text(
                      AppLocalizations.of(context)!.feedPinnedByCouncil,
                      style: ArahType.pill.copyWith(color: AppDesignTokens.warning),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 11),
          ],
          Row(
            children: [
              // Avatar e nome formam um só alvo (abre o perfil): mesmo desenho,
              // foco de teclado e área de toque de 44px.
              Expanded(
                child: ArahTapTarget(
                  onTap: onAuthorTap,
                  semanticLabel: onAuthorTap == null
                      ? null
                      : AppLocalizations.of(context)!.viewProfileOf(authorName),
                  child: Row(
                    children: [
                      _FeedAvatar(
                        name: authorInitial ?? authorName,
                        avatarUrl: authorAvatarUrl,
                        color: authorAvatarColor ?? _FeedAvatar.colorFor(authorName),
                        resident: isResidentAuthor,
                      ),
                      const SizedBox(width: 11),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            _AuthorLine(name: authorName, role: authorRole),
                            const SizedBox(height: 1),
                            Wrap(
                              spacing: 6,
                              crossAxisAlignment: WrapCrossAlignment.center,
                              children: [
                                if (authorHandle?.isNotEmpty ?? false)
                                  Text('@$authorHandle', style: meta),
                                if ((authorHandle?.isNotEmpty ?? false) &&
                                    (timeLabel?.isNotEmpty ?? false))
                                  dot,
                                if (timeLabel?.isNotEmpty ?? false)
                                  Text(timeLabel!, style: meta),
                                if (visibilityLabel?.isNotEmpty ?? false)
                                  Row(
                                    mainAxisSize: MainAxisSize.min,
                                    children: [
                                      dot,
                                      const SizedBox(width: 3),
                                      const ArahMaterialSymbol('lock',
                                          size: 12, color: AppDesignTokens.primary),
                                      const SizedBox(width: 3),
                                      Text(visibilityLabel!,
                                          style: ArahType.meta.copyWith(color: AppDesignTokens.primary)),
                                    ],
                                  ),
                              ],
                            ),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ),
              // gap: 11 do flex do handoff também separa o selo de alerta.
              if (isAlert) const SizedBox(width: 11),
              if (isAlert)
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
                  decoration: BoxDecoration(
                    color: ArahColors.alertDim,
                    borderRadius: BorderRadius.circular(999),
                  ),
                  child: Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      const ArahMaterialSymbol('warning',
                          size: 14, fill: 1, color: AppDesignTokens.warning),
                      const SizedBox(width: 5),
                      Text(AppLocalizations.of(context)!.alert,
                          style: ArahType.pillTight.copyWith(color: AppDesignTokens.warning)),
                    ],
                  ),
                ),
              if (onMorePressed != null)
                IconButton(
                  onPressed: onMorePressed,
                  visualDensity: VisualDensity.compact,
                  icon: const Icon(Icons.more_horiz, color: fg3, size: 20),
                ),
            ],
          ),
          // O alvo do autor tem 44px de altura (2 a mais que o avatar): o
          // espaço abaixo encolhe o mesmo tanto e o card mantém a medida.
          SizedBox(height: onAuthorTap == null ? 13 : 11),
          Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              CssLineHeightText(title,
                  style: ArahType.postTitle),
              if (content?.isNotEmpty ?? false) ...[
                const SizedBox(height: 6),
                CssLineHeightText(
                  content!,
                  style: ArahType.postBody,
                ),
              ],
              if (mediaUrls.isNotEmpty) ...[
                const SizedBox(height: 13),
                _FeedMedia(url: mediaUrls.first),
              ],
            ],
          ),
          // Ações: alvo de toque de 44px sem mudar o desenho. A linha tem 44 de
          // altura (ícones de 19 centralizados), então o espaço acima (14) e o
          // padding de baixo (16) perdem 12.5 cada; os 22px entre as ações
          // viram padding de 11 de cada lado.
          const SizedBox(height: 14 - _actionSlack),
          Row(
            children: [
              _InteractionButton(
                symbol: 'favorite',
                label: l10n.postActionLike,
                size: 19,
                count: likeCount,
                fill: isLiked ? 1 : 0,
                selected: isLiked,
                color: isLiked ? accent : fg3,
                onPressed: onLikePressed,
                padding: const EdgeInsets.only(right: 11),
              ),
              _InteractionButton(
                symbol: 'mode_comment',
                label: l10n.postActionComment,
                size: 18,
                count: commentCount,
                color: fg3,
                onPressed: onCommentPressed,
                padding: const EdgeInsets.symmetric(horizontal: 11),
              ),
              _InteractionButton(
                symbol: 'ios_share',
                label: l10n.postActionShare,
                size: 18,
                selected: isShared,
                color: isShared ? accent : fg3,
                onPressed: onSharePressed,
                padding: const EdgeInsets.only(left: 11, right: 15),
              ),
              const Spacer(),
              _InteractionButton(
                symbol: isSaved ? 'bookmark' : 'bookmark_border',
                label: l10n.save,
                size: 19,
                fill: isSaved ? 1 : 0,
                selected: isSaved,
                color: isSaved ? accent : fg3,
                onPressed: onSavePressed,
                padding: const EdgeInsets.only(left: 25),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

/// Foto do post: altura 168, raio 14, borda e degradê inferior.
class _FeedMedia extends StatelessWidget {
  const _FeedMedia({required this.url});
  final String url;

  @override
  Widget build(BuildContext context) {
    final Widget image = url.startsWith('data:')
        ? Image.memory(
            UriData.parse(url).contentAsBytes(),
            height: 168,
            width: double.infinity,
            fit: BoxFit.cover,
            // O Chrome reduz imagens com reamostragem de alta qualidade.
            filterQuality: FilterQuality.high,
          )
        : CachedNetworkImage(
            imageUrl: url,
            height: 168,
            width: double.infinity,
            fit: BoxFit.cover,
            filterQuality: FilterQuality.high,
            errorWidget: (_, __, ___) => const SizedBox(height: 168),
          );
    return Container(
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: ArahColors.line),
      ),
      child: ClipRRect(
        borderRadius: BorderRadius.circular(13),
        child: Stack(
          children: [
            image,
            const Positioned.fill(
              child: DecoratedBox(
                decoration: BoxDecoration(
                  gradient: LinearGradient(
                    begin: Alignment.bottomCenter,
                    end: Alignment.topCenter,
                    colors: [ArahColors.photoScrim, ArahColors.photoScrimClear],
                    stops: [0, 0.5],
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

/// `Avatar` do handoff: círculo com gradiente da cor do autor, iniciais em
/// Sora e o selo de morador.
class _FeedAvatar extends StatelessWidget {
  const _FeedAvatar({
    required this.name,
    required this.color,
    this.avatarUrl,
    this.resident = false,
  });

  final String name;
  final Color color;
  final String? avatarUrl;
  final bool resident;

  static const double _size = 42;

  /// Paleta de `post.avatar` em data.jsx.
  static const _palette = AppAvatarPalette.colors;

  static Color colorFor(String name) {
    var h = 0;
    for (final c in name.codeUnits) {
      h = (h * 31 + c) & 0x7fffffff;
    }
    return _palette[h % _palette.length];
  }

  @override
  Widget build(BuildContext context) {
    final initials = name
        .split(RegExp(r'[ .]'))
        .where((segment) => segment.isNotEmpty)
        .take(2)
        .map((segment) => segment[0].toUpperCase())
        .join();
    final hasPhoto = avatarUrl != null && avatarUrl!.isNotEmpty;

    return Stack(
      clipBehavior: Clip.none,
      children: [
        Container(
          width: _size,
          height: _size,
          decoration: BoxDecoration(
            shape: BoxShape.circle,
            gradient: CssLinearGradient(
              angle: 150,
              colors: [color, color.withValues(alpha: 0xBB / 255)],
            ),
            image: hasPhoto
                ? DecorationImage(
                    image: CachedNetworkImageProvider(avatarUrl!),
                    fit: BoxFit.cover,
                  )
                : null,
          ),
          foregroundDecoration: const InsetTopHighlight(
            borderRadius: _size / 2,
            borderWidth: 0,
            color: ArahColors.avatarHighlight,
          ),
          alignment: Alignment.center,
          child: hasPhoto
              ? null
              : Text(
                  initials.isNotEmpty ? initials : '?',
                  style: arahInitialsStyle(_size),
                ),
        ),
        if (resident)
          Positioned(
            right: -1,
            bottom: -1,
            child: Container(
              width: _size * 0.4,
              height: _size * 0.4,
              decoration: BoxDecoration(
                shape: BoxShape.circle,
                color: AppDesignTokens.primaryHover,
                border: Border.all(
                    color: AppDesignTokens.surfaceElevated, width: 2),
              ),
              alignment: Alignment.center,
              child: const ArahMaterialSymbol(
                'verified',
                size: _size * 0.26,
                fill: 1,
                color: ArahColors.residentCheck,
              ),
            ),
          ),
      ],
    );
  }
}

/// `postAction` do handoff: ícone + contagem em Geist 500 13.5, gap 6.
class _InteractionButton extends StatelessWidget {
  const _InteractionButton({
    required this.symbol,
    required this.label,
    required this.size,
    required this.color,
    this.count,
    this.fill = 0,
    this.selected = false,
    this.onPressed,
    this.padding = EdgeInsets.zero,
  });

  final String symbol;
  final String label;
  final double size;
  final int? count;
  final Color color;
  final int fill;
  final bool selected;
  final VoidCallback? onPressed;

  /// Espaço extra de toque nas laterais (não muda o desenho).
  final EdgeInsets padding;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      button: true,
      label: label,
      value: count?.toString(),
      selected: selected,
      excludeSemantics: true,
      child: InkWell(
        onTap: onPressed,
        splashFactory: NoSplash.splashFactory,
        highlightColor: Colors.transparent,
        child: ConstrainedBox(
          constraints: const BoxConstraints(minWidth: 44, minHeight: 44),
          child: Padding(
            padding: padding,
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                ArahMaterialSymbol(symbol, size: size, fill: fill, color: color),
                if (count != null) ...[
                  const SizedBox(width: 6),
                  Text('$count',
                      style: ArahType.action.copyWith(color: color)),
                ],
              ],
            ),
          ),
        ),
      ),
    );
  }
}

/// Nome + selo de papel. No CSS o nome é um item flex que encolhe até caber
/// ao lado do selo: quando quebra linha, a caixa do nome ocupa todo o espaço
/// que sobra (o selo fica colado na borda dela), e não só a largura da linha
/// mais longa, como faria um `Flexible` do Flutter.
class _AuthorLine extends StatelessWidget {
  const _AuthorLine({required this.name, this.role});

  final String name;
  final String? role;

  static const double _gap = 7;

  @override
  Widget build(BuildContext context) {
    final nameStyle = ArahType.name;
    final hasRole = role != null && role!.isNotEmpty;
    if (!hasRole) return Text(name, style: nameStyle);
    final badge = ArahRoleBadge(role: role!);
    return LayoutBuilder(
      builder: (context, box) {
        final scaler = MediaQuery.textScalerOf(context);
        final natural = (TextPainter(
          text: TextSpan(text: name, style: nameStyle),
          textDirection: TextDirection.ltr,
          textScaler: scaler,
          maxLines: 1,
        )..layout())
            .width;
        final badgeWidth = ArahRoleBadge.estimateWidth(context, role!);
        final room = box.maxWidth - _gap - badgeWidth;
        // Larguras muito estreitas (sem espaço nem para o selo): os dois cedem.
        if (room < 48) {
          return Row(
            children: [
              Flexible(child: Text(name, style: nameStyle)),
              const SizedBox(width: _gap),
              Flexible(child: badge),
            ],
          );
        }
        return Row(
          children: [
            // Cabe inteiro: largura natural. Não cabe: a caixa do nome fica com
            // todo o espaço livre (Expanded), como o item flex que encolhe. A
            // folga de 1px absorve arredondamentos da medida do selo.
            if (natural <= room - 1)
              Text(name, style: nameStyle)
            else
              Expanded(child: Text(name, style: nameStyle)),
            const SizedBox(width: _gap),
            badge,
          ],
        );
      },
    );
  }
}
