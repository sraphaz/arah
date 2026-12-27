import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../marketplace/presentation/screens/product_detail_screen.dart' show RatingStars, starsLabel;
import '../data/stay.dart';
import 'stay_widgets.dart';
import 'stays_providers.dart';

/// O que disse quem se hospedou, as avaliações mais novas primeiro.
class StayReviewsSection extends ConsumerWidget {
  const StayReviewsSection({super.key, required this.listingId, required this.rating});

  final String listingId;
  final StayRating rating;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final state = ref.watch(stayReviewsProvider(listingId));
    final notifier = ref.read(stayReviewsProvider(listingId).notifier);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahEyebrow(l10n.ratingsTitle),
        const SizedBox(height: ArahSpace.sm),
        StayRatingStars(rating: rating),
        const SizedBox(height: ArahSpace.sm),
        if (state.items.isEmpty && state.isLoading)
          const Center(child: CircularProgressIndicator())
        else if (state.items.isEmpty && state.error != null)
          ArahErrorState(message: l10n.ratingsLoadError, retryLabel: l10n.tryAgain, onRetry: notifier.refresh)
        else
          for (final review in state.items) _ReviewCard(review: review),
        ...stayListFooter(context, state, notifier.loadMore),
      ],
    );
  }
}

class _ReviewCard extends StatelessWidget {
  const _ReviewCard({required this.review});

  final StayReview review;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: ArahSpace.sm),
      child: ArahCard(
        padding: const EdgeInsets.all(ArahSpace.md),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                ArahAvatar(name: review.authorName.isEmpty ? '?' : review.authorName, size: 28),
                const SizedBox(width: ArahSpace.sm),
                Expanded(child: Text(review.authorName, style: context.type.cardTitle)),
                const SizedBox(width: ArahSpace.sm),
                RatingStars(value: review.rating.toDouble(), size: 14),
              ],
            ),
            if (review.comment case final comment?) ...[
              const SizedBox(height: ArahSpace.sm),
              Text(comment, style: context.type.body),
            ],
            const SizedBox(height: ArahSpace.xs),
            Text(relativeTimeLabel(context, review.createdAt), style: context.type.caption),
          ],
        ),
      ),
    );
  }
}

/// Abre a avaliação da estadia: de 1 a 5 estrelas e um comentário opcional.
Future<void> showStayReviewSheet(BuildContext context, StayRequest request) => showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => StayReviewSheet(request: request),
    );

class StayReviewSheet extends ConsumerStatefulWidget {
  const StayReviewSheet({super.key, required this.request});

  final StayRequest request;

  @override
  ConsumerState<StayReviewSheet> createState() => _StayReviewSheetState();
}

class _StayReviewSheetState extends ConsumerState<StayReviewSheet> {
  int _stars = 0;
  final _comment = TextEditingController();
  bool _sending = false;
  String? _error;

  @override
  void dispose() {
    _comment.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() {
      _sending = true;
      _error = null;
    });
    try {
      await ref.read(staysActionsProvider).review(widget.request, rating: _stars, comment: _comment.text);
      if (!mounted) return;
      Navigator.of(context).pop();
      showSuccessSnackBar(context, l10n.ratingSent);
    } catch (e) {
      // A folha fica aberta, com o que a pessoa escreveu, e o erro nela: um aviso no rodapé ficaria escondido atrás.
      if (!mounted) return;
      setState(() {
        _sending = false;
        _error = e is ApiException ? e.userMessage : l10n.ratingError;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: ListView(
        shrinkWrap: true,
        padding: const EdgeInsets.fromLTRB(ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.xl),
        children: [
          Text(l10n.wellnessReviewTitle, style: context.type.cardTitle),
          const SizedBox(height: ArahSpace.xxs),
          Text(widget.request.listingTitle, style: context.type.bodySm),
          const SizedBox(height: ArahSpace.md),
          // Quebra a linha em telas estreitas em vez de encolher os alvos de toque.
          Wrap(
            alignment: WrapAlignment.center,
            children: [
              for (var i = 1; i <= 5; i++)
                IconButton(
                  tooltip: starsLabel(l10n, i),
                  onPressed: _sending ? null : () => setState(() => _stars = i),
                  icon: ArahMaterialSymbol(
                    'star',
                    size: 32,
                    fill: i <= _stars ? 1 : 0,
                    color: i <= _stars ? ArahTone.alert.color : context.appColors.onSurfaceVariant,
                  ),
                ),
            ],
          ),
          const SizedBox(height: ArahSpace.md),
          TextField(
            controller: _comment,
            enabled: !_sending,
            minLines: 2,
            maxLines: 4,
            maxLength: StayReview.maxCommentLength,
            textCapitalization: TextCapitalization.sentences,
            decoration: InputDecoration(hintText: l10n.ratingCommentHint),
          ),
          const SizedBox(height: ArahSpace.md),
          if (_error case final error?) ...[
            Semantics(
              liveRegion: true,
              child: ArahNotice(symbol: 'warning', tone: ArahTone.alert, child: Text(error, style: context.type.bodySm)),
            ),
            const SizedBox(height: ArahSpace.md),
          ],
          ArahButton(
            label: l10n.ratingSubmit,
            symbol: 'star',
            expand: true,
            loading: _sending,
            onPressed: _stars == 0 || _sending ? null : _send,
          ),
        ],
      ),
    );
  }
}
