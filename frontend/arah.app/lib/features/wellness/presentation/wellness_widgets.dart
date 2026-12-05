import 'package:flutter/material.dart';
import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../core/providers/paged_list.dart';
import '../../../core/utils/money.dart';
import '../../../l10n/app_localizations.dart';
import '../../media/data/media_item.dart';
import '../../media/presentation/media_widgets.dart';
import '../data/wellness.dart';

/// Centavos em reais, sem centavos quando o valor é redondo (R\$ 60).
String wellnessPrice(BuildContext context, int cents) {
  if (cents % 100 != 0) return formatMoney(cents / 100, locale: moneyLocaleOf(context));
  return NumberFormat.simpleCurrency(locale: moneyLocaleOf(context), name: 'BRL', decimalDigits: 0).format(cents ~/ 100);
}

/// "qua., 10/12 · 07:00" no fuso do aparelho.
String wellnessWhen(BuildContext context, DateTime at) {
  final locale = Localizations.localeOf(context).toLanguageTag();
  return '${DateFormat.E(locale).format(at)}, ${DateFormat.Md(locale).format(at)} · ${DateFormat.Hm(locale).format(at)}';
}

/// Título do dia na agenda ("quarta-feira, 10 de dezembro").
String wellnessDayTitle(BuildContext context, DateTime day) =>
    DateFormat.MMMMEEEEd(Localizations.localeOf(context).toLanguageTag()).format(day);

/// "07:00" no fuso do aparelho.
String wellnessTime(BuildContext context, DateTime at) => DateFormat.Hm(Localizations.localeOf(context).toLanguageTag()).format(at);

/// "60 min" ou "1h30".
String wellnessDuration(int minutes) {
  if (minutes < 60) return '$minutes min';
  final h = minutes ~/ 60;
  final m = minutes % 60;
  return m == 0 ? '${h}h' : '${h}h${m.toString().padLeft(2, '0')}';
}

/// Preço como aparece para quem agenda (gratuito, pelo app ou no local).
String wellnessPriceLabel(BuildContext context, AppLocalizations l10n, int cents, WellnessPaymentMode mode) => switch (mode) {
      WellnessPaymentMode.free => l10n.wellnessFree,
      WellnessPaymentMode.inApp => wellnessPrice(context, cents),
      WellnessPaymentMode.direct => l10n.wellnessPayOnSite(wellnessPrice(context, cents)),
    };

String wellnessPaymentModeLabel(AppLocalizations l10n, WellnessPaymentMode mode) => switch (mode) {
      WellnessPaymentMode.free => l10n.wellnessPaymentFree,
      WellnessPaymentMode.inApp => l10n.wellnessPaymentInApp,
      WellnessPaymentMode.direct => l10n.wellnessPaymentDirect,
    };

String wellnessAudienceLabel(AppLocalizations l10n, WellnessAudience audience) => switch (audience) {
      WellnessAudience.residentsOnly => l10n.wellnessAudienceResidents,
      WellnessAudience.residentsAndVisitors => l10n.wellnessAudienceAll,
    };

String wellnessFormatLabel(AppLocalizations l10n, WellnessFormat format) => switch (format) {
      WellnessFormat.individual => l10n.wellnessFormatIndividual,
      WellnessFormat.group => l10n.wellnessFormatGroup,
    };

/// "N vagas", no singular quando é 1; "Esgotado" quando acabou.
String wellnessSpotsText(AppLocalizations l10n, int left) => switch (left) {
      0 => l10n.wellnessSoldOut,
      1 => l10n.wellnessOneSpot,
      _ => l10n.wellnessSpots('$left'),
    };

/// Ícone pela categoria (as sugeridas; o resto cai no genérico).
String wellnessCategorySymbol(String category) {
  final c = category.toLowerCase();
  if (c.contains('yoga') || c.contains('medita') || c.contains('pilates')) return 'self_improvement';
  if (c.contains('dan')) return 'groups';
  return 'spa';
}

/// Tom pela categoria, para as faixas dos cards.
ArahTone wellnessCategoryTone(String category) {
  final c = category.toLowerCase();
  if (c.contains('yoga') || c.contains('pilates')) return ArahTone.canopy;
  if (c.contains('medita') || c.contains('reiki')) return ArahTone.water;
  if (c.contains('massag') || c.contains('sonora')) return ArahTone.event;
  return ArahTone.alert;
}

/// Situação do agendamento em texto e tom.
(String, ArahTone) wellnessBookingStatus(AppLocalizations l10n, WellnessBooking b) => switch (b.status) {
      'Confirmed' => (l10n.wellnessStatusConfirmed, ArahTone.canopy),
      'AwaitingPayment' => (l10n.wellnessStatusAwaitingPayment, ArahTone.alert),
      _ => (b.refundCents > 0 ? l10n.wellnessStatusRefunded : l10n.wellnessStatusCancelled, ArahTone.neutral),
    };

/// Um espaço na lista, como no `WellnessScreen` do handoff: faixa colorida, nome, tipo e "Ver agenda".
class WellnessSpaceCard extends StatelessWidget {
  const WellnessSpaceCard({super.key, required this.space, this.onTap, this.onAgenda, this.gallery = false});

  final WellnessSpace space;
  final VoidCallback? onTap;
  final VoidCallback? onAgenda;

  /// No detalhe: todas as fotos para passar; na lista, só a capa.
  final bool gallery;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    final category = space.categories.isEmpty ? '' : space.categories.first;
    final tone = wellnessCategoryTone(category);
    return ArahCard(
      onTap: onTap,
      glow: space.isActive,
      padding: EdgeInsets.zero,
      child: ClipRRect(
        borderRadius: BorderRadius.circular(ArahRadius.card),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (gallery && space.media.isNotEmpty)
              MediaGallery(media: space.media, height: 200, radius: 0)
            else if (mediaCoverUrl(space.media) case final cover?)
              SizedBox(height: 140, child: MediaImage(url: cover))
            else
            Container(
              height: 104,
              decoration: BoxDecoration(
                gradient: LinearGradient(
                  begin: Alignment.topLeft,
                  end: Alignment.bottomRight,
                  colors: [tone.color.withValues(alpha: 0.40), tone.color.withValues(alpha: 0.10)],
                ),
              ),
              child: Center(child: ArahMaterialSymbol(wellnessCategorySymbol(category), size: 44, color: colors.onSurface)),
            ),
            Padding(
              padding: const EdgeInsets.all(ArahSpace.lg),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    children: [
                      Expanded(child: Text(space.name, style: context.type.cardTitle)),
                      if (!space.isActive) ArahBadge(l10n.wellnessPaused, tone: ArahTone.neutral),
                    ],
                  ),
                  const SizedBox(height: ArahSpace.xxs),
                  Text(
                    [
                      if (space.categories.isNotEmpty) space.categories.take(3).join(' · '),
                      if (space.address.isNotEmpty) space.address,
                    ].join(' — '),
                    style: context.type.caption,
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                  ),
                  const SizedBox(height: ArahSpace.md),
                  Row(
                    children: [
                      Expanded(
                        child: Row(
                          children: [
                            ArahMaterialSymbol('event_available', size: 15, color: colors.primary, fill: 1),
                            const SizedBox(width: ArahSpace.xxs),
                            Flexible(
                              child: Text(
                                space.openToProviders ? l10n.wellnessSpaceOpenToProviders : l10n.wellnessSpaceOwnAgenda,
                                style: context.type.caption.copyWith(color: colors.primary),
                                overflow: TextOverflow.ellipsis,
                              ),
                            ),
                          ],
                        ),
                      ),
                      if (onAgenda != null)
                        ArahButton(label: l10n.wellnessSeeAgenda, symbol: 'calendar_month', size: ArahButtonSize.sm, onPressed: onAgenda),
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

/// Um serviço na lista de profissionais, como no handoff: avatar, nome, especialidade, preço e "Agendar".
class WellnessOfferingCard extends StatelessWidget {
  const WellnessOfferingCard({super.key, required this.offering, this.onTap, this.onBook});

  final WellnessOffering offering;
  final VoidCallback? onTap;
  final VoidCallback? onBook;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    return ArahCard(
      onTap: onTap,
      padding: const EdgeInsets.all(ArahSpace.md),
      child: Row(
        children: [
          ArahAvatar(name: offering.providerName.isEmpty ? '?' : offering.providerName, size: 48, resident: true),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Flexible(child: Text(offering.providerName, style: context.type.cardTitle, overflow: TextOverflow.ellipsis)),
                    const SizedBox(width: ArahSpace.xxs),
                    ArahMaterialSymbol('verified', size: 14, color: colors.primary, fill: 1),
                    if (!offering.isActive) ...[
                      const SizedBox(width: ArahSpace.xs),
                      ArahBadge(l10n.wellnessPaused, tone: ArahTone.neutral),
                    ],
                  ],
                ),
                const SizedBox(height: 2),
                Text(
                  '${offering.title} · ${wellnessDuration(offering.durationMinutes)}',
                  style: context.type.caption,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                ),
                const SizedBox(height: ArahSpace.xxs),
                Text.rich(
                  TextSpan(children: [
                    TextSpan(
                      text: offering.paymentMode == WellnessPaymentMode.free ? '' : '${l10n.wellnessFrom} ',
                      style: context.type.caption,
                    ),
                    TextSpan(
                      text: wellnessPriceLabel(context, l10n, offering.priceCents, offering.paymentMode),
                      style: context.type.caption.copyWith(color: colors.onSurface, fontWeight: FontWeight.w600),
                    ),
                    if (offering.audience == WellnessAudience.residentsOnly)
                      TextSpan(text: ' · ${l10n.wellnessResidentsOnlyShort}', style: context.type.caption),
                  ]),
                ),
                if (offering.ratingCount > 0) ...[
                  const SizedBox(height: 2),
                  WellnessRating(average: offering.ratingAverage, count: offering.ratingCount),
                ],
              ],
            ),
          ),
          if (onBook != null) ...[
            const SizedBox(width: ArahSpace.sm),
            ArahButton(label: l10n.wellnessBook, symbol: 'calendar_month', kind: ArahButtonKind.dark, size: ArahButtonSize.sm, onPressed: onBook),
          ],
        ],
      ),
    );
  }
}

/// Um horário: dia e hora, serviço, vagas e o botão de agendar (ou o que já tenho).
class WellnessSessionTile extends StatelessWidget {
  const WellnessSessionTile({
    super.key,
    required this.session,
    this.showOffering = true,
    this.onBook,
    this.trailing,
    this.onTap,
  });

  final WellnessSession session;
  final bool showOffering;
  final VoidCallback? onBook;
  final Widget? trailing;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final colors = context.appColors;
    final mine = session.myBookingStatus;
    final subtitle = [
      if (showOffering) session.offeringTitle,
      if (showOffering && session.providerName.isNotEmpty) session.providerName,
      wellnessDuration(session.durationMinutes),
      if (session.isCancelled) l10n.wellnessSessionCancelled else wellnessSpotsText(l10n, session.spotsLeft),
    ].join(' · ');
    return ArahCard(
      onTap: onTap,
      padding: const EdgeInsets.all(ArahSpace.md),
      child: Row(
        children: [
          ArahIconTile(symbol: 'schedule', tone: session.isCancelled ? ArahTone.neutral : wellnessCategoryTone(session.category)),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(wellnessWhen(context, session.startsAt), style: context.type.cardTitle),
                const SizedBox(height: 2),
                Text(subtitle, style: context.type.caption, maxLines: 2, overflow: TextOverflow.ellipsis),
                const SizedBox(height: 2),
                Text(
                  wellnessPriceLabel(context, l10n, session.priceCents, session.paymentMode),
                  style: context.type.caption.copyWith(color: colors.primary),
                ),
              ],
            ),
          ),
          if (trailing != null)
            trailing!
          else if (mine != null)
            ArahBadge(mine == 'Confirmed' ? l10n.wellnessStatusConfirmed : l10n.wellnessStatusAwaitingPayment,
                tone: mine == 'Confirmed' ? ArahTone.canopy : ArahTone.alert, symbol: 'event_available')
          else if (onBook != null && session.canBook)
            ArahButton(label: l10n.wellnessBook, size: ArahButtonSize.sm, onPressed: onBook),
        ],
      ),
    );
  }
}

/// Linha de revisão (ícone, rótulo, valor), como o `ReviewRow` do handoff.
class WellnessReviewRow extends StatelessWidget {
  const WellnessReviewRow({super.key, required this.symbol, required this.label, required this.value, this.accent = false});

  final String symbol;
  final String label;
  final String value;
  final bool accent;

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
          Flexible(
            child: Text(
              value,
              textAlign: TextAlign.end,
              style: accent ? context.type.cardTitle.copyWith(color: context.appColors.primary) : context.type.bodySm,
            ),
          ),
        ],
      ),
    );
  }
}

/// Estrela, média e quantidade ("★ 4,8 (12)").
class WellnessRating extends StatelessWidget {
  const WellnessRating({super.key, required this.average, required this.count});

  final double average;
  final int count;

  @override
  Widget build(BuildContext context) {
    final locale = Localizations.localeOf(context).toLanguageTag();
    final text = NumberFormat('0.0', locale).format(average);
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        ArahMaterialSymbol('star', size: 14, color: ArahTone.alert.color, fill: 1),
        const SizedBox(width: 2),
        Text('$text ($count)', style: context.type.caption.copyWith(color: context.appColors.onSurface)),
      ],
    );
  }
}

/// Rodapé das listas em páginas: "Carregar mais" enquanto houver, e o aviso quando a próxima página falha.
List<Widget> wellnessPagedFooter<T>(BuildContext context, PagedListState<T> state, VoidCallback loadMore) {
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
