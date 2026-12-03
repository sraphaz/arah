import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../providers/safety_providers.dart';

/// Contas bloqueadas neste aparelho, com "Desbloquear".
class BlockedUsersScreen extends ConsumerWidget {
  const BlockedUsersScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final blocked = ref.watch(blockedUsersProvider);

    Future<void> unblock(BlockedUser user) async {
      try {
        await ref.read(blockedUsersProvider.notifier).unblock(user.userId);
        if (context.mounted) {
          showSuccessSnackBar(context, l10n.unblockedUser(_name(l10n, user)));
        }
      } catch (_) {
        if (context.mounted) showErrorSnackBar(context, l10n.unblockError);
      }
    }

    return ArahPage(
      title: l10n.blockedAccounts,
      body: blocked.isEmpty
          ? ArahEmptyState(symbol: 'block', title: l10n.blockedAccountsEmpty)
          : ListView.separated(
              padding: const EdgeInsets.fromLTRB(
                  ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xxl),
              itemCount: blocked.length,
              separatorBuilder: (_, __) => const SizedBox(height: ArahSpace.sm),
              itemBuilder: (_, i) {
                final user = blocked[i];
                return ArahListItem(
                  leading: ArahAvatar(name: _name(l10n, user), size: 42),
                  title: _name(l10n, user),
                  trailing: ArahButton(
                    label: l10n.unblock,
                    kind: ArahButtonKind.secondary,
                    size: ArahButtonSize.sm,
                    onPressed: () => unblock(user),
                  ),
                );
              },
            ),
    );
  }

  static String _name(AppLocalizations l10n, BlockedUser user) =>
      user.displayName.isEmpty ? l10n.someone : user.displayName;
}
