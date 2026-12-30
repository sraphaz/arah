import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:share_plus/share_plus.dart';

import '../../l10n/app_localizations.dart';
import '../design_system.dart';
import '../widgets/app_snackbar.dart';

/// Abre as opções de compartilhar do aparelho com o texto e o link. No computador, ou se o aparelho
/// não tiver a opção, copia e avisa. Devolve se a pessoa seguiu com o compartilhamento.
Future<bool> shareLink(BuildContext context, {required String text, required String link}) async {
  final l10n = AppLocalizations.of(context)!;
  final message = '${text.trim()}\n$link';
  final box = context.findRenderObject() as RenderBox?;
  final phone = defaultTargetPlatform == TargetPlatform.android || defaultTargetPlatform == TargetPlatform.iOS;
  if (phone) {
    try {
      final result = await Share.share(
        message,
        subject: text.trim(),
        // No iPad a folha precisa saber de onde sai.
        sharePositionOrigin: box == null || !box.hasSize ? null : box.localToGlobal(Offset.zero) & box.size,
      );
      if (result.status != ShareResultStatus.unavailable) return result.status == ShareResultStatus.success;
    } catch (_) {
      // Sem a opção no aparelho: copia, abaixo.
    }
  }
  await Clipboard.setData(ClipboardData(text: message));
  if (context.mounted) showSuccessSnackBar(context, l10n.shareLinkCopied);
  return true;
}

/// Botão de compartilhar do topo dos detalhes: mesmo ícone e lugar em todos.
class ShareLinkButton extends StatelessWidget {
  const ShareLinkButton({super.key, required this.text, required this.link});

  final String text;
  final String link;

  @override
  Widget build(BuildContext context) {
    return Builder(
      builder: (context) => IconButton(
        key: const Key('share-link'),
        tooltip: AppLocalizations.of(context)!.shareAction,
        icon: ArahMaterialSymbol('ios_share', size: 22, color: context.appColors.onSurface),
        onPressed: () => shareLink(context, text: text, link: link),
      ),
    );
  }
}
