import 'package:flutter/material.dart';

import '../../../core/links/app_links.dart';
import '../../../core/links/share_link.dart';
import '../../../l10n/app_localizations.dart';

/// Convite com o link que abre o Arah já neste território.
Future<void> inviteNeighbors(BuildContext context, {required String territoryId, required String territoryName}) {
  return shareLink(
    context,
    text: AppLocalizations.of(context)!.inviteNeighborsText(territoryName),
    link: territoryLink(territoryId),
  );
}
