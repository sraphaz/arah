import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_loading_indicator.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../map/data/models/map_pin.dart';
import '../../../map/presentation/providers/map_pins_provider.dart';
import '../../data/place_claims.dart';

/// Lugares do mapa (estabelecimentos importados ou sugeridos) para ligar à loja, com busca pelo nome.
class PlacePicker extends ConsumerWidget {
  const PlacePicker({super.key, required this.query, required this.selectedId, required this.onQuery, required this.onPick});

  final String query;
  final String? selectedId;
  final ValueChanged<String> onQuery;
  final ValueChanged<MapPin> onPick;

  static String _fold(String s) => s
      .toLowerCase()
      .replaceAll(RegExp('[áàâã]'), 'a')
      .replaceAll(RegExp('[éê]'), 'e')
      .replaceAll('í', 'i')
      .replaceAll(RegExp('[óôõ]'), 'o')
      .replaceAll('ú', 'u')
      .replaceAll('ç', 'c');

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final async = ref.watch(mapPinsProvider(MapPinsQuery(territoryId: territoryId, filter: MapPinsFilter.all)));
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahField(
          label: l10n.osSearchPlaces,
          child: TextField(onChanged: onQuery, textInputAction: TextInputAction.search),
        ),
        const SizedBox(height: ArahSpace.md),
        async.when(
          loading: () => const Center(child: ArahLoadingIndicator()),
          error: (_, __) => Text(l10n.osPlacesError, style: context.type.small),
          data: (pins) {
            final q = _fold(query.trim());
            final places = pins
                .where((p) => p.pinType.toLowerCase() == 'entity' && p.entityId != null && p.title.isNotEmpty)
                .where((p) => q.isEmpty || _fold(p.title).contains(q))
                .take(30)
                .toList()
              ..sort((a, b) => a.title.compareTo(b.title));
            if (places.isEmpty) return Text(l10n.osNoPlaces, style: context.type.small);
            return Column(
              children: [
                for (final pin in places) ...[
                  ArahListItem(
                    leading: ArahIconTile(
                      symbol: pin.entityId == selectedId ? 'check' : 'place',
                      tone: pin.entityId == selectedId ? ArahTone.canopy : ArahTone.neutral,
                    ),
                    title: pin.title,
                    tone: pin.entityId == selectedId ? ArahCardTone.hi : ArahCardTone.outline,
                    onTap: () => onPick(pin),
                  ),
                  const SizedBox(height: ArahSpace.sm),
                ],
              ],
            );
          },
        ),
      ],
    );
  }
}


/// Folha "Lugar no mapa" de quem já tem loja: escolhe o lugar e manda o pedido para a curadoria.
Future<void> showPlaceClaimSheet(BuildContext context, String territoryId) {
  return showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    showDragHandle: true,
    builder: (_) => _PlaceClaimSheet(territoryId: territoryId),
  );
}

class _PlaceClaimSheet extends ConsumerStatefulWidget {
  const _PlaceClaimSheet({required this.territoryId});

  final String territoryId;

  @override
  ConsumerState<_PlaceClaimSheet> createState() => _PlaceClaimSheetState();
}

class _PlaceClaimSheetState extends ConsumerState<_PlaceClaimSheet> {
  String _query = '';
  bool _sending = false;

  Future<void> _claim(MapPin pin) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = true);
    try {
      await ref.read(placeClaimsRepositoryProvider).claim(widget.territoryId, pin.entityId!);
      ref.invalidate(myPlaceClaimsProvider(widget.territoryId));
      if (!mounted) return;
      Navigator.of(context).pop();
      showSuccessSnackBar(context, l10n.osDoneClaim(pin.title));
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      final code = e is ApiException ? e.code : null;
      showErrorSnackBar(
        context,
        code == 'place_taken'
            ? l10n.placeClaimTaken
            : code == 'needs_store'
                ? l10n.placeClaimNeedsStore
                : (e is ApiException ? e.userMessage : l10n.placeClaimDecideError),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, ArahSpace.xl + MediaQuery.viewInsetsOf(context).bottom),
      child: SingleChildScrollView(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(l10n.placeClaimRowTitle, style: context.type.cardTitle),
            const SizedBox(height: ArahSpace.sm),
            Text(l10n.osFromMapBody, style: context.type.small),
            const SizedBox(height: ArahSpace.md),
            if (_sending)
              const Center(child: ArahLoadingIndicator())
            else
              PlacePicker(
                query: _query,
                selectedId: null,
                onQuery: (v) => setState(() => _query = v),
                onPick: _claim,
              ),
          ],
        ),
      ),
    );
  }
}
