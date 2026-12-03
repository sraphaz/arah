import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../providers/legal_providers.dart';

/// Resumo do JSON exportado: tamanho legível e seções com contagem
/// ("posts (3)"). Sem JSON de objeto, devolve só o tamanho.
({String size, List<String> sections}) summarizeExport(String json) {
  final bytes = utf8.encode(json).length;
  final size = bytes < 1024
      ? '$bytes B'
      : bytes < 1024 * 1024
          ? '${(bytes / 1024).toStringAsFixed(1)} KB'
          : '${(bytes / (1024 * 1024)).toStringAsFixed(1)} MB';
  final sections = <String>[];
  try {
    final decoded = jsonDecode(json);
    if (decoded is Map) {
      for (final entry in decoded.entries) {
        final key = entry.key.toString();
        if (key.toLowerCase() == 'exportedatutc') continue;
        final value = entry.value;
        sections.add(value is List ? '$key (${value.length})' : key);
      }
    }
  } catch (_) {
    // Não é JSON de objeto: mostra só o tamanho.
  }
  return (size: size, sections: sections);
}

/// LGPD — exporta os dados: busca, resume e oferece copiar o JSON.
Future<void> exportMyData(BuildContext context, WidgetRef ref) async {
  final l10n = AppLocalizations.of(context)!;
  final navigator = Navigator.of(context, rootNavigator: true);
  // Progresso que nem o toque fora nem o "voltar" fecham; ao fim, sai só esta
  // rota (nunca a tela por baixo).
  final progress = DialogRoute<void>(
    context: context,
    barrierDismissible: false,
    builder: (_) => const PopScope(
      canPop: false,
      child: Center(child: CircularProgressIndicator()),
    ),
  );
  navigator.push(progress);
  void closeProgress() {
    if (progress.isActive) navigator.removeRoute(progress);
  }

  String json;
  try {
    json = await ref.read(legalRepositoryProvider).exportMyData();
  } catch (_) {
    closeProgress();
    if (context.mounted) showErrorSnackBar(context, l10n.exportError);
    return;
  }
  closeProgress();
  if (!context.mounted) return;
  final summary = summarizeExport(json);
  await showModalBottomSheet<void>(
    context: context,
    useSafeArea: true,
    builder: (ctx) => SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(l10n.exportReadyTitle, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.md),
            ArahNotice(
              symbol: 'verified_user',
              child: Text(l10n.exportReadyBody(
                summary.size,
                summary.sections.isEmpty ? '—' : summary.sections.join(', '),
              )),
            ),
            const SizedBox(height: ArahSpace.lg),
            ArahButton(
              label: l10n.exportCopy,
              symbol: 'content_copy',
              expand: true,
              onPressed: () async {
                try {
                  await Clipboard.setData(ClipboardData(text: json));
                } catch (_) {
                  // A folha fica aberta para tentar de novo.
                  if (ctx.mounted) showErrorSnackBar(ctx, l10n.exportCopyError);
                  return;
                }
                if (!ctx.mounted) return;
                Navigator.pop(ctx);
                if (context.mounted) {
                  showSuccessSnackBar(context, l10n.exportCopied);
                }
              },
            ),
          ],
        ),
      ),
    ),
  );
}

/// LGPD — exclui a conta depois de digitar a palavra de confirmação; em
/// seguida sai e volta ao login.
Future<void> deleteMyAccount(BuildContext context, WidgetRef ref) async {
  final l10n = AppLocalizations.of(context)!;
  final confirmed = await showDialog<bool>(
    context: context,
    builder: (_) => const DeleteAccountDialog(),
  );
  if (confirmed != true || !context.mounted) return;
  // Pegos antes da chamada: se a tela sair enquanto a exclusão roda, o logout
  // ainda acontece (o ref da tela já não poderia ser lido).
  final repository = ref.read(legalRepositoryProvider);
  final auth = ref.read(authStateProvider.notifier);
  try {
    await repository.deleteAccount();
  } catch (e) {
    if (!context.mounted) return;
    final server = e is ApiException ? e.serverError : null;
    showErrorSnackBar(context, server ?? l10n.deleteAccountError);
    return;
  }
  await auth.logout();
  if (!context.mounted) return;
  showSuccessSnackBar(context, l10n.deleteAccountDone);
  context.go('/login');
}

/// Confirmação forte: só habilita "Excluir conta" com a palavra digitada.
class DeleteAccountDialog extends StatefulWidget {
  const DeleteAccountDialog({super.key});

  @override
  State<DeleteAccountDialog> createState() => _DeleteAccountDialogState();
}

class _DeleteAccountDialogState extends State<DeleteAccountDialog> {
  final _controller = TextEditingController();

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    final word = l10n.deleteAccountConfirmWord;
    final matches =
        _controller.text.trim().toUpperCase() == word.toUpperCase();
    return AlertDialog(
      title: Text(l10n.deleteAccountTitle),
      content: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(l10n.deleteAccountBody),
          const SizedBox(height: ArahSpace.lg),
          TextField(
            controller: _controller,
            autofocus: true,
            textCapitalization: TextCapitalization.characters,
            decoration: InputDecoration(hintText: l10n.deleteAccountConfirmHint),
            onChanged: (_) => setState(() {}),
          ),
        ],
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context, false),
          child: Text(l10n.cancel),
        ),
        FilledButton(
          style: FilledButton.styleFrom(backgroundColor: colors.error),
          onPressed: matches ? () => Navigator.pop(context, true) : null,
          child: Text(l10n.deleteAccount),
        ),
      ],
    );
  }
}
