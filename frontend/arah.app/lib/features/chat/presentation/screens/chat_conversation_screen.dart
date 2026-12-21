import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../../media/data/media_item.dart';
import '../../../media/presentation/media_providers.dart';
import '../../../media/presentation/media_widgets.dart';
import '../providers/chat_provider.dart';

class ChatConversationScreen extends ConsumerStatefulWidget {
  const ChatConversationScreen({super.key, required this.conversationId, this.title, this.picker});

  final String conversationId;
  final String? title;

  /// Para testes.
  final ImagePicker? picker;

  @override
  ConsumerState<ChatConversationScreen> createState() => _ChatConversationScreenState();
}

class _ChatConversationScreenState extends ConsumerState<ChatConversationScreen> {
  final _controller = TextEditingController();
  late final ImagePicker _picker = widget.picker ?? ImagePicker();
  bool _sending = false;

  /// Foto escolhida e ainda não enviada (uma por mensagem, como na API).
  ({String name, String mime, Uint8List bytes})? _photo;

  /// Id da foto já enviada: se a mensagem falhar, não sobe de novo.
  String? _uploadedPhotoId;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Future<void> _pickPhoto() async {
    // Enquanto envia, a foto em curso não troca (o id enviado tem de ser o da prévia).
    if (_sending) return;
    final l10n = AppLocalizations.of(context)!;
    final source = await showModalBottomSheet<ImageSource>(
      context: context,
      useSafeArea: true,
      builder: (context) => Padding(
        padding: const EdgeInsets.symmetric(vertical: ArahSpace.md),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            for (final (value, label, symbol) in [
              (ImageSource.gallery, l10n.chatPickPhoto, 'image'),
              (ImageSource.camera, l10n.mediaTakePhoto, 'photo_camera'),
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
    if (source == null || !mounted) return;
    try {
      final file = await _picker.pickImage(source: source, imageQuality: 85, maxWidth: 2000);
      if (file == null) return;
      final bytes = await file.readAsBytes();
      final mime = (file.mimeType ?? '').trim().isNotEmpty ? file.mimeType!.trim() : guessMediaMime(file.name, video: false);
      if (!mounted || _sending) return;
      setState(() {
        _photo = (name: file.name.isEmpty ? 'foto.jpg' : file.name, mime: mime, bytes: bytes);
        _uploadedPhotoId = null;
      });
    } catch (_) {
      // Sem permissão ou câmera: nada a fazer além de não pôr a foto.
    }
  }

  Future<void> _send() async {
    if (_sending) return;
    final photo = _photo;
    // O texto é lido antes do envio da foto: o que for digitado durante o upload fica para a próxima mensagem.
    final text = _controller.text;
    if (text.trim().isEmpty && photo == null) return;
    setState(() => _sending = true);
    try {
      String? mediaId;
      if (photo != null) {
        mediaId = _uploadedPhotoId ??= await ref.read(mediaRepositoryProvider).uploadFile(
              fileName: photo.name,
              mimeType: photo.mime,
              bytes: photo.bytes,
            );
      }
      await ref.read(chatConversationProvider(widget.conversationId).notifier).send(text, mediaId: mediaId);
      // Só limpa se ninguém digitou nada novo enquanto enviava.
      if (_controller.text == text) _controller.clear();
      if (mounted) {
        setState(() {
          _photo = null;
          _uploadedPhotoId = null;
        });
      }
    } catch (e) {
      if (mounted) {
        final l10n = AppLocalizations.of(context)!;
        showErrorSnackBar(
          context,
          e is ApiException ? e.userMessage : l10n.errorSendMessage,
        );
      }
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final state = ref.watch(chatConversationProvider(widget.conversationId));
    // Sessão restaurada não traz o usuário: o id vem do token.
    final currentUserId = ref.watch(currentUserIdProvider);
    final timeFormat = DateFormat.Hm(Localizations.localeOf(context).toLanguageTag());

    final Widget messages;
    if (state.isLoading && state.messages.isEmpty) {
      messages = const Center(child: CircularProgressIndicator());
    } else if (state.error != null && state.messages.isEmpty) {
      // Falha ao carregar não é conversa vazia: "Diga olá" esconderia mensagens que existem.
      final error = state.error;
      messages = ArahPageMessage(
        child: ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoadConversations,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.read(chatConversationProvider(widget.conversationId).notifier).refresh(),
        ),
      );
    } else if (state.messages.isEmpty) {
      messages = ArahPageMessage(
        child: ArahEmptyState(symbol: 'forum', title: l10n.chatEmpty),
      );
    } else {
      messages = ListView.builder(
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.sm, ArahSpace.page, ArahSpace.md),
        itemCount: state.messages.length,
        itemBuilder: (context, index) {
          final msg = state.messages[index];
          final isMine = currentUserId != null &&
              currentUserId.isNotEmpty &&
              msg.senderUserId == currentUserId;
          final url = msg.mediaUrl;
          // Em canal e grupo, o nome aparece no começo de cada sequência de quem não sou eu
          // (na conversa direta, o nome já é o título).
          final name = msg.senderName;
          final showName = !isMine &&
              name != null &&
              name != widget.title &&
              (index == 0 || state.messages[index - 1].senderUserId != msg.senderUserId);
          final bubble = ArahMessageBubble(
            key: ValueKey('chat-message-${msg.id}'),
            text: msg.text,
            mine: isMine,
            time: timeFormat.format(msg.createdAtUtc.toLocal()),
            media: url == null
                ? null
                : Semantics(
                    button: true,
                    label: l10n.chatPhoto,
                    child: GestureDetector(
                      onTap: () => openMediaViewer(context, [MediaItem(id: url, url: url)]),
                      child: ClipRRect(
                        borderRadius: BorderRadius.circular(ArahRadius.icon),
                        child: SizedBox(width: 220, height: 165, child: MediaImage(url: url)),
                      ),
                    ),
                  ),
          );
          if (!showName) return bubble;
          return Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Padding(
                key: ValueKey('chat-sender-${msg.id}'),
                padding: const EdgeInsets.only(left: ArahSpace.xs, top: ArahSpace.sm, bottom: 2),
                child: Text(name, style: context.type.meta),
              ),
              bubble,
            ],
          );
        },
      );
    }

    return ArahPage(
      title: widget.title ?? l10n.conversation,
      body: Column(
        children: [
          Expanded(child: messages),
          if (_photo != null)
            Padding(
              key: const ValueKey('chat-photo-preview'),
              padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.sm, ArahSpace.page, 0),
              child: Row(
                children: [
                  ClipRRect(
                    borderRadius: BorderRadius.circular(ArahRadius.icon),
                    child: Image.memory(_photo!.bytes, width: 64, height: 64, fit: BoxFit.cover),
                  ),
                  const SizedBox(width: ArahSpace.sm),
                  Expanded(child: Text(l10n.chatPhotoReady, style: context.type.caption)),
                  IconButton(
                    key: const ValueKey('chat-photo-remove'),
                    tooltip: l10n.chatPhotoRemove,
                    onPressed: _sending ? null : () => setState(() => _photo = null),
                    icon: ArahMaterialSymbol('close', size: 20, color: context.appColors.onSurface),
                  ),
                ],
              ),
            ),
          ArahComposer(
            controller: _controller,
            hint: l10n.messageHint,
            sendLabel: l10n.send,
            sending: _sending,
            onSend: _send,
            leading: IconButton(
              key: const ValueKey('chat-attach'),
              tooltip: l10n.chatAttachPhoto,
              onPressed: _sending ? null : _pickPhoto,
              icon: ArahMaterialSymbol('add_a_photo', size: 22, color: context.appColors.primary),
            ),
          ),
        ],
      ),
    );
  }
}
