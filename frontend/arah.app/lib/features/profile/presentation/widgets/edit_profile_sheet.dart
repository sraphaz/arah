import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../feed/presentation/providers/feed_provider.dart';
import '../../data/models/me_profile.dart';
import '../providers/me_profile_provider.dart';

/// Tipo da imagem pelos primeiros bytes (a API confere o formato real, e
/// declarar errado recusa o envio); sem assinatura conhecida, usa o tipo que o
/// seletor informou ou a extensão.
String imageMimeType(List<int> bytes, String? reported, String fileName) {
  bool starts(List<int> sig, [int offset = 0]) {
    if (bytes.length < offset + sig.length) return false;
    for (var i = 0; i < sig.length; i++) {
      if (bytes[offset + i] != sig[i]) return false;
    }
    return true;
  }

  if (starts(const [0x89, 0x50, 0x4E, 0x47])) return 'image/png';
  if (starts(const [0xFF, 0xD8, 0xFF])) return 'image/jpeg';
  if (starts(const [0x47, 0x49, 0x46, 0x38])) return 'image/gif';
  if (starts(const [0x52, 0x49, 0x46, 0x46]) &&
      starts(const [0x57, 0x45, 0x42, 0x50], 8)) {
    return 'image/webp';
  }
  if (reported != null && reported.startsWith('image/')) return reported;
  final name = fileName.toLowerCase();
  if (name.endsWith('.png')) return 'image/png';
  if (name.endsWith('.webp')) return 'image/webp';
  if (name.endsWith('.gif')) return 'image/gif';
  return 'image/jpeg';
}

/// Abre a edição do perfil (foto, nome, bio). Usada no Perfil e em
/// Configurações.
Future<void> showEditProfileSheet(BuildContext context, MeProfile profile) {
  return showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    builder: (_) => EditProfileSheet(profile: profile),
  );
}

class EditProfileSheet extends ConsumerStatefulWidget {
  const EditProfileSheet({super.key, required this.profile});

  final MeProfile profile;

  @override
  ConsumerState<EditProfileSheet> createState() => _EditProfileSheetState();
}

class _EditProfileSheetState extends ConsumerState<EditProfileSheet> {
  late final _name = TextEditingController(text: widget.profile.displayName);
  late final _bio = TextEditingController(text: widget.profile.bio ?? '');
  final _picker = ImagePicker();

  /// Foto escolhida e ainda não salva (bytes servem no Web e no celular).
  Uint8List? _photoBytes;
  String _photoName = 'avatar.jpg';
  String _photoMime = 'image/jpeg';
  bool _saving = false;

  @override
  void dispose() {
    _name.dispose();
    _bio.dispose();
    super.dispose();
  }

  Future<void> _pickPhoto() async {
    try {
      final file = await _picker.pickImage(
        source: ImageSource.gallery,
        maxWidth: 1024,
        maxHeight: 1024,
        imageQuality: 85,
      );
      if (file == null) return;
      final bytes = await file.readAsBytes();
      if (!mounted) return;
      setState(() {
        _photoBytes = bytes;
        _photoName = file.name.isEmpty ? 'avatar.jpg' : file.name;
        _photoMime = imageMimeType(bytes, file.mimeType, _photoName);
      });
    } catch (_) {
      if (mounted) {
        showErrorSnackBar(context, AppLocalizations.of(context)!.photoPickError);
      }
    }
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    final name = _name.text.trim();
    if (name.isEmpty) {
      showErrorSnackBar(context, l10n.nameRequired);
      return;
    }
    setState(() => _saving = true);
    final repo = ref.read(meProfileRepositoryProvider);
    try {
      final photo = _photoBytes;
      if (photo != null) {
        final mediaId = await ref.read(mediaRepositoryProvider).uploadImage(
              fileName: _photoName,
              mimeType: _photoMime,
              bytes: photo,
            );
        await repo.updateAvatar(mediaId);
      }
      if (name != widget.profile.displayName) {
        await repo.updateDisplayName(name);
      }
      final bio = _bio.text.trim();
      if (bio != (widget.profile.bio ?? '').trim()) {
        await repo.updateBio(bio.isEmpty ? null : bio);
      }
      ref.invalidate(meProfileProvider);
      if (!mounted) return;
      Navigator.of(context).pop();
      showSuccessSnackBar(context, l10n.profileUpdated);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(
          context, e is ApiException ? e.userMessage : l10n.profileUpdateError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final photo = _photoBytes;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.editProfile, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.lg),
          Row(
            children: [
              photo == null
                  ? ArahAvatar(
                      name: _name.text.isEmpty
                          ? widget.profile.displayName
                          : _name.text,
                      size: 64,
                      imageUrl: widget.profile.avatarUrl,
                    )
                  : ClipOval(
                      child: Image.memory(
                        photo,
                        width: 64,
                        height: 64,
                        fit: BoxFit.cover,
                      ),
                    ),
              const SizedBox(width: ArahSpace.lg),
              ArahButton(
                label: l10n.changePhoto,
                symbol: 'photo_camera',
                kind: ArahButtonKind.secondary,
                size: ArahButtonSize.sm,
                onPressed: _saving ? null : _pickPhoto,
              ),
            ],
          ),
          const SizedBox(height: ArahSpace.lg),
          TextField(
            controller: _name,
            enabled: !_saving,
            textCapitalization: TextCapitalization.words,
            decoration: InputDecoration(labelText: l10n.name),
          ),
          const SizedBox(height: ArahSpace.md),
          TextField(
            controller: _bio,
            enabled: !_saving,
            minLines: 2,
            maxLines: 4,
            maxLength: 500,
            decoration: InputDecoration(
              labelText: l10n.bioOptional,
              alignLabelWithHint: true,
            ),
          ),
          const SizedBox(height: ArahSpace.md),
          ArahButton(
            label: l10n.save,
            symbol: 'check',
            expand: true,
            loading: _saving,
            onPressed: _saving ? null : _save,
          ),
        ],
      ),
    );
  }
}
