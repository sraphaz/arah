import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/arah_brand_header.dart';
import '../../../../core/widgets/profile_skeleton.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../../membership/presentation/providers/membership_provider.dart';
import '../../../membership/presentation/providers/residency_requests_provider.dart';
import '../../data/models/me_profile.dart';
import '../providers/me_profile_provider.dart';
import '../widgets/edit_profile_sheet.dart';
import '../widgets/interests_sheet.dart';
import '../widgets/profile_stats_row.dart';
import '../widgets/welcome_steps.dart';

/// Perfil: dados do usuário via BFF me/profile; edição (foto, nome, bio) em bottom sheet.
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
        onEditTap: () => showEditProfileSheet(context, profile),
        onSettings: () => context.push('/settings'),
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
            onPressed: () => context.push('/settings'),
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
    // Curadoria é capacidade (isCurator), não papel: o papel da API é VISITOR ou RESIDENT.
    final isCurator = (membership?.isCurator ?? false) || ArahRoleBadge.kindFrom(role) == ArahRoleKind.curator;
    // Lista viva (atualiza ao editar no sheet); o perfil é o valor inicial.
    final interests =
        ref.watch(meInterestsProvider).valueOrNull ?? profile.interests;
    // Pedidos para morar que chegaram para mim (curadoria ou pessoa indicada).
    final residencyRequests = ref.watch(pendingResidencyRequestsCountProvider);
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
        if (isNewcomer(profile, DateTime.now()))
          WelcomeSteps(hasInterests: interests.isNotEmpty, onInterests: onInterests)
        else
          ProfileStatsRow(profile: profile, interestsCount: interests.length),
        const SizedBox(height: 18),
        ArahSectionLabel(l10n.myAccount, symbol: 'account_circle'),
        const SizedBox(height: 11),
        if (residencyRequests > 0) ...[
          ArahListItem(
            leading: const ArahIconTile(
                symbol: 'how_to_reg', tone: ArahTone.event, size: 38),
            title: l10n.residencyRequestsTitle,
            subtitle: l10n.residencyRequestsWaiting('$residencyRequests'),
            trailing: const ArahChevron(),
            onTap: () => context.push('/residency-requests'),
          ),
          const SizedBox(height: 11),
        ],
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
            symbol: 'shopping_basket',
            label: l10n.purchasesTitle,
            tone: ArahTone.event,
            onTap: () => context.push('/purchases'),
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
          if (isCurator)
            ArahToolTile(
              symbol: 'shield_person',
              label: l10n.moderation,
              tone: ArahTone.alert,
              onTap: () => context.push('/moderation'),
            ),
          if (isCurator)
            ArahToolTile(
              symbol: 'storefront',
              label: l10n.placeClaimsTitle,
              tone: ArahTone.alert,
              onTap: () => context.push('/place-claims'),
            ),
          if (isCurator)
            ArahToolTile(
              symbol: 'percent',
              label: l10n.territoryFeesTitle,
              tone: ArahTone.alert,
              onTap: () => context.push('/territory-fees'),
            ),
          ArahToolTile(
            symbol: 'bookmark',
            label: l10n.saved,
            onTap: () => context.push('/saved'),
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
