import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_brand_header.dart';
import '../../../../core/widgets/profile_skeleton.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../../membership/presentation/providers/membership_provider.dart';
import '../../../territories/presentation/widgets/territory_indicator_bar.dart';
import '../../data/models/me_profile.dart';
import '../providers/me_profile_provider.dart';
import '../widgets/interests_sheet.dart';
import '../widgets/preferences_sheet.dart';
import '../widgets/profile_stats_row.dart';

/// Perfil: dados do usuário via BFF me/profile; edição (nome, bio) em bottom sheet.
/// Usada apenas como conteúdo de aba do MainShell (sem Scaffold próprio).
class ProfileScreen extends ConsumerWidget {
  const ProfileScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final auth = ref.watch(authStateProvider);
    final session = auth.valueOrNull;

    if (session == null) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(ArahSpace.xl),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              ArahBrandHeader(
                subtitle: l10n.enterToAccess,
                size: ArahBrandHeaderSize.medium,
              ),
              const SizedBox(height: ArahSpace.xl),
              ArahButton(
                label: l10n.login,
                symbol: 'login',
                onPressed: () => context.push('/login'),
              ),
            ],
          ),
        ),
      );
    }

    final profileAsync = ref.watch(meProfileProvider);

    // skipError: se um recarregamento falhar, continua mostrando o último
    // perfil carregado em vez de trocar a aba por uma tela de erro.
    return profileAsync.when(
      skipError: true,
      data: (profile) => _ProfileBody(
        profile: profile,
        onEditTap: () => _showEditProfileSheet(context, ref, profile),
        onSettings: () => _showSettingsSheet(context),
        onInterests: () => _showInterestsSheet(context),
        onLogout: () async {
          await ref.read(authStateProvider.notifier).logout();
          if (context.mounted) context.go('/login');
        },
      ),
      loading: () => const SingleChildScrollView(child: ProfileSkeleton()),
      // Sem perfil, as configurações (preferências, interesses, território)
      // continuam acessíveis.
      error: (err, _) => Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          ArahErrorState(
            message: err is ApiException ? err.userMessage : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: () => ref.invalidate(meProfileProvider),
          ),
          ArahButton(
            label: l10n.settings,
            symbol: 'settings',
            kind: ArahButtonKind.ghost,
            onPressed: () => _showSettingsSheet(context),
          ),
        ],
      ),
    );
  }

  void _showInterestsSheet(BuildContext context) {
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => const InterestsSheet(),
    );
  }

  void _showSettingsSheet(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    void open(BuildContext ctx, VoidCallback action) {
      Navigator.of(ctx).pop();
      action();
    }

    showModalBottomSheet<void>(
      context: context,
      builder: (ctx) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.symmetric(vertical: ArahSpace.md),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              ListTile(
                leading: const ArahMaterialSymbol('landscape', size: 22, color: ArahColors.canopy),
                title: Text(l10n.myTerritory),
                onTap: () => open(ctx,
                    () => TerritoryIndicatorBar.showTerritorySelectorSheet(context)),
              ),
              ListTile(
                leading: const ArahMaterialSymbol('interests', size: 22, color: ArahColors.canopy),
                title: Text(l10n.myInterests),
                onTap: () => open(ctx, () => _showInterestsSheet(context)),
              ),
              ListTile(
                leading: const ArahMaterialSymbol('notifications', size: 22, color: ArahColors.canopy),
                title: Text(l10n.notificationPreferences),
                onTap: () => open(
                  ctx,
                  () => showModalBottomSheet<void>(
                    context: context,
                    isScrollControlled: true,
                    useSafeArea: true,
                    builder: (_) => const PreferencesSheet(),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  void _showEditProfileSheet(BuildContext context, WidgetRef ref, MeProfile profile) {
    final displayNameController = TextEditingController(text: profile.displayName);
    final bioController = TextEditingController(text: profile.bio ?? '');

    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(AppConstants.radiusLg)),
      ),
      builder: (ctx) => Padding(
        padding: EdgeInsets.only(
          bottom: MediaQuery.of(ctx).viewInsets.bottom,
          left: AppConstants.spacingLg,
          right: AppConstants.spacingLg,
          top: AppConstants.spacingMd,
        ),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Center(
              child: Container(
                width: AppConstants.avatarSizeSm,
                height: AppConstants.spacingXs,
                margin: const EdgeInsets.only(bottom: AppConstants.spacingMd),
                decoration: BoxDecoration(
                  color: Theme.of(ctx).colorScheme.onSurfaceVariant.withValues(alpha: 0.4),
                  borderRadius: BorderRadius.circular(2),
                ),
              ),
            ),
            Text(
              AppLocalizations.of(ctx)!.editProfile,
              style: Theme.of(ctx).textTheme.titleLarge,
            ),
            const SizedBox(height: AppConstants.spacingMd),
            TextField(
              controller: displayNameController,
              decoration: InputDecoration(
                labelText: AppLocalizations.of(ctx)!.name,
              ),
              textCapitalization: TextCapitalization.words,
            ),
            const SizedBox(height: AppConstants.spacingMd),
            TextField(
              controller: bioController,
              decoration: InputDecoration(
                labelText: AppLocalizations.of(ctx)!.bioOptional,
                alignLabelWithHint: true,
              ),
              maxLines: 3,
            ),
            const SizedBox(height: AppConstants.spacingLg),
            FilledButton(
              onPressed: () async {
                final repo = ref.read(meProfileRepositoryProvider);
                final name = displayNameController.text.trim();
                if (name.isEmpty) {
                  if (ctx.mounted) showErrorSnackBar(ctx, AppLocalizations.of(ctx)!.nameRequired);
                  return;
                }
                try {
                  await repo.updateDisplayName(name);
                  await repo.updateBio(
                    bioController.text.trim().isEmpty ? null : bioController.text.trim(),
                  );
                  if (ctx.mounted) {
                    ref.invalidate(meProfileProvider);
                    Navigator.of(ctx).pop();
                    showSuccessSnackBar(ctx, AppLocalizations.of(ctx)!.profileUpdated);
                  }
                } catch (e) {
                  if (ctx.mounted) {
                    showErrorSnackBar(
                      ctx,
                      e is ApiException
                          ? e.userMessage
                          : AppLocalizations.of(ctx)!.errorLoad,
                    );
                  }
                }
              },
              child: Text(AppLocalizations.of(ctx)!.save),
            ),
          ],
        ),
      ),
    );
  }
}

class _ProfileBody extends ConsumerWidget {
  const _ProfileBody({
    required this.profile,
    required this.onEditTap,
    required this.onSettings,
    required this.onInterests,
    required this.onLogout,
  });

  final MeProfile profile;
  final VoidCallback onEditTap;
  final VoidCallback onSettings;
  final VoidCallback onInterests;
  final VoidCallback onLogout;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final membership = ref.watch(membershipProvider).membership;
    final role = membership?.role ?? 'VISITOR';
    final isVisitor =
        ArahRoleBadge.kindFrom(role) == ArahRoleKind.visitor;
    // Lista viva (atualiza ao editar no sheet); o perfil é o valor inicial.
    final interests =
        ref.watch(meInterestsProvider).valueOrNull ?? profile.interests;
    final avatarUrl = profile.avatarUrl;

    return ListView(
      padding: const EdgeInsets.fromLTRB(
          ArahSpace.page, 0, ArahSpace.page, 120),
      children: [
        Row(
          children: [
            ArahAvatar(
              name: profile.displayName,
              imageUrl: avatarUrl,
              size: 68,
              resident: !isVisitor,
            ),
            const SizedBox(width: 15),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(profile.displayName,
                      style: context.type.displayLg,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis),
                  const SizedBox(height: ArahSpace.xs),
                  ArahRoleBadge(role: role),
                ],
              ),
            ),
            ArahIconButton(
              symbol: 'edit',
              tooltip: l10n.editProfile,
              onPressed: onEditTap,
            ),
          ],
        ),
        if (profile.bio != null && profile.bio!.isNotEmpty) ...[
          const SizedBox(height: ArahSpace.lg),
          Text(profile.bio!,
              style: context.type.body
                  .copyWith(color: context.appColors.onSurfaceVariant)),
        ],
        const SizedBox(height: ArahSpace.lg),
        if (isVisitor) ...[
          ArahCard(
            tone: ArahCardTone.hi,
            padding: const EdgeInsets.all(14),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(l10n.residencyCta, style: context.type.bodySm),
                const SizedBox(height: 11),
                ArahButton(
                  label: l10n.confirmResidency,
                  symbol: 'how_to_reg',
                  size: ArahButtonSize.sm,
                  expand: true,
                  onPressed: () => context.push('/residency-journey'),
                ),
              ],
            ),
          ),
          const SizedBox(height: ArahSpace.lg),
        ],
        ProfileStatsRow(profile: profile, interestsCount: interests.length),
        const SizedBox(height: 18),
        ArahSectionLabel(l10n.myAccount, symbol: 'account_circle'),
        const SizedBox(height: 11),
        ArahGrid(children: [
          ArahToolTile(
            symbol: 'forum',
            label: l10n.messages,
            onTap: () => context.push('/chat'),
          ),
          ArahToolTile(
            symbol: 'group',
            label: l10n.connections,
            onTap: () => context.push('/connections'),
          ),
          ArahToolTile(
            symbol: 'storefront',
            label: l10n.myStore,
            badge: l10n.badgeNew,
            onTap: () => context.push('/marketplace'),
          ),
          ArahToolTile(
            symbol: 'cottage',
            label: l10n.membership,
            tone: ArahTone.event,
            onTap: () => context.push('/membership'),
          ),
          ArahToolTile(
            symbol: 'card_membership',
            label: l10n.subscriptions,
            tone: ArahTone.event,
            onTap: () => context.push('/subscriptions'),
          ),
          ArahToolTile(
            symbol: 'notifications',
            label: l10n.notifications,
            tone: ArahTone.event,
            onTap: () => context.push('/notifications'),
          ),
          if (ArahRoleBadge.kindFrom(role) == ArahRoleKind.curator)
            ArahToolTile(
              symbol: 'shield_person',
              label: l10n.moderation,
              tone: ArahTone.alert,
              onTap: () => context.push('/moderation'),
            ),
          ArahToolTile(
            symbol: 'settings',
            label: l10n.settings,
            tone: ArahTone.neutral,
            onTap: onSettings,
          ),
        ]),
        const SizedBox(height: 22),
        ArahSectionLabel(l10n.myInterests, symbol: 'interests'),
        const SizedBox(height: ArahSpace.xs),
        Text(l10n.myInterestsHint, style: context.type.meta),
        const SizedBox(height: 11),
        Wrap(
          spacing: ArahSpace.sm,
          runSpacing: 0,
          children: [
            for (final interest in interests)
              ArahChip(label: interest, active: true, symbol: 'check', onTap: onInterests),
            ArahChip(label: l10n.editInterests, symbol: 'add', onTap: onInterests),
          ],
        ),
        const SizedBox(height: 22),
        ArahButton(
          label: l10n.logout,
          symbol: 'logout',
          kind: ArahButtonKind.dark,
          expand: true,
          onPressed: onLogout,
        ),
      ],
    );
  }
}
