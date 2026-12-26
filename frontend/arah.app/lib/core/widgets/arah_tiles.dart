import 'dart:math' as math;

import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import 'arah_card.dart';
import 'arah_material_symbol.dart';
import 'arah_tone.dart';
import '../theme/handoff_paint.dart';

/// Rótulo de seção com ícone verde (`SectionLabel` do UI kit).
class ArahSectionLabel extends StatelessWidget {
  const ArahSectionLabel(this.text, {super.key, required this.symbol});

  final String text;
  final String symbol;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      header: true,
      child: Row(
        children: [
          ArahMaterialSymbol(symbol,
              size: 18, color: context.appColors.primary, fill: 1),
          const SizedBox(width: 8),
          Flexible(child: Text(text, style: context.type.section)),
        ],
      ),
    );
  }
}

/// Selo curto em pílula ("Novo", "No ar", "Em breve", "Ativo").
class ArahBadge extends StatelessWidget {
  const ArahBadge(this.text, {super.key, this.tone = ArahTone.canopy, this.symbol});

  final String text;
  final ArahTone tone;
  final String? symbol;

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: BoxDecoration(
        color: tone.dim,
        borderRadius: BorderRadius.circular(ArahRadius.pill),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 2.5),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (symbol != null) ...[
              ArahMaterialSymbol(symbol!, size: 11, color: tone.color),
              const SizedBox(width: 3),
            ],
            Text(text, style: context.type.badge.copyWith(color: tone.color)),
          ],
        ),
      ),
    );
  }
}

/// Atalho em grade: ícone em quadrado de tom, rótulo e selo opcional
/// (ferramentas do território, "Minha conta").
class ArahToolTile extends StatelessWidget {
  const ArahToolTile({
    super.key,
    required this.symbol,
    required this.label,
    required this.onTap,
    this.tone = ArahTone.canopy,
    this.badge,
    this.badgeTone,
  });

  final String symbol;
  final String label;
  final VoidCallback onTap;
  final ArahTone tone;
  final String? badge;
  final ArahTone? badgeTone;

  @override
  Widget build(BuildContext context) {
    final icon = SizedBox.square(
      dimension: 38,
              child: DecoratedBox(
                decoration: BoxDecoration(
                  color: tone.dim,
                  borderRadius: BorderRadius.circular(11),
                ),
                child: Center(
                  child: ArahMaterialSymbol(symbol,
                      size: 20, color: tone.color, fill: 1),
                ),
              ),
            );
    // Uma palavra só não quebra no meio ("Configuraçõe/s"): encolhe até caber.
    final text = label.trim().contains(' ')
        ? Text(label, style: context.type.tile, maxLines: 2, overflow: TextOverflow.ellipsis)
        : FittedBox(
            fit: BoxFit.scaleDown,
            alignment: Alignment.centerLeft,
            child: Text(label, style: context.type.tile, maxLines: 1),
          );
    final badgeWidget =
        badge == null ? null : ArahBadge(badge!, tone: badgeTone ?? tone);
    final media = MediaQuery.of(context);
    final largeText = media.textScaler.scale(1) > 1.15;
    final narrow = media.size.width < 360 || largeText;
    return Semantics(
      button: true,
      label: badge == null ? label : '$label, $badge',
      onTap: onTap,
      excludeSemantics: true,
      child: ArahCard(
        padding: const EdgeInsets.all(14),
        onTap: onTap,
        // Em colunas estreitas (telefone pequeno, fonte grande) o selo vai
        // para baixo do rótulo em vez de espremê-lo. Decide pela tela, não
        // por LayoutBuilder: a ArahGrid mede a altura intrínseca das linhas.
        // Com letra grande, o ícone sobe e o rótulo ganha a largura toda.
        child: largeText
            ? Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisSize: MainAxisSize.min,
                children: [
                  icon,
                  const SizedBox(height: 8),
                  text,
                  if (badgeWidget != null) ...[const SizedBox(height: 4), badgeWidget],
                ],
              )
            : Row(
                children: [
                  icon,
                  const SizedBox(width: 11),
                  Expanded(
                    child: narrow && badgeWidget != null
                        ? Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            mainAxisSize: MainAxisSize.min,
                            children: [text, const SizedBox(height: 4), badgeWidget],
                          )
                        : text,
                  ),
                  if (!narrow && badgeWidget != null) ...[
                    const SizedBox(width: 4),
                    badgeWidget,
                  ],
                ],
              ),
      ),
    );
  }
}

/// Grade de duas colunas com 10px entre os itens, como no UI kit.
class ArahGrid extends StatelessWidget {
  const ArahGrid({super.key, required this.children, this.gap = 10});

  final List<Widget> children;
  final double gap;

  @override
  Widget build(BuildContext context) {
    final rows = <Widget>[];
    for (var i = 0; i < children.length; i += 2) {
      rows.add(IntrinsicHeight(
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Expanded(child: children[i]),
            SizedBox(width: gap),
            Expanded(
              child: i + 1 < children.length
                  ? children[i + 1]
                  : const SizedBox.shrink(),
            ),
          ],
        ),
      ));
      if (i + 2 < children.length) rows.add(SizedBox(height: gap));
    }
    return Column(mainAxisSize: MainAxisSize.min, children: rows);
  }
}

/// Número com rótulo em card (estatísticas do perfil).
class ArahStatCard extends StatelessWidget {
  const ArahStatCard({super.key, required this.value, required this.label});

  final String value;
  final String label;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      label: '$value $label',
      excludeSemantics: true,
      child: ArahCard(
        padding: const EdgeInsets.symmetric(vertical: 13, horizontal: 10),
        child: Column(
          children: [
            Text(value, style: context.type.stat, maxLines: 1),
            const SizedBox(height: 2),
            Text(label,
                style: context.type.caption.copyWith(letterSpacing: 0.2),
                maxLines: 1,
                overflow: TextOverflow.ellipsis),
          ],
        ),
      ),
    );
  }
}

/// Aviso em card destacado com ícone: "Publicando em…", roadmap, dicas.
class ArahNotice extends StatelessWidget {
  const ArahNotice({
    super.key,
    required this.child,
    this.symbol,
    this.leading,
    this.tone = ArahTone.canopy,
  });

  final Widget child;
  final String? symbol;
  final Widget? leading;
  final ArahTone tone;

  @override
  Widget build(BuildContext context) {
    return ArahCard(
      tone: ArahCardTone.hi,
      padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 14),
      child: Row(
        children: [
          if (leading != null)
            leading!
          else if (symbol != null)
            ArahMaterialSymbol(symbol!, size: 20, color: tone.color, fill: 1),
          const SizedBox(width: 11),
          Expanded(
            child: DefaultTextStyle(
              style: context.type.bodySm,
              child: child,
            ),
          ),
        ],
      ),
    );
  }
}

/// Opção de escolha única em bloco (`SegOption` do UI kit): Tipo, Visibilidade.
class ArahSegmented<T> extends StatelessWidget {
  const ArahSegmented({
    super.key,
    required this.options,
    required this.value,
    required this.onChanged,
  });

  /// (valor, rótulo, ícone, tom)
  final List<(T, String, String, ArahTone)> options;
  final T value;
  final ValueChanged<T> onChanged;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final idleFill = isDark ? ArahColors.card : colors.surfaceContainer;
    final idleBorder = isDark ? ArahColors.line : colors.outline;
    final largeText = MediaQuery.textScalerOf(context).scale(1) > 1.15;
    return Row(
      children: [
        for (final (i, (v, label, symbol, tone)) in options.indexed) ...[
          if (i > 0) const SizedBox(width: 9),
          Expanded(
            child: Semantics(
              button: true,
              selected: v == value,
              child: Material(
                type: MaterialType.transparency,
                child: InkWell(
                  onTap: () => onChanged(v),
                  borderRadius: BorderRadius.circular(13),
                  child: Ink(
                    // Lateral menor: com três opções, o rótulo cabe inteiro num celular estreito.
                    padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 12),
                    decoration: BoxDecoration(
                      color: v == value ? tone.dim : idleFill,
                      borderRadius: BorderRadius.circular(13),
                      border: Border.all(
                        color: v == value ? Colors.transparent : idleBorder,
                      ),
                    ),
                    // Com letra grande, o ícone sobe e o rótulo ganha a largura toda.
                    child: Flex(
                      direction: largeText ? Axis.vertical : Axis.horizontal,
                      mainAxisSize: largeText ? MainAxisSize.min : MainAxisSize.max,
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        ArahMaterialSymbol(symbol,
                            size: 17,
                            color: v == value ? tone.color : colors.onSurfaceVariant,
                            fill: v == value ? 1 : 0),
                        const SizedBox(width: 7, height: 4),
                        Flexible(
                          // Se nem assim couber, o rótulo encolhe em vez de terminar em "...".
                          child: FittedBox(
                            fit: BoxFit.scaleDown,
                            child: Text(
                              label,
                              maxLines: 1,
                              style: context.type.body.withWeight(FontWeight.w500).copyWith(
                                  color: v == value ? tone.color : colors.onSurfaceVariant),
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            ),
          ),
        ],
      ],
    );
  }
}

/// Botão de mídia com borda tracejada (`MediaBtn` do UI kit).
class ArahMediaButton extends StatelessWidget {
  const ArahMediaButton({
    super.key,
    required this.symbol,
    required this.label,
    required this.onTap,
  });

  final String symbol;
  final String label;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    const radius = 14.0;
    final isDark = Theme.of(context).brightness == Brightness.dark;
    return Semantics(
      button: true,
      label: label,
      onTap: onTap,
      excludeSemantics: true,
      child: Material(
        color: isDark ? ArahColors.card : context.appColors.surfaceContainer,
        borderRadius: BorderRadius.circular(radius),
        child: InkWell(
          onTap: onTap,
          borderRadius: BorderRadius.circular(radius),
          child: CustomPaint(
            painter: _DashedBorder(
                color: isDark ? ArahColors.lineHi : context.appColors.outline,
                radius: radius),
            child: Padding(
              padding: const EdgeInsets.symmetric(vertical: 16, horizontal: 8),
              child: Column(
                children: [
                  ArahMaterialSymbol(symbol,
                      size: 22, color: context.appColors.primary),
                  const SizedBox(height: 7),
                  Text(label,
                      style: context.type.meta.withWeight(FontWeight.w500).copyWith(
                          color: context.appColors.onSurfaceVariant)),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _DashedBorder extends CustomPainter {
  const _DashedBorder({required this.color, required this.radius});

  final Color color;
  final double radius;

  @override
  void paint(Canvas canvas, Size size) {
    final rrect = RRect.fromRectAndRadius(
      (Offset.zero & size).deflate(0.5),
      Radius.circular(radius),
    );
    final paint = Paint()
      ..color = color
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1;
    const dash = 4.0;
    const gap = 3.0;
    for (final metric in (Path()..addRRect(rrect)).computeMetrics()) {
      var d = 0.0;
      while (d < metric.length) {
        canvas.drawPath(
            metric.extractPath(d, math.min(d + dash, metric.length)), paint);
        d += dash + gap;
      }
    }
  }

  @override
  bool shouldRepaint(_DashedBorder old) =>
      old.color != color || old.radius != radius;
}

/// Avatar com iniciais e selo de morador (`Avatar` do UI kit).
class ArahAvatar extends StatelessWidget {
  const ArahAvatar({
    super.key,
    required this.name,
    this.size = 40,
    this.color = ArahColors.canopyDeep,
    this.resident = false,
    this.imageUrl,
  });

  final String name;

  /// Foto do usuário; sem ela, as iniciais. O selo de morador vale para os dois.
  final String? imageUrl;
  final double size;
  final Color color;
  final bool resident;

  String get _initials => name
      .split(RegExp(r'[ .]'))
      .where((w) => w.isNotEmpty)
      .take(2)
      .map((w) => w[0].toUpperCase())
      .join();

  @override
  Widget build(BuildContext context) {
    return SizedBox.square(
      dimension: size,
      child: Stack(
        clipBehavior: Clip.none,
        children: [
          Container(
            width: size,
            height: size,
            alignment: Alignment.center,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              gradient: LinearGradient(
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
                colors: [color, color.withValues(alpha: 0.73)],
              ),
              image: imageUrl == null || imageUrl!.isEmpty
                  ? null
                  : DecorationImage(
                      image: NetworkImage(imageUrl!),
                      fit: BoxFit.cover,
                      onError: (_, __) {},
                    ),
            ),
            child: imageUrl != null && imageUrl!.isNotEmpty
                ? null
                : Text(
              _initials,
              style: arahInitialsStyle(size),
            ),
          ),
          if (resident)
            Positioned(
              right: -1,
              bottom: -1,
              child: Container(
                width: size * 0.4,
                height: size * 0.4,
                decoration: BoxDecoration(
                  color: ArahColors.canopySolid,
                  shape: BoxShape.circle,
                  border: Border.all(color: ArahColors.surface, width: 2),
                ),
                child: Center(
                  child: ArahMaterialSymbol('verified',
                      size: size * 0.26, color: ArahColors.onAccent, fill: 1),
                ),
              ),
            ),
        ],
      ),
    );
  }
}

/// Serviço no hub (`ServicesHubScreen` do UI kit): ícone, nome e, só quando ainda
/// não funciona, o selo "Em breve" com a fase do roadmap.
class ArahServiceTile extends StatelessWidget {
  const ArahServiceTile({
    super.key,
    required this.symbol,
    required this.label,
    required this.live,
    required this.statusLabel,
    required this.onTap,
    this.subtitle,
    this.phase,
  });

  final String symbol;
  final String label;
  final bool live;
  final String statusLabel;
  final VoidCallback onTap;
  final String? subtitle;
  final String? phase;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return Semantics(
      button: true,
      label: [label, if (!live) statusLabel, if (phase != null) phase!].join(', '),
      onTap: onTap,
      excludeSemantics: true,
      child: ArahCard(
        padding: const EdgeInsets.all(13),
        onTap: onTap,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                SizedBox.square(
                  dimension: 34,
                  child: DecoratedBox(
                    decoration: BoxDecoration(
                      color: live ? ArahTone.canopy.dim : ArahColors.line,
                      borderRadius: BorderRadius.circular(10),
                    ),
                    child: Center(
                      child: ArahMaterialSymbol(symbol,
                          size: 19,
                          color: live ? colors.primary : colors.onSurfaceVariant,
                          fill: live ? 1 : 0),
                    ),
                  ),
                ),
                const Spacer(),
                if (!live) ArahBadge(statusLabel, tone: ArahTone.alert),
              ],
            ),
            const SizedBox(height: 9),
            Text(label,
                style: context.type.displaySm.copyWith(height: 1.2),
                maxLines: 2,
                overflow: TextOverflow.ellipsis),
            if (subtitle != null) ...[
              const SizedBox(height: 2),
              Text(subtitle!, style: context.type.caption),
            ],
            if (phase != null) ...[
              const SizedBox(height: 6),
              Text(phase!, style: context.type.caption),
            ],
          ],
        ),
      ),
    );
  }
}
