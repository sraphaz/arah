import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/connection_privacy.dart';
import '../providers/connection_privacy_provider.dart';

/// Privacidade das conexões: quem pode me adicionar, quem vê minhas conexões
/// e se elas aparecem no perfil. Cada escolha é gravada na hora.
class ConnectionPrivacyScreen extends ConsumerWidget {
  const ConnectionPrivacyScreen({super.key});

  static String addLabel(AppLocalizations l10n, WhoCanAddMe value) =>
      switch (value) {
        WhoCanAddMe.anyone => l10n.privacyAddAnyone,
        WhoCanAddMe.residentsOnly => l10n.privacyAddResidents,
        WhoCanAddMe.connectionsOnly => l10n.privacyAddConnections,
        WhoCanAddMe.disabled => l10n.privacyAddNobody,
      };

  static String seeLabel(AppLocalizations l10n, WhoCanSeeConnections value) =>
      switch (value) {
        WhoCanSeeConnections.onlyMe => l10n.privacySeeOnlyMe,
        WhoCanSeeConnections.myConnections => l10n.privacySeeConnections,
        WhoCanSeeConnections.territoryMembers => l10n.privacySeeTerritory,
        WhoCanSeeConnections.everyone => l10n.privacySeeEveryone,
      };

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final privacy = ref.watch(connectionPrivacyProvider);
    final notifier = ref.read(connectionPrivacyProvider.notifier);

    Future<void> save(ConnectionPrivacy next) async {
      try {
        await notifier.update(next);
      } catch (_) {
        if (context.mounted) showErrorSnackBar(context, l10n.privacySaveError);
      }
    }

    return ArahPage(
      title: l10n.connectionPrivacy,
      body: privacy.when(
        loading: () => const Center(child: ArahLoadingIndicator()),
        error: (_, __) => ArahErrorState(
          message: l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.load,
        ),
        data: (current) => ListView(
          padding: const EdgeInsets.fromLTRB(
              ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xxl),
          children: [
            ArahEyebrow(l10n.privacyWhoCanAddMe),
            const SizedBox(height: ArahSpace.md),
            for (final value in WhoCanAddMe.values) ...[
              ArahPollOption(
                label: addLabel(l10n, value),
                selected: current.whoCanAddMe == value,
                onTap: () => save(current.copyWith(whoCanAddMe: value)),
              ),
              const SizedBox(height: ArahSpace.sm),
            ],
            const SizedBox(height: ArahSpace.lg),
            ArahEyebrow(l10n.privacyWhoCanSee),
            const SizedBox(height: ArahSpace.md),
            for (final value in WhoCanSeeConnections.values) ...[
              ArahPollOption(
                label: seeLabel(l10n, value),
                selected: current.whoCanSeeConnections == value,
                onTap: () =>
                    save(current.copyWith(whoCanSeeConnections: value)),
              ),
              const SizedBox(height: ArahSpace.sm),
            ],
            const SizedBox(height: ArahSpace.lg),
            ArahCard(
              padding: const EdgeInsets.symmetric(
                  horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
              child: SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: Text(l10n.privacyShowInProfile, style: context.type.body),
                value: current.showConnectionsInProfile,
                onChanged: (value) =>
                    save(current.copyWith(showConnectionsInProfile: value)),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
