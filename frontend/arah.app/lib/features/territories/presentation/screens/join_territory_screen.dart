import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/links/app_links.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../providers/territories_list_provider.dart';

/// Convite ou conteúdo compartilhado (`/join?territoryId=&to=`): entra no território e segue para o
/// que foi mandado. Quem já está nele passa direto.
class JoinTerritoryScreen extends ConsumerStatefulWidget {
  const JoinTerritoryScreen({super.key, required this.territoryId, this.to});

  final String territoryId;
  final String? to;

  @override
  ConsumerState<JoinTerritoryScreen> createState() => _JoinTerritoryScreenState();
}

class _JoinTerritoryScreenState extends ConsumerState<JoinTerritoryScreen> {
  bool _entering = false;
  bool _passed = false;

  String? get _to => safeAppPath(widget.to);

  Future<void> _enter() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _entering = true);
    try {
      await ref.read(territoriesRepositoryProvider).enterTerritory(widget.territoryId);
      // Trocar de território refaz o roteador, que começa no início e fecha esta tela: o destino espera
      // ali. Se a tela continuar aberta (roteador fixo), segue daqui mesmo.
      final pending = ref.read(pendingLinkProvider)..keep(_to ?? '/home');
      await ref.read(selectedTerritoryIdProvider.notifier).setTerritoryId(widget.territoryId);
      await Future<void>.delayed(const Duration(milliseconds: 300));
      if (mounted) context.go(pending.take() ?? _to ?? '/home');
    } catch (_) {
      if (!mounted) return;
      setState(() => _entering = false);
      showErrorSnackBar(context, l10n.joinFailed);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    if (!_entering && !_passed && ref.watch(selectedTerritoryIdValueProvider) == widget.territoryId) {
      _passed = true;
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (!mounted) return;
        ref.read(pendingLinkProvider).take(); // já chegou: não reabrir depois
        context.go(_to ?? '/home');
      });
    }
    if (_passed) return ArahPage(title: '', body: const Center(child: CircularProgressIndicator()));

    final async = ref.watch(territoryDetailProvider(widget.territoryId));
    final name = async.valueOrNull?.name ?? '';
    final Widget body;
    if (async.isLoading && !async.hasValue) {
      body = const Center(child: CircularProgressIndicator());
    } else if (name.isEmpty) {
      body = ArahEmptyState(
        key: const Key('join-invalid'),
        symbol: 'map',
        title: l10n.joinInvalid,
        actionLabel: l10n.tryAgain,
        onAction: () => ref.invalidate(territoryDetailProvider(widget.territoryId)),
      );
    } else {
      body = ArahPageList(
        gap: ArahSpace.md,
        children: [
          const Center(child: ArahIconTile(symbol: 'groups', tone: ArahTone.canopy, size: 72)),
          Text(
            _to == null ? l10n.joinLead(name) : l10n.joinContentLead(name),
            style: context.type.body,
            textAlign: TextAlign.center,
          ),
          ArahButton(
            key: const Key('join-enter'),
            label: l10n.joinAction(name),
            expand: true,
            onPressed: _entering ? null : _enter,
          ),
          ArahButton(
            label: l10n.joinNotNow,
            kind: ArahButtonKind.ghost,
            expand: true,
            onPressed: _entering ? null : () => context.go('/home'),
          ),
        ],
      );
    }
    return ArahPage(title: l10n.joinTitle, body: body);
  }
}
