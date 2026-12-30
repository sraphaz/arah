import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/providers/main_shell_tab_provider.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../feed/presentation/providers/composer_suggestion_provider.dart';
import '../../data/models/me_profile.dart';

/// Quanto dura a chegada.
const newcomerPeriod = Duration(days: 7);

/// Primeira semana e ainda sem posts nem conexões: os zeros dariam a impressão de estar devendo.
bool isNewcomer(MeProfile profile, DateTime now) =>
    now.difference(profile.createdAtUtc) < newcomerPeriod &&
    (profile.postsCount ?? 0) == 0 &&
    (profile.connectionsCount ?? 0) == 0;

/// Convites para começar, no lugar dos números do perfil. Sem pontos nem ranking.
class WelcomeSteps extends ConsumerWidget {
  const WelcomeSteps({super.key, required this.hasInterests, required this.onInterests});

  final bool hasInterests;
  final VoidCallback onInterests;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    void compose(String text) {
      ref.read(composerSuggestionProvider.notifier).state = text;
      ref.read(mainShellTabProvider.notifier).state = 2;
    }

    final steps = [
      ('forum', l10n.welcomeHello, l10n.welcomeHelloHint, () => compose(l10n.welcomeHelloText)),
      if (!hasInterests) ('interests', l10n.welcomeInterests, l10n.welcomeInterestsHint, onInterests),
      ('place', l10n.welcomePlace, l10n.welcomePlaceHint, () => compose(l10n.welcomePlaceText)),
    ];
    return Column(
      key: const ValueKey('welcome-steps'),
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahSectionLabel(l10n.welcomeStepsTitle, symbol: 'eco'),
        for (final (symbol, title, hint, onTap) in steps) ...[
          const SizedBox(height: ArahSpace.sm),
          ArahListItem(
            leading: ArahIconTile(symbol: symbol, tone: ArahTone.canopy, size: 38),
            title: title,
            subtitle: hint,
            trailing: const ArahChevron(),
            onTap: onTap,
          ),
        ],
      ],
    );
  }
}
