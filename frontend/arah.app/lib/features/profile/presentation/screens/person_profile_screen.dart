import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/profile_skeleton.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../../connections/presentation/providers/connection_privacy_provider.dart';
import '../../../safety/presentation/providers/safety_providers.dart';
import '../../../safety/presentation/widgets/safety_sheets.dart';
import '../../data/models/person_profile.dart';
import '../providers/person_profile_provider.dart';

export '../person_route.dart';

/// Perfil público de outra pessoa: quem é, o que já fez no território e
/// como falar com ela (mensagem, conexão, denunciar ou bloquear).
class PersonProfileScreen extends ConsumerWidget {
  const PersonProfileScreen({super.key, required this.userId, this.initialName});

  final String userId;
  final String? initialName;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(personProfileProvider(userId));
    final me = ref.watch(currentUserIdProvider);
    final isMe = me != null && me == userId;
    final name = async.valueOrNull?.displayName.isNotEmpty == true
        ? async.valueOrNull!.displayName
        : (initialName?.trim().isNotEmpty == true ? initialName!.trim() : l10n.someone);

    return ArahPage(
      title: l10n.personProfileTitle,
      actions: [
        if (!isMe)
          IconButton(
            icon: Icon(Icons.more_horiz, color: context.appColors.onSurfaceVariant),
            tooltip: l10n.moreActions,
            onPressed: () => showContentActionsSheet(
              context,
              ref,
              authorId: userId,
              authorName: name,
              showProfile: false,
              // Bloqueada: o menu também não oferece mensagem (denunciar e
              // bloquear continuam).
              allowMessage: !ref.read(blockedUserIdsProvider).contains(userId),
            ),
          ),
      ],
      body: async.when(
        data: (profile) => _PersonBody(profile: profile, isMe: isMe),
        loading: () => const SingleChildScrollView(child: ProfileSkeleton()),
        error: (error, _) {
          final status = error is ApiException ? error.statusCode : null;
          if (status == 403) {
            return ArahPageMessage(
              child: ArahEmptyState(
                symbol: 'lock',
                title: l10n.personProfilePrivate,
                description: l10n.personProfilePrivateHint(name),
              ),
            );
          }
          if (status == 404) {
            return ArahPageMessage(
              child: ArahEmptyState(
                symbol: 'person',
                title: l10n.personProfileNotFound,
              ),
            );
          }
          return ArahPageMessage(
            child: ArahErrorState(
              message: error is ApiException ? error.userMessage : l10n.errorLoad,
              retryLabel: l10n.tryAgain,
              onRetry: () => ref.invalidate(personProfileProvider(userId)),
            ),
          );
        },
      ),
    );
  }
}

class _PersonBody extends ConsumerWidget {
  const _PersonBody({required this.profile, required this.isMe});

  final PersonProfile profile;
  final bool isMe;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final locale = Localizations.localeOf(context).toLanguageTag();
    final name = profile.displayName.isNotEmpty ? profile.displayName : l10n.someone;
    final stats = ref.watch(personStatsProvider(profile.id)).valueOrNull;
    final blocked = ref.watch(blockedUserIdsProvider).contains(profile.id);
    final since = profile.memberSince;

    return ListView(
      padding: const EdgeInsets.fromLTRB(
          ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xxl),
      children: [
        Row(
          children: [
            ArahAvatar(name: name, imageUrl: profile.avatarUrl, size: 68),
            const SizedBox(width: 15),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(name,
                      style: context.type.displayLg,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis),
                  if (since != null) ...[
                    const SizedBox(height: ArahSpace.xs),
                    Text(
                      l10n.personMemberSince(
                          DateFormat.yMMMM(locale).format(since.toLocal())),
                      style: context.type.caption,
                    ),
                  ],
                ],
              ),
            ),
          ],
        ),
        if (profile.bio != null) ...[
          const SizedBox(height: ArahSpace.lg),
          Text(profile.bio!,
              style: context.type.body
                  .copyWith(color: context.appColors.onSurfaceVariant)),
        ],
        if (!isMe) ...[
          const SizedBox(height: ArahSpace.lg),
          if (blocked)
            ArahNotice(
              symbol: 'block',
              tone: ArahTone.danger,
              child: Text(l10n.personBlockedNotice(name)),
            )
          else
            _PersonActions(userId: profile.id, name: name),
        ],
        if (stats != null) ...[
          const SizedBox(height: ArahSpace.lg),
          Row(
            children: [
              Expanded(
                child: ArahStatCard(
                    value: '${stats.postsCreated}', label: l10n.profileStatPosts),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: ArahStatCard(
                    value: '${stats.eventsCreated + stats.eventsParticipated}',
                    label: l10n.personStatEvents),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: ArahStatCard(
                    value: '${stats.placesConfirmed}',
                    label: l10n.personStatPlaces),
              ),
              if (stats.connections != null) ...[
                const SizedBox(width: 10),
                Expanded(
                  child: ArahStatCard(
                      value: '${stats.connections}',
                      label: l10n.profileStatConnections),
                ),
              ],
            ],
          ),
        ],
        if (profile.interests.isNotEmpty) ...[
          const SizedBox(height: 18),
          ArahSectionLabel(l10n.profileStatInterests, symbol: 'interests'),
          const SizedBox(height: 11),
          Wrap(
            spacing: ArahSpace.sm,
            runSpacing: ArahSpace.sm,
            children: [
              for (final interest in profile.interests)
                ArahChip(label: interest),
            ],
          ),
        ],
      ],
    );
  }
}

/// Mandar mensagem e pedir conexão.
class _PersonActions extends ConsumerStatefulWidget {
  const _PersonActions({required this.userId, required this.name});

  final String userId;
  final String name;

  @override
  ConsumerState<_PersonActions> createState() => _PersonActionsState();
}

class _PersonActionsState extends ConsumerState<_PersonActions> {
  bool _sending = false;

  Future<void> _connect() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = true);
    try {
      await ref.read(connectionsRepositoryProvider).sendRequest(
            targetUserId: widget.userId,
            territoryId: ref.read(selectedTerritoryIdValueProvider),
          );
      ref.invalidate(personConnectionProvider(widget.userId));
      if (mounted) showSuccessSnackBar(context, l10n.personConnectSent(widget.name));
    } catch (e) {
      if (mounted) {
        showErrorSnackBar(
            context, e is ApiException ? e.userMessage : l10n.personConnectError);
      }
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final connectionAsync = ref.watch(personConnectionProvider(widget.userId));
    // Sem a lista de conexões, ainda dá para pedir: a API recusa se já existir.
    final connection = connectionAsync.hasError
        ? PersonConnection.none
        : connectionAsync.valueOrNull;

    final Widget connectButton = switch (connection) {
      PersonConnection.connected => ArahButton(
          label: l10n.personConnected,
          symbol: 'group',
          kind: ArahButtonKind.secondary,
          expand: true,
          onPressed: null,
        ),
      PersonConnection.requestSent => ArahButton(
          label: l10n.personRequestSent,
          symbol: 'schedule',
          kind: ArahButtonKind.secondary,
          expand: true,
          onPressed: null,
        ),
      PersonConnection.requestReceived => ArahButton(
          label: l10n.personRequestReceived,
          symbol: 'group_add',
          kind: ArahButtonKind.secondary,
          expand: true,
          onPressed: () async {
            await context.push('/connections');
            if (!mounted) return;
            // Na volta, o pedido pode ter sido aceito ou recusado.
            ref.invalidate(personConnectionProvider(widget.userId));
            // Virou conexão: o número de conexões pode passar a aparecer.
            ref.invalidate(personStatsProvider(widget.userId));
          },
        ),
      _ => ArahButton(
          label: l10n.personConnect,
          symbol: 'group_add',
          kind: ArahButtonKind.secondary,
          expand: true,
          loading: _sending,
          onPressed: connection == null || _sending ? null : _connect,
        ),
    };

    return Row(
      children: [
        Expanded(
          child: ArahButton(
            label: l10n.personSendMessage,
            symbol: 'forum',
            expand: true,
            onPressed: () => openDirectMessage(context, ref,
                userId: widget.userId, displayName: widget.name),
          ),
        ),
        const SizedBox(width: 10),
        Expanded(child: connectButton),
      ],
    );
  }
}
