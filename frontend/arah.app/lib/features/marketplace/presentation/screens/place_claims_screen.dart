import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/place_claims.dart';

/// Curadoria: pedidos "esta loja é minha" sobre lugares do mapa. Confirmado, o lugar mostra a loja.
class PlaceClaimsScreen extends ConsumerStatefulWidget {
  const PlaceClaimsScreen({super.key});

  @override
  ConsumerState<PlaceClaimsScreen> createState() => _PlaceClaimsScreenState();
}

class _PlaceClaimsScreenState extends ConsumerState<PlaceClaimsScreen> {
  final Set<String> _decided = {};
  String? _sending;

  Future<void> _decide(String territoryId, PlaceClaim claim, bool approve) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = claim.id);
    try {
      await ref.read(placeClaimsRepositoryProvider).decide(territoryId, claim.id, approve: approve);
      if (!mounted) return;
      setState(() {
        _sending = null;
        _decided.add(claim.id);
      });
      showSuccessSnackBar(context, l10n.placeClaimDecided);
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = null);
      final taken = e is ApiException && e.code == 'place_taken';
      showErrorSnackBar(context, taken ? l10n.placeClaimTaken : (e is ApiException ? e.userMessage : l10n.placeClaimDecideError));
      if (taken) ref.invalidate(pendingPlaceClaimsProvider(territoryId));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.placeClaimsTitle,
        body: ArahPageMessage(child: ArahEmptyState(symbol: 'map', title: l10n.chooseTerritoryFirst)),
      );
    }
    final async = ref.watch(pendingPlaceClaimsProvider(territoryId));
    final Widget body = async.when(
      loading: () => const ArahPageMessage(child: ArahLoadingIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahEmptyState(
          symbol: e is ApiException && e.statusCode == 403 ? 'lock' : 'warning',
          tone: ArahTone.alert,
          title: e is ApiException ? e.userMessage : l10n.placeClaimsLoadError,
          actionLabel: l10n.tryAgain,
          onAction: () => ref.invalidate(pendingPlaceClaimsProvider(territoryId)),
        ),
      ),
      data: (all) {
        final list = all.where((c) => !_decided.contains(c.id)).toList();
        if (list.isEmpty) {
          return ArahPageMessage(
            child: ArahEmptyState(
              symbol: 'storefront',
              title: l10n.placeClaimsEmpty,
              actionLabel: l10n.tryAgain,
              onAction: () => ref.invalidate(pendingPlaceClaimsProvider(territoryId)),
            ),
          );
        }
        return RefreshIndicator(
          onRefresh: () async {
            _decided.clear();
            ref.invalidate(pendingPlaceClaimsProvider(territoryId));
            await ref.read(pendingPlaceClaimsProvider(territoryId).future);
          },
          child: ListView.separated(
            padding: const EdgeInsets.all(ArahSpace.page),
            itemCount: list.length,
            separatorBuilder: (_, __) => const SizedBox(height: ArahSpace.md),
            itemBuilder: (context, i) {
              final claim = list[i];
              final sending = _sending == claim.id;
              return ArahCard(
                tone: ArahCardTone.outline,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Row(
                      children: [
                        const ArahIconTile(symbol: 'place', tone: ArahTone.water),
                        const SizedBox(width: ArahSpace.md),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(claim.placeName, style: context.type.itemTitle),
                              const SizedBox(height: ArahSpace.xxs),
                              Text(l10n.placeClaimLine(claim.storeName, claim.claimantName), style: context.type.small),
                              Text(relativeTimeLabel(context, claim.createdAt), style: context.type.small),
                            ],
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: ArahSpace.md),
                    Row(
                      children: [
                        Expanded(
                          child: ArahButton(
                            label: l10n.placeClaimReject,
                            kind: ArahButtonKind.secondary,
                            expand: true,
                            onPressed: sending ? null : () => _decide(territoryId, claim, false),
                          ),
                        ),
                        const SizedBox(width: ArahSpace.md),
                        Expanded(
                          child: ArahButton(
                            label: l10n.placeClaimApprove,
                            symbol: 'check',
                            expand: true,
                            loading: sending,
                            onPressed: sending ? null : () => _decide(territoryId, claim, true),
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              );
            },
          ),
        );
      },
    );
    return ArahPage(title: l10n.placeClaimsTitle, body: body);
  }
}
