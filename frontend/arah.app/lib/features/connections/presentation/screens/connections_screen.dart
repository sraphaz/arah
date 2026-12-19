import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/design_system.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../data/models/connection_item.dart';
import '../../data/models/connection_user.dart';
import '../providers/connections_provider.dart';

/// Círculo de amigos: conexões aceitas, pendentes e busca para enviar solicitação.
class ConnectionsScreen extends ConsumerWidget {
  const ConnectionsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final state = ref.watch(connectionsProvider);
    final notifier = ref.read(connectionsProvider.notifier);

    return ArahPage(
      title: l10n.connections,
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _openSearchSheet(context, ref),
        icon: const Icon(Icons.person_add_outlined),
        label: Text(l10n.add),
      ),
      body: RefreshIndicator(
        onRefresh: () => notifier.refresh(),
        child: _buildBody(context, state, notifier),
      ),
    );
  }

  Future<void> _openSearchSheet(BuildContext context, WidgetRef ref) async {
    final l10n = AppLocalizations.of(context)!;
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (ctx) => _ConnectionSearchSheet(
        onRequest: (userId) async {
          try {
            await ref.read(connectionsProvider.notifier).sendRequest(userId);
            if (ctx.mounted) {
              showSuccessSnackBar(ctx, l10n.requestSent);
              Navigator.pop(ctx);
            }
          } catch (e) {
            if (ctx.mounted) {
              showErrorSnackBar(
                ctx,
                e is ApiException ? e.userMessage : l10n.errorSendRequest,
              );
            }
          }
        },
      ),
    );
  }

  Widget _buildBody(BuildContext context, ConnectionsState state, ConnectionsNotifier notifier) {
    final l10n = AppLocalizations.of(context)!;
    if (state.isLoading && state.isEmpty) {
      return const ArahListSkeleton();
    }

    if (state.error != null && state.isEmpty) {
      final error = state.error;
      return ArahPageMessage(
        child: ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoadConnections,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      );
    }

    if (state.isEmpty) {
      return ArahPageMessage(
        child: ArahEmptyState(
          symbol: 'group',
          title: l10n.connectionsEmptyTitle,
          description: l10n.noConnectionsYet,
        ),
      );
    }

    return ListView(
      physics: const AlwaysScrollableScrollPhysics(),
      padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.xs, ArahSpace.page, 96),
      children: [
        if (state.incoming.isNotEmpty) ...[
          ArahSectionHeader(title: '${l10n.connectionsReceivedSection} · ${state.incoming.length}'),
          for (final item in state.incoming)
            _ConnectionTile(key: ValueKey(item.id), item: item, notifier: notifier, kind: _TileKind.incoming),
          const SizedBox(height: ArahSpace.lg),
        ],
        if (state.accepted.isNotEmpty) ...[
          ArahSectionHeader(title: '${l10n.connectionsFriendsSection} · ${state.accepted.length}'),
          for (final item in state.accepted)
            _ConnectionTile(key: ValueKey(item.id), item: item, notifier: notifier, kind: _TileKind.accepted),
          const SizedBox(height: ArahSpace.lg),
        ],
        if (state.outgoing.isNotEmpty) ...[
          ArahSectionHeader(title: '${l10n.connectionsSentSection} · ${state.outgoing.length}'),
          for (final item in state.outgoing)
            _ConnectionTile(key: ValueKey(item.id), item: item, notifier: notifier, kind: _TileKind.outgoing),
        ],
      ],
    );
  }
}

class _ConnectionSearchSheet extends ConsumerStatefulWidget {
  const _ConnectionSearchSheet({required this.onRequest});

  final Future<void> Function(String userId) onRequest;

  @override
  ConsumerState<_ConnectionSearchSheet> createState() => _ConnectionSearchSheetState();
}

class _ConnectionSearchSheetState extends ConsumerState<_ConnectionSearchSheet> {
  final _queryController = TextEditingController();
  List<ConnectionUser> _results = const [];
  bool _loading = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _loadSuggestions();
  }

  @override
  void dispose() {
    _queryController.dispose();
    super.dispose();
  }

  Future<void> _loadSuggestions() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final suggestions = await ref.read(connectionsProvider.notifier).getSuggestions();
      if (mounted) setState(() => _results = suggestions);
    } catch (e) {
      if (mounted) {
        setState(() {
          _error = e is ApiException ? e.userMessage : l10n.errorLoadSuggestions;
        });
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _search(String query) async {
    final l10n = AppLocalizations.of(context)!;
    if (query.trim().length < 2) {
      await _loadSuggestions();
      return;
    }
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final results = await ref.read(connectionsProvider.notifier).searchUsers(query.trim());
      if (mounted) setState(() => _results = results);
    } catch (e) {
      if (mounted) {
        setState(() {
          _error = e is ApiException ? e.userMessage : l10n.errorSearch;
          _results = const [];
        });
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return DraggableScrollableSheet(
      expand: false,
      initialChildSize: 0.85,
      minChildSize: 0.5,
      maxChildSize: 0.95,
      builder: (context, scrollController) => Padding(
        padding: const EdgeInsets.all(AppConstants.spacingMd),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(l10n.searchPeople, style: Theme.of(context).textTheme.titleLarge),
            const SizedBox(height: AppConstants.spacingMd),
            TextField(
              controller: _queryController,
              decoration: InputDecoration(
                hintText: l10n.displayNameHint,
                prefixIcon: const Icon(Icons.search),
                border: const OutlineInputBorder(),
                suffixIcon: IconButton(
                  icon: const Icon(Icons.clear),
                  onPressed: () {
                    _queryController.clear();
                    _loadSuggestions();
                  },
                ),
              ),
              onSubmitted: _search,
              onChanged: (value) {
                if (value.trim().length >= 2) _search(value);
              },
            ),
            const SizedBox(height: AppConstants.spacingMd),
            if (_loading) const LinearProgressIndicator(),
            if (_error != null) ...[
              const SizedBox(height: AppConstants.spacingSm),
              Text(_error!, style: context.type.bodySm.copyWith(color: Theme.of(context).colorScheme.error)),
            ],
            const SizedBox(height: AppConstants.spacingSm),
            Expanded(
              child: _results.isEmpty && !_loading
                  ? Center(
                      child: Text(
                        l10n.searchMinCharsHint,
                        textAlign: TextAlign.center,
                        style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                              color: Theme.of(context).colorScheme.onSurfaceVariant,
                            ),
                      ),
                    )
                  : ListView.builder(
                      controller: scrollController,
                      itemCount: _results.length,
                      itemBuilder: (context, index) {
                        final user = _results[index];
                        return ListTile(
                          leading: ArahAvatar(name: user.displayName, size: 40),
                          title: Text(user.displayName),
                          trailing: FilledButton.tonal(
                            onPressed: () => widget.onRequest(user.id),
                            child: Text(l10n.connect),
                          ),
                        );
                      },
                    ),
            ),
          ],
        ),
      ),
    );
  }
}

enum _TileKind { incoming, outgoing, accepted }

/// Uma pessoa na lista: nome e inicial, o que está acontecendo e a ação que cabe.
class _ConnectionTile extends ConsumerStatefulWidget {
  const _ConnectionTile({
    super.key,
    required this.item,
    required this.notifier,
    required this.kind,
  });

  final ConnectionItem item;
  final ConnectionsNotifier notifier;
  final _TileKind kind;

  @override
  ConsumerState<_ConnectionTile> createState() => _ConnectionTileState();
}

class _ConnectionTileState extends ConsumerState<_ConnectionTile> {
  bool _busy = false;

  Future<void> _run(Future<void> Function() action, String fallbackError, {String? done}) async {
    if (_busy) return;
    setState(() => _busy = true);
    try {
      await action();
      if (mounted && done != null) showSuccessSnackBar(context, done);
    } catch (e) {
      if (mounted) {
        showErrorSnackBar(context, e is ApiException ? e.userMessage : fallbackError);
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<bool> _confirm(String message, String confirmLabel) async {
    final l10n = AppLocalizations.of(context)!;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        content: Text(message),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.connectionKeep)),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: Text(confirmLabel)),
        ],
      ),
    );
    return ok == true;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final item = widget.item;
    final me = ref.watch(currentUserIdProvider);
    final otherId = item.otherIdFor(me);
    final rawName = item.otherDisplayName?.trim() ?? '';
    final name = rawName.isNotEmpty ? rawName : l10n.someone;
    final locale = Localizations.localeOf(context).toLanguageTag();

    final String subtitle;
    switch (widget.kind) {
      case _TileKind.incoming:
        subtitle = l10n.connectionIncomingSubtitle;
      case _TileKind.outgoing:
        subtitle = l10n.connectionSentSubtitle;
      case _TileKind.accepted:
        final since = item.respondedAt ?? item.requestedAt;
        subtitle = since == null
            ? l10n.activeConnection
            : l10n.connectionSince(DateFormat.yMMMM(locale).format(since.toLocal()));
    }

    final Widget? trailing = switch (widget.kind) {
      _TileKind.incoming => Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            ArahButton(
              label: l10n.connectionDecline,
              kind: ArahButtonKind.ghost,
              size: ArahButtonSize.sm,
              onPressed: _busy
                  ? null
                  : () => _run(() => widget.notifier.reject(item.id), l10n.errorReject),
            ),
            const SizedBox(width: ArahSpace.xs),
            ArahButton(
              label: l10n.connectionAccept,
              size: ArahButtonSize.sm,
              loading: _busy,
              onPressed: _busy
                  ? null
                  : () => _run(() => widget.notifier.accept(item.id), l10n.errorAccept),
            ),
          ],
        ),
      _TileKind.outgoing => ArahButton(
          label: l10n.connectionCancelRequest,
          kind: ArahButtonKind.secondary,
          size: ArahButtonSize.sm,
          loading: _busy,
          onPressed: _busy
              ? null
              : () async {
                  if (!await _confirm(l10n.connectionCancelConfirm(name), l10n.connectionCancelRequest)) return;
                  await _run(() => widget.notifier.remove(item.id), l10n.errorRemove,
                      done: l10n.connectionCancelled);
                },
        ),
      _TileKind.accepted => IconButton(
          tooltip: l10n.connectionRemove,
          icon: ArahMaterialSymbol('close', size: 20, color: context.appColors.onSurfaceVariant),
          onPressed: _busy
              ? null
              : () async {
                  if (!await _confirm(l10n.connectionRemoveConfirm(name), l10n.connectionRemove)) return;
                  await _run(() => widget.notifier.remove(item.id), l10n.errorRemove,
                      done: l10n.connectionRemoved);
                },
        ),
    };

    return Padding(
      padding: const EdgeInsets.only(bottom: ArahSpace.sm),
      child: ArahListItem(
        leading: ArahAvatar(name: name, size: 44),
        title: name,
        subtitle: subtitle,
        trailing: trailing,
        onTap: otherId.isEmpty
            ? null
            : () => context.push('/people/$otherId?name=${Uri.encodeQueryComponent(name)}'),
      ),
    );
  }
}
