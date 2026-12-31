import 'package:cached_network_image/cached_network_image.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:video_player/video_player.dart';

import '../../../core/design_system.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/media_item.dart';
import 'media_draft.dart';
import 'private_media_image.dart';

/// Foto remota: da rede, com o login quando é privada, ou `data:` nas telas de demonstração.
class MediaImage extends StatelessWidget {
  const MediaImage({super.key, required this.url, this.fit = BoxFit.cover});

  final String url;
  final BoxFit fit;

  @override
  Widget build(BuildContext context) {
    if (url.startsWith('data:') || privateMediaId(url) != null) {
      return Image(
        image: mediaImageProvider(context, url),
        fit: fit,
        filterQuality: FilterQuality.high,
        gaplessPlayback: true,
        frameBuilder: (_, child, frame, loadedNow) => loadedNow || frame != null ? child : const _MediaPlaceholder(),
        errorBuilder: (_, __, ___) => const _MediaPlaceholder(),
      );
    }
    return CachedNetworkImage(
      imageUrl: url,
      fit: fit,
      filterQuality: FilterQuality.high,
      placeholder: (_, __) => const _MediaPlaceholder(),
      errorWidget: (_, __, ___) => const _MediaPlaceholder(),
    );
  }
}

class _MediaPlaceholder extends StatelessWidget {
  const _MediaPlaceholder();

  @override
  Widget build(BuildContext context) => ColoredBox(
        color: ArahColors.cardHi,
        child: Center(child: ArahMaterialSymbol('image', size: 22, color: ArahColors.fg3)),
      );
}

/// Miniatura quadrada para cartões de lista (capa do pedido, da hospedagem, da compra).
class MediaCover extends StatelessWidget {
  const MediaCover({super.key, required this.url, this.size = 44, this.radius = ArahRadius.icon});

  final String url;
  final double size;
  final double radius;

  @override
  Widget build(BuildContext context) => ClipRRect(
        borderRadius: BorderRadius.circular(radius),
        child: SizedBox(width: size, height: size, child: MediaImage(url: url)),
      );
}

/// Carrossel de fotos e vídeos no detalhe; tocar abre a tela cheia.
class MediaGallery extends StatefulWidget {
  const MediaGallery({super.key, required this.media, this.height = 220, this.radius = ArahRadius.card});

  final List<MediaItem> media;
  final double height;
  final double radius;

  @override
  State<MediaGallery> createState() => _MediaGalleryState();
}

class _MediaGalleryState extends State<MediaGallery> {
  int _page = 0;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final media = widget.media;
    if (media.isEmpty) return const SizedBox.shrink();
    return Semantics(
      label: l10n.mediaOpen,
      child: ClipRRect(
        borderRadius: BorderRadius.circular(widget.radius),
        child: SizedBox(
          height: widget.height,
          child: Stack(
            children: [
              PageView.builder(
                itemCount: media.length,
                onPageChanged: (i) => setState(() => _page = i),
                itemBuilder: (context, i) => GestureDetector(
                  onTap: () => openMediaViewer(context, media, initial: i),
                  child: media[i].isVideo ? const _VideoTile() : MediaImage(url: media[i].url),
                ),
              ),
              if (media.length > 1)
                Positioned(
                  right: ArahSpace.md,
                  bottom: ArahSpace.md,
                  child: _Pill(text: l10n.mediaPosition('${_page + 1}', '${media.length}')),
                ),
            ],
          ),
        ),
      ),
    );
  }
}

class _Pill extends StatelessWidget {
  const _Pill({required this.text});

  final String text;

  @override
  Widget build(BuildContext context) => DecoratedBox(
        decoration: BoxDecoration(
          color: ArahColors.scrimStrong,
          borderRadius: BorderRadius.circular(ArahRadius.pill),
        ),
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: ArahSpace.sm, vertical: ArahSpace.xxs),
          child: Text(text, style: context.type.meta.copyWith(color: ArahColors.fg)),
        ),
      );
}

/// Vídeo ainda não tocando: fundo escuro com o símbolo de filme.
class _VideoTile extends StatelessWidget {
  const _VideoTile({this.small = false});

  final bool small;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ColoredBox(
      color: ArahColors.cardHi,
      child: Center(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            ArahMaterialSymbol('movie', size: small ? 22 : 36, color: ArahColors.fg2),
            if (!small) ...[
              const SizedBox(height: ArahSpace.xs),
              Text(l10n.mediaVideo, style: context.type.meta.copyWith(color: ArahColors.fg2)),
            ],
          ],
        ),
      ),
    );
  }
}

/// Abre fotos e vídeos em tela cheia, começando por [initial].
Future<void> openMediaViewer(BuildContext context, List<MediaItem> media, {int initial = 0}) =>
    Navigator.of(context).push(MaterialPageRoute<void>(
      fullscreenDialog: true,
      builder: (_) => MediaViewerScreen(media: media, initial: initial),
    ));

/// Tela cheia: arrastar para os lados troca; fotos com zoom; vídeo toca com controle simples.
class MediaViewerScreen extends StatefulWidget {
  const MediaViewerScreen({super.key, required this.media, this.initial = 0});

  final List<MediaItem> media;
  final int initial;

  @override
  State<MediaViewerScreen> createState() => _MediaViewerScreenState();
}

class _MediaViewerScreenState extends State<MediaViewerScreen> {
  late final PageController _pages = PageController(initialPage: widget.initial);
  late int _page = widget.initial;

  @override
  void dispose() {
    _pages.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Scaffold(
      backgroundColor: ArahColors.bg,
      body: SafeArea(
        child: Stack(
          children: [
            PageView.builder(
              controller: _pages,
              itemCount: widget.media.length,
              onPageChanged: (i) => setState(() => _page = i),
              itemBuilder: (context, i) {
                final item = widget.media[i];
                return item.isVideo
                    ? _VideoPlayerView(url: item.url, active: i == _page)
                    : InteractiveViewer(
                        maxScale: 4,
                        child: Center(child: MediaImage(url: item.url, fit: BoxFit.contain)),
                      );
              },
            ),
            Positioned(
              left: ArahSpace.sm,
              top: ArahSpace.sm,
              child: ArahIconButton(
                symbol: 'close',
                tooltip: l10n.mediaClose,
                onPressed: () => Navigator.of(context).maybePop(),
              ),
            ),
            if (widget.media.length > 1)
              Positioned(
                right: ArahSpace.lg,
                top: ArahSpace.lg,
                child: _Pill(text: l10n.mediaPosition('${_page + 1}', '${widget.media.length}')),
              ),
          ],
        ),
      ),
    );
  }
}

class _VideoPlayerView extends StatefulWidget {
  const _VideoPlayerView({required this.url, required this.active});

  final String url;
  final bool active;

  @override
  State<_VideoPlayerView> createState() => _VideoPlayerViewState();
}

class _VideoPlayerViewState extends State<_VideoPlayerView> {
  VideoPlayerController? _controller;
  bool _failed = false;

  @override
  void initState() {
    super.initState();
    final controller = VideoPlayerController.networkUrl(Uri.parse(widget.url));
    _controller = controller;
    controller.initialize().then((_) {
      if (!mounted) return;
      setState(() {});
      if (widget.active) controller.play();
    }).catchError((Object _) {
      if (mounted) setState(() => _failed = true);
    });
  }

  @override
  void didUpdateWidget(covariant _VideoPlayerView oldWidget) {
    super.didUpdateWidget(oldWidget);
    // Saiu da página: pausa.
    if (!widget.active) _controller?.pause();
  }

  @override
  void dispose() {
    _controller?.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final controller = _controller;
    if (_failed) {
      return Center(
        child: Text(AppLocalizations.of(context)!.mediaVideoFailed, style: context.type.body),
      );
    }
    if (controller == null || !controller.value.isInitialized) {
      return const Center(child: CircularProgressIndicator());
    }
    return GestureDetector(
      onTap: () {
        if (controller.value.isPlaying) {
          controller.pause();
        } else {
          controller.play();
        }
        setState(() {});
      },
      child: Center(
        child: AspectRatio(
          aspectRatio: controller.value.aspectRatio,
          child: Stack(
            alignment: Alignment.bottomCenter,
            children: [
              VideoPlayer(controller),
              VideoProgressIndicator(controller, allowScrubbing: true),
            ],
          ),
        ),
      ),
    );
  }
}

/// Campo do formulário: miniaturas com remover e "usar como capa", e o botão de adicionar
/// (fotos da galeria, um vídeo, ou tirar foto).
class MediaPickerField extends StatefulWidget {
  const MediaPickerField({
    super.key,
    required this.draft,
    this.enabled = true,
    this.allowVideo = true,
    this.maxItems = kMaxMediaItems,
    this.picker,
  });

  final MediaDraft draft;
  final bool enabled;

  /// Sem vídeo (ex.: eventos, que guardam só fotos): a opção "Vídeo" não aparece.
  final bool allowVideo;

  /// Limite deste formulário (ex.: eventos guardam até 6 fotos); nunca acima de [kMaxMediaItems].
  final int maxItems;

  /// Para testes.
  final ImagePicker? picker;

  @override
  State<MediaPickerField> createState() => _MediaPickerFieldState();
}

class _MediaPickerFieldState extends State<MediaPickerField> {
  late final ImagePicker _picker = widget.picker ?? ImagePicker();

  @override
  void initState() {
    super.initState();
    widget.draft.addListener(_changed);
  }

  @override
  void didUpdateWidget(covariant MediaPickerField oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.draft != widget.draft) {
      oldWidget.draft.removeListener(_changed);
      widget.draft.addListener(_changed);
    }
  }

  @override
  void dispose() {
    widget.draft.removeListener(_changed);
    super.dispose();
  }

  void _changed() => setState(() {});

  String _rejection(AppLocalizations l10n, MediaRejection rejection) => switch (rejection) {
        MediaRejection.tooMany => l10n.mediaTooMany,
        MediaRejection.oneVideo => l10n.mediaOneVideo,
        MediaRejection.videoTooBig => l10n.mediaVideoTooBig,
      };

  Future<void> _addFile(XFile file, {required bool video}) async {
    final l10n = AppLocalizations.of(context)!;
    final mime = (file.mimeType ?? '').trim().isNotEmpty ? file.mimeType!.trim() : guessMediaMime(file.name, video: video);
    final size = await file.length();
    // Fotos: bytes para a miniatura. Vídeos no celular: só o caminho (podem ser grandes).
    final keepBytes = !video || kIsWeb;
    if (video && size > kMaxVideoBytes) {
      if (mounted) showErrorSnackBar(context, l10n.mediaVideoTooBig);
      return;
    }
    final bytes = keepBytes ? await file.readAsBytes() : null;
    if (!mounted) return;
    // Conferido de novo depois da leitura: duas escolhas seguidas não passam do limite do formulário.
    if (widget.draft.items.length >= widget.maxItems) {
      showErrorSnackBar(context, l10n.mediaPhotosLimit(widget.maxItems));
      return;
    }
    final rejection = widget.draft.add(
      MediaDraftItem.local(fileName: file.name, mimeType: mime, bytes: bytes, filePath: file.path),
      sizeBytes: size,
    );
    if (rejection != null) showErrorSnackBar(context, _rejection(l10n, rejection));
  }

  Future<void> _choose() async {
    final l10n = AppLocalizations.of(context)!;
    final choice = await showModalBottomSheet<String>(
      context: context,
      useSafeArea: true,
      builder: (context) => Padding(
        padding: const EdgeInsets.symmetric(vertical: ArahSpace.md),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            for (final (value, label, symbol) in [
              ('photos', l10n.mediaPickPhotos, 'image'),
              if (widget.allowVideo) ('video', l10n.mediaPickVideo, 'movie'),
              ('camera', l10n.mediaTakePhoto, 'photo_camera'),
            ])
              ListTile(
                leading: ArahMaterialSymbol(symbol, size: 22, color: context.appColors.primary),
                title: Text(label, style: context.type.body),
                onTap: () => Navigator.of(context).pop(value),
              ),
          ],
        ),
      ),
    );
    if (choice == null || !mounted) return;
    final draft = widget.draft;
    try {
      switch (choice) {
        case 'photos':
          final room = widget.maxItems - draft.items.length;
          if (room <= 0) {
            showErrorSnackBar(context, l10n.mediaTooMany);
            return;
          }
          final files = await _picker.pickMultiImage(imageQuality: 85, maxWidth: 2400);
          if (files.length > room && mounted) showErrorSnackBar(context, l10n.mediaPhotosLimit(widget.maxItems));
          for (final file in files.take(room)) {
            if (!mounted) return;
            await _addFile(file, video: false);
          }
        case 'video':
          if (draft.videoCount >= kMaxVideos) {
            showErrorSnackBar(context, l10n.mediaOneVideo);
            return;
          }
          final file = await _picker.pickVideo(source: ImageSource.gallery, maxDuration: const Duration(minutes: 3));
          if (file != null && mounted) await _addFile(file, video: true);
        case 'camera':
          if (draft.items.length >= widget.maxItems) {
            showErrorSnackBar(context, l10n.mediaPhotosLimit(widget.maxItems));
            return;
          }
          final file = await _picker.pickImage(source: ImageSource.camera, imageQuality: 85, maxWidth: 2400);
          if (file != null && mounted) await _addFile(file, video: false);
      }
    } catch (_) {
      // Sem permissão ou câmera: nada a fazer além de não adicionar.
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final items = widget.draft.items;
    // A capa é a primeira foto (vídeo não vira capa), a mesma regra de `mediaCoverUrl`.
    final coverIndex = items.indexWhere((m) => !m.isVideo);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(widget.allowVideo ? l10n.mediaSectionTitle : l10n.mediaPhotosTitle, style: context.type.label),
        const SizedBox(height: ArahSpace.xxs),
        Text(
          widget.allowVideo ? l10n.mediaSectionHint : l10n.mediaPhotosLimit(widget.maxItems),
          style: context.type.meta.copyWith(color: context.appColors.onSurfaceVariant),
        ),
        const SizedBox(height: ArahSpace.sm),
        SizedBox(
          height: 84,
          child: ListView.separated(
            scrollDirection: Axis.horizontal,
            itemCount: items.length + (widget.draft.isFull || items.length >= widget.maxItems ? 0 : 1),
            separatorBuilder: (_, __) => const SizedBox(width: ArahSpace.sm),
            itemBuilder: (context, i) {
              if (i == items.length) {
                // FittedBox: com fonte grande (acessibilidade) o botão encolhe em vez de estourar.
                return SizedBox(
                  width: 84,
                  height: 84,
                  child: FittedBox(
                    fit: BoxFit.scaleDown,
                    child: SizedBox(
                      width: 84,
                      child: ArahMediaButton(
                        symbol: 'add_a_photo',
                        label: l10n.mediaAdd,
                        onTap: widget.enabled ? _choose : null,
                      ),
                    ),
                  ),
                );
              }
              return _DraftThumb(
                item: items[i],
                isCover: i == coverIndex,
                enabled: widget.enabled,
                onRemove: () => widget.draft.removeAt(i),
                onMakeCover: i == coverIndex || items[i].isVideo ? null : () => widget.draft.makeCover(i),
              );
            },
          ),
        ),
      ],
    );
  }
}

class _DraftThumb extends StatelessWidget {
  const _DraftThumb({
    required this.item,
    required this.isCover,
    required this.enabled,
    required this.onRemove,
    this.onMakeCover,
  });

  final MediaDraftItem item;
  final bool isCover;
  final bool enabled;
  final VoidCallback onRemove;
  final VoidCallback? onMakeCover;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final Widget preview = item.isVideo
        ? const _VideoTile(small: true)
        : item.bytes != null
            ? Image.memory(item.bytes!, fit: BoxFit.cover)
            : MediaImage(url: item.remote!.url);
    return Semantics(
      label: item.isVideo ? l10n.mediaVideo : (isCover ? l10n.mediaCoverBadge : null),
      child: SizedBox(
        width: 84,
        height: 84,
        child: Stack(
          fit: StackFit.expand,
          children: [
            GestureDetector(
              onLongPress: enabled ? onMakeCover : null,
              child: ClipRRect(borderRadius: BorderRadius.circular(ArahRadius.button), child: preview),
            ),
            if (isCover)
              Positioned(left: ArahSpace.xs, bottom: ArahSpace.xs, child: _Pill(text: l10n.mediaCoverBadge)),
            if (!isCover && onMakeCover != null && enabled)
              Positioned(
                left: 0,
                bottom: 0,
                child: _ThumbAction(symbol: 'star', tooltip: l10n.mediaMakeCover, onTap: onMakeCover!),
              ),
            if (enabled)
              Positioned(
                right: 0,
                top: 0,
                child: _ThumbAction(symbol: 'close', tooltip: l10n.mediaRemove, onTap: onRemove),
              ),
          ],
        ),
      ),
    );
  }
}

/// Botão pequeno sobre a miniatura (área de toque de 32 px dentro dos 84 da miniatura).
class _ThumbAction extends StatelessWidget {
  const _ThumbAction({required this.symbol, required this.tooltip, required this.onTap});

  final String symbol;
  final String tooltip;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Tooltip(
        message: tooltip,
        child: Semantics(
          button: true,
          label: tooltip,
          excludeSemantics: true,
          child: InkWell(
            onTap: onTap,
            customBorder: const CircleBorder(),
            child: SizedBox(
              width: 32,
              height: 32,
              child: Center(
                child: DecoratedBox(
                  decoration: const BoxDecoration(color: ArahColors.scrimStrong, shape: BoxShape.circle),
                  child: Padding(
                    padding: const EdgeInsets.all(ArahSpace.xxs),
                    child: ArahMaterialSymbol(symbol, size: 14, color: ArahColors.fg),
                  ),
                ),
              ),
            ),
          ),
        ),
      );
}

/// Tipo do arquivo pelo nome, quando o seletor não informa.
String guessMediaMime(String name, {required bool video}) {
  final lower = name.toLowerCase();
  if (lower.endsWith('.png')) return 'image/png';
  if (lower.endsWith('.webp')) return 'image/webp';
  if (lower.endsWith('.mov')) return 'video/quicktime';
  if (lower.endsWith('.webm')) return 'video/webm';
  if (lower.endsWith('.mp4') || video) return 'video/mp4';
  return 'image/jpeg';
}

/// Folha para trocar as fotos e vídeos de algo já publicado; [onSave] envia e atualiza.
Future<void> showEditMediaSheet(
  BuildContext context, {
  required List<MediaItem> initial,
  required Future<void> Function(MediaDraft draft) onSave,
  int? maxPhotos,
}) =>
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      enableDrag: false,
      builder: (_) => _EditMediaSheet(initial: initial, onSave: onSave, maxPhotos: maxPhotos),
    );

class _EditMediaSheet extends StatefulWidget {
  const _EditMediaSheet({required this.initial, required this.onSave, this.maxPhotos});

  final List<MediaItem> initial;
  final Future<void> Function(MediaDraft draft) onSave;

  /// Só fotos, até este número; null aceita vídeo e o limite geral.
  final int? maxPhotos;

  @override
  State<_EditMediaSheet> createState() => _EditMediaSheetState();
}

class _EditMediaSheetState extends State<_EditMediaSheet> {
  late final MediaDraft _draft = MediaDraft(widget.initial);
  bool _saving = false;

  @override
  void dispose() {
    _draft.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _saving = true);
    try {
      await widget.onSave(_draft);
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.mediaSaved);
      Navigator.of(context).pop();
    } catch (_) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, l10n.mediaSaveFailed);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return PopScope(
      canPop: !_saving,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            MediaPickerField(
              draft: _draft,
              enabled: !_saving,
              allowVideo: widget.maxPhotos == null,
              maxItems: widget.maxPhotos ?? kMaxMediaItems,
            ),
            const SizedBox(height: ArahSpace.lg),
            ArahButton(
              label: l10n.mediaSave,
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
