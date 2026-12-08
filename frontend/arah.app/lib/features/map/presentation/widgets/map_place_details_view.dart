import 'package:cached_network_image/cached_network_image.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/map_place_details.dart';
import '../providers/map_pins_provider.dart';

/// Foto, descrição e contatos do lugar tocado no mapa, quando as fontes abertas têm. Sem detalhes,
/// não ocupa espaço: a folha fica só com o nome, como antes.
class MapPlaceDetailsView extends ConsumerWidget {
  const MapPlaceDetailsView({super.key, required this.territoryId, required this.entityId});

  final String territoryId;
  final String entityId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final details = ref.watch(mapPlaceDetailsProvider((territoryId, entityId)));
    return AnimatedSize(
      duration: const Duration(milliseconds: 180),
      alignment: Alignment.topCenter,
      child: details.when(
        data: (d) => d == null ? const SizedBox(width: double.infinity) : MapPlaceDetailsBody(details: d),
        loading: () => const Padding(
          padding: EdgeInsets.only(top: ArahSpace.md),
          child: LinearProgressIndicator(minHeight: 2),
        ),
        error: (_, __) => const SizedBox(width: double.infinity),
      ),
    );
  }
}

/// Corpo dos detalhes (separado para teste e para reuso).
class MapPlaceDetailsBody extends StatelessWidget {
  const MapPlaceDetailsBody({super.key, required this.details});

  final MapPlaceDetails details;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final muted = context.appColors.onSurfaceVariant;
    return Padding(
      padding: const EdgeInsets.only(top: ArahSpace.md),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (details.imageUrl case final url?) ...[
            ClipRRect(
              borderRadius: BorderRadius.circular(ArahRadius.card),
              child: AspectRatio(
                aspectRatio: 16 / 10,
                child: CachedNetworkImage(
                  key: const ValueKey('place-photo'),
                  imageUrl: url,
                  fit: BoxFit.cover,
                  placeholder: (_, __) => const ColoredBox(color: ArahColors.card),
                  // Foto que não carrega some sem deixar buraco.
                  errorWidget: (_, __, ___) => ColoredBox(
                    color: ArahColors.card,
                    child: Center(child: ArahMaterialSymbol('photo_camera', size: 22, color: muted)),
                  ),
                ),
              ),
            ),
            if (details.imageCredit case final credit?)
              Padding(
                padding: const EdgeInsets.only(top: ArahSpace.xxs),
                child: Text(credit, style: context.type.meta.copyWith(color: muted), maxLines: 2,
                    overflow: TextOverflow.ellipsis),
              ),
            const SizedBox(height: ArahSpace.md),
          ],
          if (details.description case final description?) ...[
            Text(description, style: context.type.body),
            const SizedBox(height: ArahSpace.sm),
          ],
          if (details.address case final address?)
            _InfoRow(symbol: 'location_on', text: address, copyLabel: l10n.mapPlaceCopied),
          if (details.phone case final phone?)
            _InfoRow(symbol: 'chat', text: phone, copyLabel: l10n.mapPlaceCopied),
          if (details.website case final website?)
            _InfoRow(symbol: 'language', text: _displayUrl(website), copyText: website, copyLabel: l10n.mapPlaceCopied),
          if (details.openingHours case final hours?)
            _InfoRow(symbol: 'schedule', text: hours, copyLabel: l10n.mapPlaceCopied),
          Padding(
            padding: const EdgeInsets.only(top: ArahSpace.xs),
            child: Text(l10n.mapPlaceDataCredit, style: context.type.meta.copyWith(color: muted)),
          ),
        ],
      ),
    );
  }

  static String _displayUrl(String url) =>
      url.replaceFirst(RegExp(r'^https?://(www\.)?'), '').replaceFirst(RegExp(r'/$'), '');
}

/// Uma linha de contato: ícone + texto. Tocar copia (endereço para o GPS, telefone, site).
class _InfoRow extends StatelessWidget {
  const _InfoRow({required this.symbol, required this.text, required this.copyLabel, this.copyText});

  final String symbol;
  final String text;
  final String? copyText;
  final String copyLabel;

  @override
  Widget build(BuildContext context) {
    return InkWell(
      borderRadius: BorderRadius.circular(ArahRadius.icon),
      onTap: () async {
        await Clipboard.setData(ClipboardData(text: copyText ?? text));
        if (context.mounted) showSuccessSnackBar(context, copyLabel);
      },
      child: Padding(
        padding: const EdgeInsets.symmetric(vertical: ArahSpace.xs),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            ArahMaterialSymbol(symbol, size: 18, color: context.appColors.onSurfaceVariant),
            const SizedBox(width: ArahSpace.sm),
            Expanded(child: Text(text, style: context.type.bodySm)),
            ArahMaterialSymbol('content_copy', size: 14, color: context.appColors.onSurfaceVariant),
          ],
        ),
      ),
    );
  }
}
