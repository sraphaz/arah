import 'package:flutter/material.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/providers/paged_list.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../../marketplace/presentation/screens/product_detail_screen.dart' show RatingStars, ratingSummaryLabel;
import '../../media/data/media_item.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/stay.dart';

/// Centavos em reais, sem centavos quando o valor é redondo (R\$ 180).
String stayPrice(BuildContext context, int cents) {
  if (cents % 100 != 0) return formatMoney(cents / 100, locale: moneyLocaleOf(context));
  return NumberFormat.simpleCurrency(locale: moneyLocaleOf(context), name: 'BRL', decimalDigits: 0).format(cents ~/ 100);
}

/// Data curta com dia da semana (sex., 13/06).
String stayDay(BuildContext context, DateTime date) {
  final locale = Localizations.localeOf(context).toLanguageTag();
  return '${DateFormat.E(locale).format(date)}, ${DateFormat.Md(locale).format(date)}';
}

String stayRange(BuildContext context, DateTime checkIn, DateTime checkOut) =>
    '${stayDay(context, checkIn)} → ${stayDay(context, checkOut)}';

/// "até N hóspedes", no singular quando é 1.
String stayGuestsUpToText(AppLocalizations l10n, int count) =>
    count == 1 ? l10n.stayGuestsUpToOne : l10n.stayGuestsUpTo('$count');

/// Noites entre duas datas, contando dias de calendário (imune ao horário de verão).
int stayNightsBetween(DateTime checkIn, DateTime checkOut) =>
    DateTime.utc(checkOut.year, checkOut.month, checkOut.day).difference(DateTime.utc(checkIn.year, checkIn.month, checkIn.day)).inDays;

/// "N noites", no singular quando é 1.
String stayNightsText(AppLocalizations l10n, int count) => count == 1 ? l10n.stayOneNight : l10n.stayNights('$count');

String stayKindLabel(AppLocalizations l10n, StayKind kind) => switch (kind) {
      StayKind.wholeHome => l10n.stayKindWholeHome,
      StayKind.privateRoom => l10n.stayKindPrivateRoom,
      StayKind.sharedRoom => l10n.stayKindSharedRoom,
      StayKind.camping => l10n.stayKindCamping,
    };

String stayAmenityLabel(AppLocalizations l10n, StayAmenity amenity) => switch (amenity) {
      StayAmenity.wifi => l10n.stayAmenityWifi,
      StayAmenity.kitchen => l10n.stayAmenityKitchen,
      StayAmenity.petsAllowed => l10n.stayAmenityPets,
      StayAmenity.parking => l10n.stayAmenityParking,
      StayAmenity.washingMachine => l10n.stayAmenityWashing,
      StayAmenity.airConditioning => l10n.stayAmenityAir,
      StayAmenity.stepFreeAccess => l10n.stayAmenityStepFree,
    };

String stayKindSymbol(StayKind kind) => switch (kind) {
      StayKind.wholeHome => 'cottage',
      StayKind.privateRoom => 'bedroom_parent',
      StayKind.sharedRoom => 'group',
      StayKind.camping => 'camping',
    };

ArahTone stayKindTone(StayKind kind) => switch (kind) {
      StayKind.wholeHome => ArahTone.alert,
      StayKind.privateRoom => ArahTone.canopy,
      StayKind.sharedRoom => ArahTone.event,
      StayKind.camping => ArahTone.water,
    };

/// As regras da reserva automática numa frase; null quando ela não tem regras.
String? stayInstantRulesText(AppLocalizations l10n, StayListing listing) {
  final rules = listing.instantRules;
  if (!listing.instantBook || rules.isEmpty) return null;
  return l10n.stayInstantOnlyFor(
    [
      if (rules.maxNights case final nights?) l10n.stayInstantRuleNights(stayNightsText(l10n, nights)),
      if (rules.minNoticeDays case final days?) days == 1 ? l10n.stayInstantRuleNoticeOne : l10n.stayInstantRuleNotice('$days'),
      if (rules.verifiedOnly) l10n.stayInstantRuleVerified,
    ].join(' · '),
    listing.hostName,
  );
}

/// Situação do pedido em texto e tom.
(String, ArahTone) stayRequestStatus(AppLocalizations l10n, StayRequest r) => switch (r.status) {
      'Accepted' when r.isFinished => (l10n.stayStatusFinished, ArahTone.neutral),
      'Accepted' when r.isInStay => (l10n.stayStatusInStay, ArahTone.water),
      'Accepted' => (l10n.stayStatusAccepted, ArahTone.canopy),
      'Declined' => (l10n.stayStatusDeclined, ArahTone.neutral),
      'Cancelled' => (l10n.stayStatusCancelled, ArahTone.neutral),
      _ => (l10n.stayStatusPending, ArahTone.alert),
    };

/// Faixa colorida com o ícone do tipo de acomodação (o "banner" dos cards do `HostingScreen`).
/// Com fotos, a faixa mostra a capa ([media] na lista) ou o carrossel ([gallery] no detalhe).
class StayBanner extends StatelessWidget {
  const StayBanner({
    super.key,
    required this.kind,
    required this.label,
    this.height = 128,
    this.trailing,
    this.media = const [],
    this.gallery = false,
  });

  final StayKind kind;
  final String label;
  final double height;
  final Widget? trailing;
  final List<MediaItem> media;
  final bool gallery;

  @override
  Widget build(BuildContext context) {
    final tone = stayKindTone(kind);
    final colors = context.appColors;
    final cover = mediaCoverUrl(media);
    final Widget? photo = gallery && media.isNotEmpty
        ? MediaGallery(media: media, height: height, radius: 0)
        : (cover != null ? MediaImage(url: cover) : null);
    if (photo != null) {
      return SizedBox(
        height: height,
        child: Stack(
          fit: StackFit.expand,
          children: [
            photo,
            Positioned(
              top: ArahSpace.sm,
              left: ArahSpace.sm,
              child: _Pill(onPhoto: true, child: Text(label, style: context.type.caption.copyWith(color: colors.onSurface))),
            ),
            if (trailing != null)
              Positioned(top: ArahSpace.sm, right: ArahSpace.sm, child: _Pill(onPhoto: true, child: trailing!)),
          ],
        ),
      );
    }
    return Container(
      height: height,
      decoration: BoxDecoration(
        gradient: LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [tone.color.withValues(alpha: 0.42), tone.color.withValues(alpha: 0.10)],
        ),
      ),
      child: Stack(
        children: [
          Center(child: ArahMaterialSymbol(stayKindSymbol(kind), size: 48, color: colors.onSurface)),
          Positioned(
            top: ArahSpace.sm,
            left: ArahSpace.sm,
            child: _Pill(child: Text(label, style: context.type.caption.copyWith(color: colors.onSurface))),
          ),
          if (trailing != null) Positioned(top: ArahSpace.sm, right: ArahSpace.sm, child: _Pill(child: trailing!)),
        ],
      ),
    );
  }
}

class _Pill extends StatelessWidget {
  const _Pill({required this.child, this.onPhoto = false});

  final Widget child;

  /// Sobre foto clara o fundo fica mais opaco, para o texto não sumir.
  final bool onPhoto;

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: BoxDecoration(
        color: context.appColors.surface.withValues(alpha: onPhoto ? 0.88 : 0.62),
        borderRadius: BorderRadius.circular(ArahRadius.pill),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: ArahSpace.sm, vertical: ArahSpace.xxs),
        child: child,
      ),
    );
  }
}

/// Uma hospedagem na lista, como no `HostingScreen` do handoff: faixa com o tipo, título,
/// quem hospeda, capacidade e preço por noite.
class StayCard extends StatelessWidget {
  const StayCard({super.key, required this.listing, this.onTap, this.onBook});

  final StayListing listing;
  final VoidCallback? onTap;
  final VoidCallback? onBook;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahCard(
      onTap: onTap,
      glow: listing.isActive,
      padding: EdgeInsets.zero,
      child: ClipRRect(
        borderRadius: BorderRadius.circular(ArahRadius.card),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            StayBanner(
              kind: listing.kind,
              label: stayKindLabel(l10n, listing.kind),
              media: listing.media,
              trailing: !listing.isActive
                  ? Text(l10n.stayPaused, style: context.type.caption)
                  : (listing.instantBook ? Text(l10n.stayInstantBadge, style: context.type.caption) : null),
            ),
            Padding(
              padding: const EdgeInsets.all(ArahSpace.lg),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(listing.title, style: context.type.cardTitle),
                  const SizedBox(height: ArahSpace.xs),
                  Row(
                    children: [
                      ArahAvatar(name: listing.hostName.isEmpty ? '?' : listing.hostName, size: 22),
                      const SizedBox(width: ArahSpace.xs),
                      Expanded(
                        child: Text(
                          '${listing.hostName} · ${stayGuestsUpToText(l10n, listing.maxGuests)}',
                          style: context.type.caption,
                          overflow: TextOverflow.ellipsis,
                        ),
                      ),
                    ],
                  ),
                  if (listing.rating case final rating?) ...[
                    const SizedBox(height: ArahSpace.xs),
                    StayRatingStars(rating: rating),
                  ],
                  if (listing.cleaningFeeCents > 0) ...[
                    const SizedBox(height: ArahSpace.xxs),
                    Text(l10n.stayCleaningPlus(stayPrice(context, listing.cleaningFeeCents)), style: context.type.caption),
                  ],
                  const SizedBox(height: ArahSpace.md),
                  Row(
                    children: [
                      Expanded(
                        child: Text.rich(
                          TextSpan(children: [
                            TextSpan(text: stayPrice(context, listing.nightlyPriceCents), style: context.type.title),
                            TextSpan(text: ' / ${l10n.stayNight}', style: context.type.caption),
                          ]),
                        ),
                      ),
                      if (onBook != null)
                        ArahButton(label: l10n.stayBook, symbol: 'calendar_month', size: ArahButtonSize.sm, onPressed: onBook),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

/// O preço da noite para quem fica uma semana ou um mês, só quando ficar esse tempo o diminui.
class StayLongStayPrices extends StatelessWidget {
  const StayLongStayPrices({super.key, required this.listing});

  final StayListing listing;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        for (final nights in [StayListing.weekNights, StayListing.monthNights])
          if (listing.nightlyFor(nights) < listing.nightlyFor(nights - 1))
            Text(l10n.stayPriceFromNights(stayPrice(context, listing.nightlyFor(nights)), '$nights'), style: context.type.caption),
      ],
    );
  }
}

/// A nota da hospedagem: estrelas, média e quantas avaliações ("4,8 · 12 avaliações").
class StayRatingStars extends StatelessWidget {
  const StayRatingStars({super.key, required this.rating});

  final StayRating rating;

  @override
  Widget build(BuildContext context) {
    final average = NumberFormat('0.0', Localizations.localeOf(context).toLanguageTag()).format(rating.average);
    return RatingStars(
      value: rating.average,
      size: 14,
      label: ratingSummaryLabel(AppLocalizations.of(context)!, average, rating.count),
    );
  }
}

/// Rodapé das listas em páginas: "Carregar mais" enquanto houver, e o aviso quando a próxima página falha.
List<Widget> stayListFooter<T>(BuildContext context, PagedListState<T> state, VoidCallback loadMore) {
  final l10n = AppLocalizations.of(context)!;
  return [
    if (state.loadMoreFailed) Text(l10n.demandLoadMoreFailed, style: context.type.caption, textAlign: TextAlign.center),
    if (state.hasMore)
      Center(
        child: ArahButton(
          label: state.loadMoreFailed ? l10n.tryAgain : l10n.loadMore,
          kind: ArahButtonKind.ghost,
          size: ArahButtonSize.sm,
          onPressed: state.isLoadingMore ? null : loadMore,
        ),
      ),
  ];
}

/// As comodidades para marcar, no anúncio e na busca. Sem [onChanged], não muda.
class StayAmenityPicker extends StatelessWidget {
  const StayAmenityPicker({super.key, required this.selected, required this.onChanged});

  final Set<StayAmenity> selected;
  final ValueChanged<Set<StayAmenity>>? onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Wrap(
      spacing: ArahSpace.xs,
      runSpacing: ArahSpace.xs,
      children: [
        for (final amenity in StayAmenity.values)
          FilterChip(
            label: Text(stayAmenityLabel(l10n, amenity)),
            selected: selected.contains(amenity),
            onSelected: switch (onChanged) {
              final change? => (on) => change(on ? {...selected, amenity} : selected.difference({amenity})),
              null => null,
            },
          ),
      ],
    );
  }
}

/// Contador com − e + (noites, hóspedes), com nomes acessíveis.
class StayCounter extends StatelessWidget {
  const StayCounter({
    super.key,
    required this.label,
    required this.value,
    required this.min,
    required this.max,
    required this.onChanged,
    required this.decreaseLabel,
    required this.increaseLabel,
  });

  final String label;
  final int value;
  final int min;
  final int max;
  final ValueChanged<int> onChanged;
  final String decreaseLabel;
  final String increaseLabel;

  @override
  Widget build(BuildContext context) {
    final onSurface = Theme.of(context).colorScheme.onSurface;
    return ArahCard(
      padding: const EdgeInsets.symmetric(horizontal: ArahSpace.lg, vertical: ArahSpace.sm),
      child: Row(
        children: [
          Expanded(child: Text(label, style: context.type.body)),
          IconButton(
            tooltip: decreaseLabel,
            onPressed: value > min ? () => onChanged(value - 1) : null,
            icon: ArahMaterialSymbol('remove', size: 20, color: onSurface),
          ),
          Semantics(liveRegion: true, child: Text('$value', style: context.type.cardTitle)),
          IconButton(
            tooltip: increaseLabel,
            onPressed: value < max ? () => onChanged(value + 1) : null,
            icon: ArahMaterialSymbol('add', size: 20, color: onSurface),
          ),
        ],
      ),
    );
  }
}

/// Linha de revisão: ícone, rótulo e valor.
class StayReviewRow extends StatelessWidget {
  const StayReviewRow({super.key, required this.symbol, required this.label, required this.value});

  final String symbol;
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: ArahSpace.sm),
      child: Row(
        children: [
          ArahMaterialSymbol(symbol, size: 20, color: context.appColors.onSurfaceVariant),
          const SizedBox(width: ArahSpace.md),
          Expanded(child: Text(label, style: context.type.body)),
          const SizedBox(width: ArahSpace.sm),
          Text(value, style: context.type.bodySm),
        ],
      ),
    );
  }
}
