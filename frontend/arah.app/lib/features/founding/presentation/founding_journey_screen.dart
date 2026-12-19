import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/geo/geo_location_provider.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/current_territory_name_provider.dart';
import '../../../core/providers/territory_provider.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../core/widgets/arah_journey_shell.dart';
import '../../../l10n/app_localizations.dart';
import '../../membership/presentation/providers/membership_provider.dart';
import '../data/territory_founding.dart';
import 'founding_providers.dart';

/// "Seja a primeira pessoa daqui": o que é fundar, confirmar pela localização e boas-vindas.
class FoundingJourneyScreen extends ConsumerStatefulWidget {
  const FoundingJourneyScreen({super.key});

  @override
  ConsumerState<FoundingJourneyScreen> createState() => _FoundingJourneyScreenState();
}

class _FoundingJourneyScreenState extends ConsumerState<FoundingJourneyScreen> {
  int _step = 0;
  bool _sending = false;
  String? _problem;

  void _close() {
    if (_sending) return;
    if (context.canPop()) {
      context.pop();
    } else {
      context.go('/home');
    }
  }

  Future<void> _found(String territoryId, String territoryName) async {
    final l10n = AppLocalizations.of(context)!;
    setState(() {
      _sending = true;
      _problem = null;
    });
    // Posição de agora (não a guardada, que pode ser antiga).
    // Falha ao pedir a permissão (ex.: outro pedido em andamento) conta como "sem localização".
    final position = await ref.read(geoLocationStateProvider.notifier).fetch().catchError((Object _) => null);
    if (!mounted) return;
    if (position == null) {
      setState(() {
        _sending = false;
        _problem = l10n.foundingNoLocation;
      });
      return;
    }
    try {
      await ref.read(territoryFoundingRepositoryProvider).found(
            territoryId,
            latitude: position.latitude,
            longitude: position.longitude,
          );
      ref.invalidate(territoryFoundingProvider(territoryId));
      await ref.read(membershipProvider.notifier).refresh();
      if (!mounted) return;
      setState(() {
        _sending = false;
        _step = 2;
      });
    } catch (e) {
      if (!mounted) return;
      ref.invalidate(territoryFoundingProvider(territoryId));
      final status = e is ApiException ? e.statusCode : null;
      setState(() {
        _sending = false;
        _problem = switch (status) {
          400 => l10n.foundingOutside(territoryName),
          409 => l10n.foundingTaken(territoryName),
          403 => l10n.foundingDisabled,
          _ => e is ApiException ? e.userMessage : l10n.foundingError,
        };
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider) ?? '';
    final territoryName = ref.watch(currentTerritoryNameProvider) ?? l10n.residencyJourneyReviewTerritory;
    final foundingAsync = ref.watch(territoryFoundingProvider(territoryId));
    // Sem a situação ainda (carregando ou com erro): mostra isso, não uma recusa.
    if (_step == 0 && !foundingAsync.hasValue) {
      return ArahPage(
        title: l10n.foundingTitle,
        body: foundingAsync.hasError
            ? ArahPageMessage(
                child: ArahErrorState(
                  message: l10n.errorLoad,
                  retryLabel: l10n.tryAgain,
                  onRetry: () => ref.invalidate(territoryFoundingProvider(territoryId)),
                ),
              )
            : const Center(child: CircularProgressIndicator()),
      );
    }
    final founding = foundingAsync.valueOrNull ?? TerritoryFounding(territoryId: territoryId);

    return PopScope(
      canPop: !_sending,
      child: ArahJourneyShell(
        title: l10n.foundingTitle,
        currentStep: _step,
        totalSteps: 3,
        onClose: _close,
        onBack: _step == 1 && !_sending ? () => setState(() => _step = 0) : null,
        primaryActionLabel: switch (_step) {
          // Já fundado por outra pessoa: o caminho é pedir para morar.
          0 when founding.isTaken => l10n.confirmResidency,
          0 => l10n.continueButton,
          1 => l10n.foundingUseLocation,
          _ => l10n.foundingGoToTerritory,
        },
        primaryLoading: _sending,
        primaryEnabled: !_sending && (_step != 0 || founding.canFound || founding.isTaken),
        onPrimaryAction: _sending
            ? null
            : switch (_step) {
                0 when founding.isTaken => () => context.go('/residency-journey'),
                0 => founding.canFound ? () => setState(() => _step = 1) : null,
                1 => () => _found(territoryId, territoryName),
                _ => () => context.go('/home'),
              },
        secondaryActionLabel: _step == 2 ? l10n.foundingCopyInvite : null,
        onSecondaryAction: _step == 2
            ? () async {
                await Clipboard.setData(ClipboardData(text: l10n.foundingInviteText(territoryName)));
                if (context.mounted) showSuccessSnackBar(context, l10n.foundingInviteCopied);
              }
            : null,
        child: switch (_step) {
          0 => _Intro(founding: founding, territoryName: territoryName),
          1 => _Confirm(territoryName: territoryName, problem: _problem),
          _ => _Welcome(founding: founding, territoryName: territoryName),
        },
      ),
    );
  }
}

class _Intro extends StatelessWidget {
  const _Intro({required this.founding, required this.territoryName});

  final TerritoryFounding founding;
  final String territoryName;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    // Território que já tem quem fundou: não diz "ninguém mora aqui" nem "seja a primeira pessoa".
    if (founding.isTaken) {
      return Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.foundingTakenTitle(territoryName), style: context.type.title),
          const SizedBox(height: ArahSpace.lg),
          const Center(child: ArahIconTile(symbol: 'groups', tone: ArahTone.canopy, size: 72)),
          const SizedBox(height: ArahSpace.lg),
          Text(l10n.foundingTaken(territoryName), style: context.type.bodySm, textAlign: TextAlign.center),
        ],
      );
    }
    final points = [
      ('my_location', l10n.foundingPointLocation),
      ('verified_user', l10n.foundingPointCurator),
      ('groups', l10n.foundingPointUntil(foundingResidentsLabel(l10n, founding.residentGoal), foundingDaysLabel(l10n, founding.foundingDays))),
      ('how_to_vote', l10n.foundingPointElection),
    ];
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.foundingIntroTitle(territoryName), style: context.type.title),
        const SizedBox(height: ArahSpace.xxs),
        Text(l10n.foundingIntroLead, style: context.type.caption),
        const SizedBox(height: ArahSpace.lg),
        for (final (symbol, text) in points)
          Padding(
            padding: const EdgeInsets.only(bottom: ArahSpace.sm),
            child: ArahCard(
              padding: const EdgeInsets.all(ArahSpace.md),
              child: Row(
                children: [
                  ArahIconTile(symbol: symbol, tone: ArahTone.canopy, size: 38),
                  const SizedBox(width: ArahSpace.md),
                  Expanded(child: Text(text, style: context.type.bodySm)),
                ],
              ),
            ),
          ),
        if (!founding.canFound) ...[
          const SizedBox(height: ArahSpace.sm),
          ArahNotice(
            symbol: 'warning',
            tone: ArahTone.alert,
            child: Text(
              l10n.foundingNotForYou,
              style: context.type.bodySm,
            ),
          ),
        ],
      ],
    );
  }
}

class _Confirm extends StatelessWidget {
  const _Confirm({required this.territoryName, required this.problem});

  final String territoryName;
  final String? problem;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.foundingConfirmTitle, style: context.type.title),
        const SizedBox(height: ArahSpace.xxs),
        Text(l10n.foundingConfirmLead(territoryName), style: context.type.caption),
        const SizedBox(height: ArahSpace.lg),
        const Center(child: ArahIconTile(symbol: 'location_on', tone: ArahTone.water, size: 72)),
        const SizedBox(height: ArahSpace.lg),
        Text(l10n.foundingPrivacy, style: context.type.caption, textAlign: TextAlign.center),
        if (problem != null) ...[
          const SizedBox(height: ArahSpace.lg),
          ArahNotice(symbol: 'warning', tone: ArahTone.alert, child: Text(problem!, style: context.type.bodySm)),
        ],
      ],
    );
  }
}

class _Welcome extends StatelessWidget {
  const _Welcome({required this.founding, required this.territoryName});

  final TerritoryFounding founding;
  final String territoryName;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const Center(child: ArahIconTile(symbol: 'emoji_events', tone: ArahTone.canopy, size: 72)),
        const SizedBox(height: ArahSpace.lg),
        Text(l10n.foundingWelcomeTitle(territoryName), style: context.type.title, textAlign: TextAlign.center),
        const SizedBox(height: ArahSpace.sm),
        Text(
          l10n.foundingWelcomeBody(foundingResidentsLabel(l10n, founding.residentGoal), foundingDaysLabel(l10n, founding.foundingDays)),
          style: context.type.bodySm,
          textAlign: TextAlign.center,
        ),
      ],
    );
  }
}

/// "1 morador" ou "N moradores" (singular quando a meta é 1).
String foundingResidentsLabel(AppLocalizations l10n, int count) =>
    count == 1 ? l10n.foundingOneResident : l10n.foundingResidentsCount('$count');

/// "1 dia" ou "N dias".
String foundingDaysLabel(AppLocalizations l10n, int count) =>
    count == 1 ? l10n.foundingOneDay : l10n.foundingDaysCount('$count');
