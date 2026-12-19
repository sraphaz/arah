import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:qr_flutter/qr_flutter.dart';

import '../../../core/config/brand_config.dart';
import '../../../core/design_system.dart';
import '../../../core/providers/current_territory_name_provider.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../features/auth/presentation/providers/auth_state_provider.dart';
import '../../../l10n/app_localizations.dart';
import '../data/wallet.dart';
import '../../profile/presentation/providers/me_profile_provider.dart';
import 'wallet_providers.dart';
import 'wallet_widgets.dart';

/// Link que abre o Enviar já com quem vai receber escolhido (rota /wallet/send do app).
String walletReceiveLink({required String territoryId, required String userId, required String name}) =>
    Uri.parse(BrandConfig.siteUrl).replace(path: '/wallet/send', queryParameters: {
      'territory': territoryId,
      'to': userId,
      'name': name,
    }).toString();

/// Receber Aratá, como o `WalletReceiveJourney` do handoff: QR, quem recebe, carteira e saldo.
class WalletReceiveScreen extends ConsumerWidget {
  const WalletReceiveScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final territoryName = ref.watch(currentTerritoryNameProvider) ?? '';
    final userId = ref.watch(currentUserIdProvider) ?? '';
    // Sessão restaurada não traz o usuário: o nome vem do perfil.
    final sessionName = ref.watch(authStateProvider).valueOrNull?.user?.displayName ?? '';
    final name = sessionName.isNotEmpty ? sessionName : (ref.watch(meProfileProvider).valueOrNull?.displayName ?? '');
    final summaryAsync = ref.watch(walletSummaryProvider(territoryId));
    final summary = summaryAsync.valueOrNull ?? WalletSummary(territoryId: territoryId);
    final link = walletReceiveLink(territoryId: territoryId, userId: userId, name: name);
    final colors = context.appColors;

    return ArahPage(
      title: l10n.walletReceiveTitle(summary.currencyName),
      body: ArahPageList(
        gap: ArahSpace.md,
        children: [
          Text(l10n.walletReceiveLead, style: context.type.bodySm),
          ArahCard(
            padding: const EdgeInsets.all(ArahSpace.xl),
            child: Center(
              child: DecoratedBox(
                decoration: BoxDecoration(
                  color: colors.surface,
                  borderRadius: BorderRadius.circular(ArahRadius.card),
                  border: Border.all(color: colors.outlineSubtle),
                ),
                child: Padding(
                  padding: const EdgeInsets.all(ArahSpace.lg),
                  child: QrImageView(
                    data: link,
                    version: QrVersions.auto,
                    size: 200,
                    backgroundColor: colors.surface,
                    semanticsLabel: l10n.walletQrLabel,
                    eyeStyle: QrEyeStyle(eyeShape: QrEyeShape.square, color: colors.onSurface),
                    dataModuleStyle: QrDataModuleStyle(dataModuleShape: QrDataModuleShape.square, color: colors.onSurface),
                  ),
                ),
              ),
            ),
          ),
          ArahCard(
            padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.xs),
            child: Column(
              children: [
                WalletReviewRow(symbol: 'account_circle', label: l10n.walletReceiver, value: name.isEmpty ? l10n.someone : name),
                WalletReviewRow(
                  symbol: 'tag',
                  label: l10n.walletLabel,
                  value: territoryName.isEmpty ? summary.currencyName : '${summary.currencyName} · $territoryName',
                ),
                WalletReviewRow(
                  symbol: 'account_balance_wallet',
                  label: l10n.walletCurrentBalance,
                  // Saldo que não carregou não aparece como zero.
                  value: summaryAsync.hasValue ? formatArata(context, summary.balance, symbol: summary.currencySymbol) : '—',
                ),
              ],
            ),
          ),
          ArahButton(
            label: l10n.walletCopyLink,
            symbol: 'content_copy',
            kind: ArahButtonKind.secondary,
            expand: true,
            onPressed: () async {
              await Clipboard.setData(ClipboardData(text: link));
              if (context.mounted) showSuccessSnackBar(context, l10n.walletLinkCopied);
            },
          ),
        ],
      ),
    );
  }
}
