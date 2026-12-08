import 'dart:async';

import 'package:flutter/material.dart';

import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import 'post_aspect.dart';

/// Carrossel de fotos do post, como no Instagram: desliza para os lados, contador "1/7" no canto,
/// bolinhas embaixo e dois toques para curtir. Usado na prévia da publicação e no feed.
class PostCarousel extends StatefulWidget {
  const PostCarousel({
    super.key,
    required this.images,
    this.aspectRatio,
    this.onDoubleTap,
    this.initialPage = 0,
    this.onPageChanged,
  });

  final List<ImageProvider> images;

  /// Largura ÷ altura. Sem valor, segue a primeira foto (dentro dos limites do Instagram, 4:5 a 1,91:1).
  final double? aspectRatio;

  /// Dois toques na foto (curtir). Mostra o coração sobre a foto.
  final VoidCallback? onDoubleTap;
  final int initialPage;
  final ValueChanged<int>? onPageChanged;

  @override
  State<PostCarousel> createState() => _PostCarouselState();
}

/// Formato que o feed usa para uma foto de largura × altura (o mesmo intervalo do Instagram).
double feedAspectRatio(double width, double height) {
  if (width <= 0 || height <= 0) return PostAspect.portrait.ratio;
  return (width / height).clamp(PostAspect.portrait.ratio, PostAspect.landscape.ratio);
}

class _PostCarouselState extends State<PostCarousel> {
  late final PageController _controller = PageController(initialPage: widget.initialPage);
  late int _page = widget.initialPage;
  double? _firstRatio;
  ImageStream? _stream;
  ImageStreamListener? _listener;
  bool _heart = false;
  Timer? _heartTimer;

  @override
  void initState() {
    super.initState();
    _resolveFirst();
  }

  @override
  void didUpdateWidget(covariant PostCarousel oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (widget.images.isNotEmpty && (oldWidget.images.isEmpty || oldWidget.images.first != widget.images.first)) {
      _resolveFirst();
    }
    if (_page >= widget.images.length && widget.images.isNotEmpty) {
      _page = widget.images.length - 1;
    }
  }

  // Sem formato informado, a altura vem da primeira foto (como o Instagram).
  void _resolveFirst() {
    if (widget.aspectRatio != null || widget.images.isEmpty) return;
    _stopListening();
    final stream = widget.images.first.resolve(const ImageConfiguration());
    final listener = ImageStreamListener((info, _) {
      // Só as dimensões interessam: a imagem entregue ao ouvinte é dele e precisa ser liberada.
      try {
        final ratio = feedAspectRatio(info.image.width.toDouble(), info.image.height.toDouble());
        if (mounted) setState(() => _firstRatio = ratio);
      } finally {
        info.dispose();
      }
    }, onError: (_, __) {});
    stream.addListener(listener);
    _stream = stream;
    _listener = listener;
  }

  void _stopListening() {
    if (_stream != null && _listener != null) _stream!.removeListener(_listener!);
    _stream = null;
    _listener = null;
  }

  @override
  void dispose() {
    _stopListening();
    _heartTimer?.cancel();
    _controller.dispose();
    super.dispose();
  }

  void _doubleTap() {
    widget.onDoubleTap?.call();
    _heartTimer?.cancel();
    setState(() => _heart = true);
    _heartTimer = Timer(const Duration(milliseconds: 700), () {
      if (mounted) setState(() => _heart = false);
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final count = widget.images.length;
    if (count == 0) return const SizedBox.shrink();
    final ratio = widget.aspectRatio ?? _firstRatio ?? PostAspect.portrait.ratio;

    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        ClipRRect(
          borderRadius: BorderRadius.circular(13),
          child: AspectRatio(
            aspectRatio: ratio,
            child: Stack(
              fit: StackFit.expand,
              children: [
                GestureDetector(
                  onDoubleTap: widget.onDoubleTap == null ? null : _doubleTap,
                  child: PageView.builder(
                    key: const ValueKey('post-carousel-pages'),
                    controller: _controller,
                    itemCount: count,
                    onPageChanged: (page) {
                      setState(() => _page = page);
                      widget.onPageChanged?.call(page);
                    },
                    itemBuilder: (context, index) => Semantics(
                      image: true,
                      label: l10n.postPhotoOf('${index + 1}/$count'),
                      child: Image(
                        image: widget.images[index],
                        fit: BoxFit.cover,
                        filterQuality: FilterQuality.high,
                        gaplessPlayback: true,
                        errorBuilder: (_, __, ___) => const ColoredBox(color: ArahColors.card),
                      ),
                    ),
                  ),
                ),
                if (count > 1)
                  Positioned(
                    top: 10,
                    right: 10,
                    child: IgnorePointer(
                      child: DecoratedBox(
                        key: const ValueKey('post-carousel-counter'),
                        decoration: BoxDecoration(
                          color: ArahColors.scrimStrong,
                          borderRadius: BorderRadius.circular(12),
                        ),
                        child: Padding(
                          padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 4),
                          child: Text('${_page + 1}/$count', style: ArahType.caption.copyWith(color: ArahColors.fg)),
                        ),
                      ),
                    ),
                  ),
                IgnorePointer(
                  child: Center(
                    child: AnimatedOpacity(
                      opacity: _heart ? 1 : 0,
                      duration: const Duration(milliseconds: 180),
                      child: AnimatedScale(
                        scale: _heart ? 1 : 0.6,
                        duration: const Duration(milliseconds: 220),
                        curve: Curves.easeOutBack,
                        child: const ArahMaterialSymbol('favorite', size: 88, color: ArahColors.white, fill: 1),
                      ),
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
        if (count > 1) ...[
          const SizedBox(height: 8),
          Row(
            key: const ValueKey('post-carousel-dots'),
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              for (var i = 0; i < count; i++)
                AnimatedContainer(
                  duration: const Duration(milliseconds: 160),
                  margin: const EdgeInsets.symmetric(horizontal: 2.5),
                  width: i == _page ? 7 : 6,
                  height: i == _page ? 7 : 6,
                  decoration: BoxDecoration(
                    shape: BoxShape.circle,
                    color: i == _page ? ArahColors.canopy : ArahColors.lineHi,
                  ),
                ),
            ],
          ),
        ],
      ],
    );
  }
}
