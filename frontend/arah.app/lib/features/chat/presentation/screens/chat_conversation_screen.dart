import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../providers/chat_provider.dart';

class ChatConversationScreen extends ConsumerStatefulWidget {
  const ChatConversationScreen({super.key, required this.conversationId, this.title});

  final String conversationId;
  final String? title;

  @override
  ConsumerState<ChatConversationScreen> createState() => _ChatConversationScreenState();
}

class _ChatConversationScreenState extends ConsumerState<ChatConversationScreen> {
  final _controller = TextEditingController();
  bool _sending = false;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    if (_sending) return;
    setState(() => _sending = true);
    try {
      await ref.read(chatConversationProvider(widget.conversationId).notifier).send(_controller.text);
      _controller.clear();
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
          return ArahMessageBubble(
            text: msg.text,
            mine: isMine,
            time: timeFormat.format(msg.createdAtUtc.toLocal()),
          );
        },
      );
    }

    return ArahPage(
      title: widget.title ?? l10n.conversation,
      body: Column(
        children: [
          Expanded(child: messages),
          ArahComposer(
            controller: _controller,
            hint: l10n.messageHint,
            sendLabel: l10n.send,
            sending: _sending,
            onSend: _send,
          ),
        ],
      ),
    );
  }
}
