import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/place_claims.dart';

/// Na folha de um lugar do mapa: a loja confirmada ("Loja na Arah") ou o convite "É o seu comércio?".
/// Quem já tem loja manda o pedido para a curadoria na hora; quem não tem abre a loja a partir do lugar.
class PlaceStoreBadge extends ConsumerStatefulWidget {
  const PlaceStoreBadge({super.key, required this.territoryId, required this.entityId, required this.placeName});

  final String territoryId;
  final String entityId;
  final String placeName;

  @override
  ConsumerState<PlaceStoreBadge> createState() => _PlaceStoreBadgeState();
}

class _PlaceStoreBadgeState extends ConsumerState<PlaceStoreBadge> {
  bool _sending = false;

  Future<void> _claim() async {
    final l10n = AppLocalizations.of(context)!;
    final router = GoRouter.of(context);
    final navigator = Navigator.of(context);
    setState(() => _sending = true);
    try {
      await ref.read(placeClaimsRepositoryProvider).claim(widget.territoryId, widget.entityId);
      if (!mounted) return;
      setState(() => _sending = false);
      showSuccessSnackBar(context, l10n.osDoneClaim(widget.placeName));
    } on ApiException catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      if (e.code == 'needs_store') {
        navigator.pop();
        router.push('/open-store-journey?placeId=${Uri.encodeQueryComponent(widget.entityId)}'
            '&placeName=${Uri.encodeQueryComponent(widget.placeName)}');
        return;
      }
      showErrorSnackBar(context, e.code == 'place_taken' ? l10n.placeClaimTaken : e.userMessage);
    } catch (_) {
      if (!mounted) return;
      setState(() => _sending = false);
      showErrorSnackBar(context, l10n.placeClaimDecideError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(placeStoreProvider((widget.territoryId, widget.entityId)));
    if (async.isLoading) return const SizedBox.shrink();
    final store = async.valueOrNull;
    if (store != null) {
      return Padding(
        padding: const EdgeInsets.only(top: ArahSpace.lg),
        child: ArahCard(
          tone: ArahCardTone.hi,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  const ArahIconTile(symbol: 'storefront'),
                  const SizedBox(width: ArahSpace.md),
                  Expanded(child: Text(l10n.placeStoreOnArah(store.storeName), style: context.type.itemTitle)),
                ],
              ),
              const SizedBox(height: ArahSpace.md),
              ArahButton(
                label: l10n.placeStoreSeeMarket,
                symbol: 'storefront',
                kind: ArahButtonKind.secondary,
                expand: true,
                onPressed: () {
                  Navigator.of(context).pop();
                  context.push('/marketplace');
                },
              ),
            ],
          ),
        ),
      );
    }
    return Padding(
      padding: const EdgeInsets.only(top: ArahSpace.md),
      child: ArahButton(
        label: l10n.placeIsYours,
        symbol: 'add_business',
        kind: ArahButtonKind.ghost,
        expand: true,
        loading: _sending,
        onPressed: _sending ? null : _claim,
      ),
    );
  }
}
