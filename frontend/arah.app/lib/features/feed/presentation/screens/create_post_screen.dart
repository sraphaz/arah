import 'package:flutter/foundation.dart' show debugPrint, kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../composer/post_aspect.dart';
import '../composer/post_carousel.dart';
import '../composer/post_draft.dart';
import '../providers/composer_suggestion_provider.dart';
import '../providers/feed_provider.dart';

/// Tela "Publicar", no jeito do Instagram: primeiro as fotos (até 10, em carrossel, no formato do post),
/// depois a legenda. Título é opcional (sem ele, vai a primeira linha da legenda). POST feed/create-post.
/// Usada apenas como conteúdo de aba do MainShell (sem Scaffold próprio).
class CreatePostScreen extends ConsumerStatefulWidget {
  const CreatePostScreen({super.key, this.onSuccess, this.imagePicker});

  /// Chamado após criar o post com sucesso (ex.: trocar para aba do feed).
  final VoidCallback? onSuccess;

  /// Para testes: outro seletor de fotos.
  final ImagePicker? imagePicker;

  @override
  ConsumerState<CreatePostScreen> createState() => _CreatePostScreenState();
}

class _CreatePostScreenState extends ConsumerState<CreatePostScreen> {
  final _formKey = GlobalKey<FormState>();
  final _titleController = TextEditingController();
  final _captionController = TextEditingController();
  final _draft = PostDraft();
  late final ImagePicker _imagePicker = widget.imagePicker ?? ImagePicker();
  final _carouselKey = GlobalKey();
  String _type = 'General';
  String _visibility = 'Public';
  bool _submitting = false;
  bool _loadingPhotos = false;
  String? _progress;

  @override
  void initState() {
    super.initState();
    _draft.addListener(_onDraftChanged);
    // Aba viva no shell: a sugestão chega com a tela já montada.
    ref.listenManual(composerSuggestionProvider, (_, text) {
      if (text == null) return;
      // O que a pessoa já escreveu vale mais que a sugestão.
      if (_captionController.text.trim().isEmpty) {
        _captionController.value = TextEditingValue(text: text, selection: TextSelection.collapsed(offset: text.length));
      }
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) ref.read(composerSuggestionProvider.notifier).state = null;
      });
    });
  }

  void _onDraftChanged() {
    if (mounted) setState(() {});
  }

  @override
  void dispose() {
    _draft
      ..removeListener(_onDraftChanged)
      ..dispose();
    _titleController.dispose();
    _captionController.dispose();
    super.dispose();
  }

  Future<void> _pickFromGallery() async {
    final remaining = _draft.remaining;
    if (remaining <= 0) return;
    List<XFile> picked;
    try {
      // Como no Instagram: várias fotos de uma vez, na ordem em que foram tocadas.
      picked = remaining == 1
          ? [if (await _imagePicker.pickImage(source: ImageSource.gallery, maxWidth: 2160, imageQuality: 92) case final f?) f]
          : await _pickMany(remaining);
    } catch (e) {
      debugPrint('Seletor de fotos falhou: $e');
      if (mounted) showErrorSnackBar(context, AppLocalizations.of(context)!.errorPickImage);
      return;
    }
    await _addPicked(picked);
  }

  /// No navegador o limite não é aplicado pelo seletor (e não pode ser repassado): escolhe livre e o
  /// rascunho fica com as primeiras, avisando das que sobraram. No celular, o seletor já limita.
  Future<List<XFile>> _pickMany(int remaining) async {
    if (kIsWeb) return _imagePicker.pickMultiImage(maxWidth: 2160, imageQuality: 92);
    try {
      return await _imagePicker.pickMultiImage(limit: remaining, maxWidth: 2160, imageQuality: 92);
    } on ArgumentError {
      return _imagePicker.pickMultiImage(maxWidth: 2160, imageQuality: 92);
    }
  }

  Future<void> _pickFromCamera() async {
    if (_draft.isFull) return;
    XFile? picked;
    try {
      picked = await _imagePicker.pickImage(source: ImageSource.camera, maxWidth: 2160, imageQuality: 92);
    } catch (e) {
      // Permissão negada ou câmera indisponível: mantém o rascunho e avisa.
      debugPrint('Câmera falhou: $e');
      if (mounted) showErrorSnackBar(context, AppLocalizations.of(context)!.errorPickImage);
      return;
    }
    await _addPicked([if (picked != null) picked]);
  }

  // Lê os bytes (funciona no navegador e no celular) e o tamanho de cada foto. Uma foto que o aparelho
  // não consegue abrir (ex.: HEIC no navegador do computador) fica de fora sem derrubar as outras.
  // Para de ler quando o post enche: no navegador dá para escolher quantas quiser.
  Future<void> _addPicked(List<XFile> files) async {
    // O seletor pode voltar depois que a tela saiu (ex.: sessão expirou e foi para o login).
    if (files.isEmpty || !mounted) return;
    setState(() => _loadingPhotos = true);
    var unreadable = 0;
    var overflow = 0;
    try {
      final room = _draft.remaining;
      final photos = <PostPhoto>[];
      for (var i = 0; i < files.length; i++) {
        if (photos.length >= room) {
          overflow = files.length - i;
          break;
        }
        final file = files[i];
        try {
          final bytes = await file.readAsBytes();
          final size = await imageSize(bytes);
          photos.add(PostPhoto(bytes: bytes, width: size.width.toInt(), height: size.height.toInt()));
        } catch (e) {
          debugPrint('Foto não lida (${file.name}): $e');
          unreadable++;
        }
      }
      if (!mounted) return;
      overflow += _draft.addAll(photos);
      final l10n = AppLocalizations.of(context)!;
      // As duas coisas podem acontecer juntas: avisa das duas.
      final notices = [
        if (unreadable > 0) l10n.composerUnreadablePhotos('$unreadable'),
        if (overflow > 0) l10n.composerTooMany('${_draft.maxPhotos}'),
      ];
      if (notices.isNotEmpty) showErrorSnackBar(context, notices.join(' '));
    } finally {
      if (mounted) setState(() => _loadingPhotos = false);
    }
  }

  Future<void> _submit() async {
    if (!(_formKey.currentState?.validate() ?? false)) return;
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      showErrorSnackBar(context, l10n.chooseTerritoryBeforePost);
      return;
    }
    setState(() => _submitting = true);
    try {
      final mediaIds = await _uploadPhotos();
      final caption = _captionController.text.trim();
      final title = _titleController.text.trim();
      await ref.read(feedRepositoryProvider).createPost(
            territoryId: territoryId,
            title: title.isEmpty ? titleFromCaption(caption) : title,
            content: caption,
            type: _type,
            visibility: _visibility,
            mediaIds: mediaIds.isEmpty ? null : mediaIds,
          );
      ref.invalidate(feedNotifierProvider(territoryId));
      if (!mounted) return;
      _titleController.clear();
      _captionController.clear();
      _draft.clear();
      showSuccessSnackBar(context, l10n.postCreated);
      widget.onSuccess?.call();
    } on ApiException catch (e) {
      if (mounted) showErrorSnackBar(context, e.userMessage);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : ApiException.genericMessage);
    } finally {
      if (mounted) {
        setState(() {
          _submitting = false;
          _progress = null;
        });
      }
    }
  }

  // Recorta cada foto no formato do post e envia na ordem do carrossel. O que já subiu não sobe de novo
  // se a publicação falhar e a pessoa tentar outra vez.
  Future<List<String>> _uploadPhotos() async {
    final photos = _draft.photos;
    final repository = ref.read(mediaRepositoryProvider);
    final ids = <String>[];
    for (final (index, photo) in photos.indexed) {
      if (mounted) setState(() => _progress = '${index + 1}/${photos.length}');
      photo.uploadedId ??= await repository.uploadImage(
        fileName: 'post-${index + 1}.png',
        mimeType: 'image/png',
        bytes: await cropToAspect(photo.bytes, _draft.aspect),
      );
      ids.add(photo.uploadedId!);
    }
    return ids;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final territoryName = ref.watch(currentTerritoryNameProvider);
    final hasTerritory = territoryId != null && territoryId.isNotEmpty;

    if (!hasTerritory) {
      return ArahEmptyState(
        symbol: 'landscape',
        title: l10n.noTerritorySelected,
        description: l10n.chooseTerritoryInExplore,
      );
    }

    final busy = _submitting || _loadingPhotos;
    // SingleChildScrollView (não ListView): todos os campos ficam montados,
    // então a validação do formulário alcança também os que saíram da tela.
    return Form(
      key: _formKey,
      child: SingleChildScrollView(
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, 120),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            ArahNotice(
              leading: const ArahMaterialSymbol('eco', size: 22, color: ArahColors.canopy, fill: 1),
              child: territoryName == null || territoryName.isEmpty
                  ? Text(l10n.postingInYourTerritory)
                  : ArahContextLine(text: l10n.postingIn, highlight: territoryName),
            ),
            const SizedBox(height: ArahSpace.lg),
            // Como no Instagram: as fotos primeiro.
            if (_draft.isEmpty) _emptyMedia(l10n, busy) else _mediaEditor(l10n, busy),
            const SizedBox(height: ArahSpace.lg),
            ArahField(
              label: l10n.caption,
              child: TextFormField(
                key: const ValueKey('post-caption'),
                controller: _captionController,
                decoration: InputDecoration(hintText: l10n.captionHint),
                minLines: 3,
                maxLines: 8,
                maxLength: 2200,
                validator: (v) => v == null || v.trim().isEmpty ? l10n.informCaption : null,
              ),
            ),
            ArahField(
              label: l10n.titleOptional,
              hint: l10n.titleOptionalHint,
              child: TextFormField(
                key: const ValueKey('post-title'),
                controller: _titleController,
                decoration: InputDecoration(hintText: l10n.titleHint, counterText: ''),
                maxLength: 200,
                textInputAction: TextInputAction.next,
              ),
            ),
            ArahField(
              label: l10n.type,
              child: ArahSegmented<String>(
                value: _type,
                onChanged: (v) => setState(() => _type = v),
                options: [
                  ('General', l10n.general, 'chat_bubble', ArahTone.canopy),
                  ('Alert', l10n.alert, 'warning', ArahTone.alert),
                ],
              ),
            ),
            ArahField(
              label: l10n.visibility,
              child: ArahSegmented<String>(
                value: _visibility,
                onChanged: (v) => setState(() => _visibility = v),
                options: [
                  ('Public', l10n.public, 'public', ArahTone.canopy),
                  ('ResidentsOnly', l10n.residentsOnly, 'lock', ArahTone.canopy),
                ],
              ),
            ),
            const SizedBox(height: ArahSpace.xs),
            ArahButton(
              key: const ValueKey('post-publish'),
              label: _progress == null ? l10n.publishInTerritory : l10n.composerUploading(_progress!),
              symbol: 'send',
              size: ArahButtonSize.lg,
              expand: true,
              loading: _submitting,
              onPressed: busy ? null : _submit,
            ),
          ],
        ),
      ),
    );
  }

  Widget _emptyMedia(AppLocalizations l10n, bool busy) {
    return ArahField(
      label: l10n.postMedia,
      hint: l10n.composerMediaHint('${_draft.maxPhotos}'),
      child: Row(
        children: [
          Expanded(
            child: ArahMediaButton(
              key: const ValueKey('post-pick-gallery'),
              symbol: 'image',
              label: l10n.composerChoosePhotos,
              onTap: busy ? null : _pickFromGallery,
            ),
          ),
          const SizedBox(width: 9),
          Expanded(
            child: ArahMediaButton(
              symbol: 'photo_camera',
              label: l10n.mediaCamera,
              onTap: busy ? null : _pickFromCamera,
            ),
          ),
        ],
      ),
    );
  }

  Widget _mediaEditor(AppLocalizations l10n, bool busy) {
    final photos = _draft.photos;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        // Prévia do post como vai sair no feed: no formato escolhido, deslizando entre as fotos.
        PostCarousel(
          key: _carouselKey,
          images: [for (final p in photos) MemoryImage(p.bytes)],
          aspectRatio: _draft.aspect.ratio,
        ),
        const SizedBox(height: ArahSpace.md),
        ArahField(
          label: l10n.composerAspect,
          hint: switch (_draft.aspect) {
            PostAspect.square => l10n.composerAspectSquare,
            PostAspect.portrait => l10n.composerAspectPortrait,
            PostAspect.landscape => l10n.composerAspectLandscape,
          },
          child: ArahSegmented<PostAspect>(
            value: _draft.aspect,
            onChanged: busy ? (_) {} : _draft.chooseAspect,
            options: const [
              (PostAspect.square, '1:1', 'grid_view', ArahTone.canopy),
              (PostAspect.portrait, '4:5', 'post', ArahTone.canopy),
              (PostAspect.landscape, '1,91:1', 'landscape', ArahTone.canopy),
            ],
          ),
        ),
        ArahField(
          label: '${l10n.postMedia} · ${photos.length}/${_draft.maxPhotos}',
          hint: photos.length > 1 ? l10n.composerReorderHint : null,
          child: SizedBox(
            height: 76,
            child: Row(
              children: [
                Expanded(
                  child: ReorderableListView.builder(
                    key: const ValueKey('post-thumbnails'),
                    scrollDirection: Axis.horizontal,
                    buildDefaultDragHandles: !busy,
                    itemCount: photos.length,
                    onReorder: _draft.move,
                    itemBuilder: (context, index) => _Thumbnail(
                      key: ObjectKey(photos[index]),
                      photo: photos[index],
                      isCover: index == 0,
                      coverLabel: l10n.composerCover,
                      removeLabel: l10n.composerRemovePhoto,
                      onRemove: busy ? null : () => _draft.removeAt(index),
                    ),
                  ),
                ),
                if (!_draft.isFull)
                  Padding(
                    padding: const EdgeInsets.only(left: 6),
                    child: _AddTile(
                      label: l10n.composerAddMore,
                      onTap: busy ? null : _pickFromGallery,
                    ),
                  ),
              ],
            ),
          ),
        ),
      ],
    );
  }
}

/// Mais fotos, no fim da fila (do tamanho de uma miniatura).
class _AddTile extends StatelessWidget {
  const _AddTile({required this.label, required this.onTap});

  final String label;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      button: true,
      label: label,
      excludeSemantics: true,
      child: Padding(
        padding: const EdgeInsets.only(top: 4),
        child: Material(
          color: ArahColors.card,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(ArahRadius.input),
            side: const BorderSide(color: ArahColors.lineHi),
          ),
          child: InkWell(
            key: const ValueKey('post-add-more'),
            onTap: onTap,
            borderRadius: BorderRadius.circular(ArahRadius.input),
            child: const SizedBox(
              width: 64,
              height: 64,
              child: Center(child: ArahMaterialSymbol('add_a_photo', size: 22, color: ArahColors.canopy)),
            ),
          ),
        ),
      ),
    );
  }
}

/// Miniatura na fila do carrossel: a capa marcada, botão de tirar, arrastar para reordenar.
class _Thumbnail extends StatelessWidget {
  const _Thumbnail({
    super.key,
    required this.photo,
    required this.isCover,
    required this.coverLabel,
    required this.removeLabel,
    required this.onRemove,
  });

  final PostPhoto photo;
  final bool isCover;
  final String coverLabel;
  final String removeLabel;
  final VoidCallback? onRemove;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(right: 6),
      child: SizedBox(
        width: 68,
        child: Stack(
          children: [
            Positioned.fill(
              top: 4,
              right: 4,
              child: DecoratedBox(
                decoration: BoxDecoration(
                  borderRadius: BorderRadius.circular(ArahRadius.input),
                  border: Border.all(color: isCover ? ArahColors.canopy : ArahColors.line, width: isCover ? 2 : 1),
                ),
                child: ClipRRect(
                  borderRadius: BorderRadius.circular(ArahRadius.input - 2),
                  child: Image.memory(photo.bytes, fit: BoxFit.cover, gaplessPlayback: true),
                ),
              ),
            ),
            if (isCover)
              Positioned(
                left: 4,
                bottom: 4,
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    color: ArahColors.scrimStrong,
                    borderRadius: BorderRadius.circular(6),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(horizontal: 5, vertical: 1),
                    child: Text(coverLabel, style: ArahType.caption.copyWith(color: ArahColors.fg)),
                  ),
                ),
              ),
            Positioned(
              top: 0,
              right: 0,
              child: Semantics(
                button: true,
                label: removeLabel,
                child: GestureDetector(
                  key: const ValueKey('post-remove-photo'),
                  onTap: onRemove,
                  child: Container(
                    width: 22,
                    height: 22,
                    decoration: const BoxDecoration(color: ArahColors.scrimStrong, shape: BoxShape.circle),
                    alignment: Alignment.center,
                    child: const ArahMaterialSymbol('close', size: 15, color: ArahColors.fg),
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
