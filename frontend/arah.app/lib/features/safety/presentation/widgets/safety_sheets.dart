import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../../chat/presentation/providers/chat_provider.dart';
import '../../../profile/presentation/person_route.dart';
import '../../data/safety_repository.dart';
import '../providers/safety_providers.dart';

/// Conteúdo das funções da comunidade que pode ser denunciado pelo "⋯":
/// [kind] é o tipo na API (`demand`, `stay-listing`, `group-buy`, `delivery`)
/// e [label] o texto da opção ("Denunciar hospedagem").
class ContentReportTarget {
  const ContentReportTarget({required this.kind, required this.id, required this.label});

  final String kind;
  final String id;
  final String label;
}

/// Ações sobre um conteúdo de outra pessoa (post ou comentário): denunciar o
/// conteúdo, denunciar a pessoa, bloquear. [onDelete] aparece quando o
/// conteúdo pode ser apagado por quem está vendo.
Future<void> showContentActionsSheet(
  BuildContext context,
  WidgetRef ref, {
  String? postId,
  String? authorId,
  String? authorName,
  VoidCallback? onDelete,
  VoidCallback? onBlocked,
  bool showProfile = true,
  bool allowMessage = true,
  ContentReportTarget? contentReport,
}) {
  final l10n = AppLocalizations.of(context)!;
  final me = ref.read(currentUserIdProvider);
  final author = authorId?.trim() ?? '';
  final isOther = author.isNotEmpty && author != me;
  final name = (authorName?.trim().isNotEmpty ?? false)
      ? authorName!.trim()
      : l10n.someone;
  final colors = context.appColors;

  Widget row(String symbol, String label, VoidCallback onTap,
          {bool danger = false}) =>
      ListTile(
        leading: ArahMaterialSymbol(symbol,
            size: 22, color: danger ? colors.error : colors.onSurfaceVariant),
        title: Text(label,
            style: danger
                ? context.type.body.copyWith(color: colors.error)
                : context.type.body),
        onTap: onTap,
      );

  return showModalBottomSheet<void>(
    context: context,
    useSafeArea: true,
    builder: (ctx) => SafeArea(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (onDelete != null)
            row('close', l10n.deletePost, () {
              Navigator.pop(ctx);
              onDelete();
            }, danger: true),
          if (isOther && showProfile)
            row('person', l10n.viewProfileOf(name), () {
              Navigator.pop(ctx);
              context.push(personProfileRoute(author, name: name));
            }),
          if (isOther && allowMessage)
            row('forum', l10n.sendMessageTo(name), () {
              Navigator.pop(ctx);
              openDirectMessage(context, ref, userId: author, displayName: name);
            }),
          if (postId != null && postId.isNotEmpty && isOther)
            row('flag', l10n.reportPost, () {
              Navigator.pop(ctx);
              showReportSheet(
                context,
                submit: (reason, details) => ref
                    .read(safetyRepositoryProvider)
                    .reportPost(postId, reason: reason, details: details),
              );
            }),
          if (contentReport != null && isOther)
            row('flag', contentReport.label, () {
              Navigator.pop(ctx);
              showReportSheet(
                context,
                submit: (reason, details) => ref.read(safetyRepositoryProvider).reportContent(
                      contentReport.kind,
                      contentReport.id,
                      reason: reason,
                      details: details,
                    ),
              );
            }),
          if (isOther)
            row('flag', l10n.reportUser(name), () {
              Navigator.pop(ctx);
              showReportSheet(
                context,
                submit: (reason, details) => ref
                    .read(safetyRepositoryProvider)
                    .reportUser(author, reason: reason, details: details),
              );
            }),
          if (isOther)
            row('block', l10n.blockUser(name), () {
              Navigator.pop(ctx);
              confirmBlockUser(context, ref,
                  userId: author, displayName: name, onBlocked: onBlocked);
            }, danger: true),
        ],
      ),
    ),
  );
}

/// Abre a conversa direta com a pessoa (criando se for a primeira vez).
Future<void> openDirectMessage(
  BuildContext context,
  WidgetRef ref, {
  required String userId,
  required String displayName,
}) async {
  final l10n = AppLocalizations.of(context)!;
  try {
    final conversationId =
        await ref.read(chatListProvider.notifier).openDirect(userId);
    if (!context.mounted) return;
    context.push('/chat/$conversationId?title=${Uri.encodeComponent(displayName)}');
  } catch (e) {
    if (!context.mounted) return;
    final server = e is ApiException ? e.serverError ?? '' : '';
    showErrorSnackBar(
      context,
      server.contains('disabled') ? l10n.directDisabled : l10n.directOpenError,
    );
  }
}

/// Há alguma ação a oferecer para este conteúdo?
bool hasContentActions(WidgetRef ref,
    {String? authorId, bool canDelete = false}) {
  if (canDelete) return true;
  final author = authorId?.trim() ?? '';
  return author.isNotEmpty && author != ref.read(currentUserIdProvider);
}

/// Confirma e bloqueia; avisa o resultado.
Future<void> confirmBlockUser(
  BuildContext context,
  WidgetRef ref, {
  required String userId,
  required String displayName,
  VoidCallback? onBlocked,
}) async {
  final l10n = AppLocalizations.of(context)!;
  final confirmed = await showDialog<bool>(
    context: context,
    builder: (ctx) => AlertDialog(
      title: Text(l10n.blockUserTitle(displayName)),
      content: Text(l10n.blockUserBody),
      actions: [
        TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: Text(l10n.cancel)),
        FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(l10n.block)),
      ],
    ),
  );
  if (confirmed != true || !context.mounted) return;
  try {
    await ref
        .read(blockedUsersProvider.notifier)
        .block(BlockedUser(userId: userId, displayName: displayName));
    if (!context.mounted) return;
    showSuccessSnackBar(context, l10n.blockedUser(displayName));
    onBlocked?.call();
  } catch (_) {
    if (context.mounted) showErrorSnackBar(context, l10n.blockError);
  }
}

/// Folha de denúncia: motivo + detalhes opcionais. [submit] faz a chamada.
Future<void> showReportSheet(
  BuildContext context, {
  required Future<ReportOutcome> Function(ReportReason reason, String? details)
      submit,
}) {
  return showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    builder: (_) => ReportSheet(submit: submit),
  );
}

class ReportSheet extends StatefulWidget {
  const ReportSheet({super.key, required this.submit});

  final Future<ReportOutcome> Function(ReportReason reason, String? details)
      submit;

  @override
  State<ReportSheet> createState() => _ReportSheetState();
}

class _ReportSheetState extends State<ReportSheet> {
  ReportReason? _reason;
  final _details = TextEditingController();
  bool _sending = false;

  @override
  void dispose() {
    _details.dispose();
    super.dispose();
  }

  static String labelFor(AppLocalizations l10n, ReportReason reason) =>
      switch (reason) {
        ReportReason.spam => l10n.reportReasonSpam,
        ReportReason.harassment => l10n.reportReasonHarassment,
        ReportReason.hate => l10n.reportReasonHate,
        ReportReason.misinformation => l10n.reportReasonMisinformation,
        ReportReason.inappropriate => l10n.reportReasonInappropriate,
        ReportReason.other => l10n.reportReasonOther,
      };

  Future<void> _send() async {
    final reason = _reason;
    if (reason == null) return;
    final l10n = AppLocalizations.of(context)!;
    final messenger = ScaffoldMessenger.of(context);
    final navigator = Navigator.of(context);
    setState(() => _sending = true);
    try {
      final outcome = await widget.submit(reason, _details.text);
      if (!mounted) return;
      navigator.pop();
      messenger.showSnackBar(SnackBar(
        behavior: SnackBarBehavior.floating,
        content: Text(outcome == ReportOutcome.alreadyReported
            ? l10n.reportAlreadySent
            : l10n.reportSent),
      ));
    } catch (_) {
      if (!mounted) return;
      setState(() => _sending = false);
      showErrorSnackBar(context, l10n.reportError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final inset = MediaQuery.viewInsetsOf(context).bottom;
    return Padding(
      padding: EdgeInsets.only(bottom: inset),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.reportTitle, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.xs),
          Text(l10n.reportSubtitle, style: context.type.bodySm),
          const SizedBox(height: ArahSpace.lg),
          for (final reason in ReportReason.values) ...[
            ArahPollOption(
              label: labelFor(l10n, reason),
              selected: _reason == reason,
              onTap: _sending ? null : () => setState(() => _reason = reason),
            ),
            const SizedBox(height: ArahSpace.sm),
          ],
          const SizedBox(height: ArahSpace.sm),
          TextField(
            controller: _details,
            enabled: !_sending,
            minLines: 2,
            maxLines: 5,
            maxLength: SafetyRepository.maxDetailsLength,
            decoration: InputDecoration(
              hintText: l10n.reportDetailsHint,
              counterText: '',
            ),
          ),
          const SizedBox(height: ArahSpace.lg),
          ArahButton(
            label: l10n.reportSubmit,
            symbol: 'flag',
            expand: true,
            loading: _sending,
            onPressed: _reason == null || _sending ? null : _send,
          ),
        ],
      ),
    );
  }
}


/// "⋯" no topo do detalhe de um conteúdo das funções da comunidade: denunciar
/// o conteúdo, ver o perfil, mandar mensagem, denunciar e bloquear quem publicou.
/// Não aparece para quem publicou.
class ContentMoreButton extends ConsumerWidget {
  const ContentMoreButton({
    super.key,
    required this.report,
    required this.authorId,
    required this.authorName,
    this.onBlocked,
  });

  final ContentReportTarget report;
  final String authorId;
  final String authorName;
  final VoidCallback? onBlocked;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final me = ref.watch(currentUserIdProvider);
    if (authorId.isEmpty || authorId == me) return const SizedBox.shrink();
    return IconButton(
      icon: Icon(Icons.more_horiz, color: context.appColors.onSurfaceVariant),
      tooltip: AppLocalizations.of(context)!.moreActions,
      onPressed: () => showContentActionsSheet(
        context,
        ref,
        authorId: authorId,
        authorName: authorName,
        contentReport: report,
        onBlocked: onBlocked,
      ),
    );
  }
}
