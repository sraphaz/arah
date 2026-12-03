import 'dart:io';

import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/design_system.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../providers/feed_provider.dart';

/// Tela "Publicar": título, conteúdo, tipo e visibilidade; POST feed/create-post.
/// Usada apenas como conteúdo de aba do MainShell (sem Scaffold próprio).
class CreatePostScreen extends ConsumerStatefulWidget {
  const CreatePostScreen({super.key, this.onSuccess});

  /// Chamado após criar o post com sucesso (ex.: trocar para aba do feed).
  final VoidCallback? onSuccess;

  @override
  ConsumerState<CreatePostScreen> createState() => _CreatePostScreenState();
}

class _CreatePostScreenState extends ConsumerState<CreatePostScreen> {
  final _formKey = GlobalKey<FormState>();
  final _titleController = TextEditingController();
  final _contentController = TextEditingController();
  String _type = 'General';
  String _visibility = 'Public';
  bool _submitting = false;
  String? _selectedImagePath;
  final ImagePicker _imagePicker = ImagePicker();

  @override
  void dispose() {
    _titleController.dispose();
    _contentController.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!(_formKey.currentState?.validate() ?? false)) return;
    final territoryId = ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      if (mounted) showErrorSnackBar(context, AppLocalizations.of(context)!.chooseTerritoryBeforePost);
      return;
    }
    setState(() => _submitting = true);
    try {
      final repo = ref.read(feedRepositoryProvider);
      List<String>? mediaIds;
      if (_selectedImagePath != null) {
        final mediaRepo = ref.read(mediaRepositoryProvider);
        final mediaId = await mediaRepo.uploadImage(
          filePath: _selectedImagePath!,
          fileName: 'post-image.jpg',
        );
        mediaIds = [mediaId];
      }
      await repo.createPost(
        territoryId: territoryId,
        title: _titleController.text,
        content: _contentController.text,
        type: _type,
        visibility: _visibility,
        mediaIds: mediaIds,
      );
      ref.invalidate(feedNotifierProvider(territoryId));
      if (!mounted) return;
      _titleController.clear();
      _contentController.clear();
      setState(() => _selectedImagePath = null);
      showSuccessSnackBar(context, AppLocalizations.of(context)!.postCreated);
      widget.onSuccess?.call();
    } on ApiException catch (e) {
      if (mounted) showErrorSnackBar(context, e.userMessage);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e.toString());
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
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

    final imagePath = _selectedImagePath;
    // SingleChildScrollView (não ListView): todos os campos ficam montados,
    // então a validação do formulário alcança também os que saíram da tela.
    return Form(
      key: _formKey,
      child: SingleChildScrollView(
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, 0, ArahSpace.page, 120),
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
          ArahField(
            label: l10n.title,
            child: TextFormField(
              controller: _titleController,
              decoration: InputDecoration(hintText: l10n.titleHint, counterText: ''),
              maxLength: 200,
              textInputAction: TextInputAction.next,
              validator: (v) =>
                  v == null || v.trim().isEmpty ? l10n.informTitle : null,
            ),
          ),
          ArahField(
            label: l10n.content,
            child: TextFormField(
              controller: _contentController,
              decoration: InputDecoration(hintText: l10n.contentHint),
              minLines: 4,
              maxLines: 8,
              validator: (v) =>
                  v == null || v.trim().isEmpty ? l10n.informContent : null,
            ),
          ),
          ArahField(
            label: l10n.postMedia,
            child: imagePath == null
                ? Row(
                    children: [
                      Expanded(
                        child: ArahMediaButton(
                          symbol: 'image',
                          label: l10n.mediaPhoto,
                          onTap: _submitting
                              ? null
                              : () => _pickImage(ImageSource.gallery),
                        ),
                      ),
                      const SizedBox(width: 9),
                      Expanded(
                        child: ArahMediaButton(
                          symbol: 'photo_camera',
                          label: l10n.mediaCamera,
                          onTap: _submitting
                              ? null
                              : () => _pickImage(ImageSource.camera),
                        ),
                      ),
                    ],
                  )
                : ClipRRect(
                    borderRadius: BorderRadius.circular(ArahRadius.input),
                    child: Stack(
                      children: [
                        kIsWeb
                            ? Image.network(imagePath,
                                height: 170, width: double.infinity, fit: BoxFit.cover)
                            : Image.file(File(imagePath),
                                height: 170, width: double.infinity, fit: BoxFit.cover),
                        Positioned(
                          top: 10,
                          right: 10,
                          child: ArahIconButton(
                            symbol: 'close',
                            tooltip: l10n.removeImage,
                            onPressed: _submitting
                                ? null
                                : () => setState(() => _selectedImagePath = null),
                          ),
                        ),
                      ],
                    ),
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
            label: l10n.publishInTerritory,
            symbol: 'send',
            size: ArahButtonSize.lg,
            expand: true,
            loading: _submitting,
            onPressed: _submitting ? null : _submit,
          ),
        ],
      ),
      ),
    );
  }

  Future<void> _pickImage(ImageSource source) async {
    final XFile? picked;
    try {
      picked = await _imagePicker.pickImage(source: source, imageQuality: 85);
    } catch (_) {
      // Permissão negada ou câmera indisponível: mantém o rascunho e avisa.
      if (mounted) {
        showErrorSnackBar(context, AppLocalizations.of(context)!.errorPickImage);
      }
      return;
    }
    if (picked == null) return;
    final path = picked.path;
    setState(() => _selectedImagePath = path);
  }
}
