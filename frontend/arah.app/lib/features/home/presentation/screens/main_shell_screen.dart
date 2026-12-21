import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/geo/geo_location_provider.dart';
import '../../../../core/providers/main_shell_tab_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/theme/app_design_tokens.dart';
import '../../../../core/theme/app_theme.dart';
import '../../../../core/theme/handoff_paint.dart';
import '../../../../core/widgets/arah_app_bar.dart';
import '../../../../core/widgets/arah_scaffold.dart';
import '../../../../core/widgets/arah_material_symbol.dart';
import '../../../../core/widgets/arah_top_bar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/widgets/email_confirmation_banner.dart';
import '../../../explore/presentation/screens/explore_screen.dart';
import '../../../feed/presentation/screens/create_post_screen.dart';
import '../../../feed/presentation/screens/feed_screen.dart';
import '../../../profile/presentation/screens/profile_screen.dart';
import '../../../services/presentation/screens/my_territory_screen.dart';
import '../widgets/create_intent_sheet.dart';

/// Shell principal (ADR-026, redesign B): Feed · Explorar · Criar · Território · Perfil.
/// O botão central abre a folha de intenção; "Compartilhar" abre o compositor (aba 2).
/// TopBar: território + Mensagens + Notificações.
class MainShellScreen extends ConsumerStatefulWidget {
  const MainShellScreen({super.key});

  @override
  ConsumerState<MainShellScreen> createState() => _MainShellScreenState();
}

class _MainShellScreenState extends ConsumerState<MainShellScreen> {
  void _setTab(int index) =>
      ref.read(mainShellTabProvider.notifier).state = index;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      ref.read(geoLocationStateProvider.notifier).fetch();
    });
  }

  List<Widget> _buildScreens() => [
        FeedScreen(onGoToCreatePost: () => _setTab(2)),
        const ExploreScreen(),
        CreatePostScreen(onSuccess: () => _setTab(0)),
        const MyTerritoryScreen(),
        const ProfileScreen(),
      ];

  @override
  Widget build(BuildContext context) {
    final currentIndex = ref.watch(mainShellTabProvider);
    final l10n = AppLocalizations.of(context)!;

    return Theme(
      data: AppTheme.dark,
      child: ArahScaffold(
        extendBody: true,
        body: Stack(
          fit: StackFit.expand,
          children: [
            const ColoredBox(color: AppDesignTokens.surface),
            // Fundo do `Device` do handoff.
            const DecoratedBox(
              decoration: BoxDecoration(gradient: handoffDeviceBackground),
            ),
            Column(
              children: [
                // Como no handoff: a barra do território só no Feed; as
                // outras abas têm o título da seção.
                if (currentIndex == 0)
                  const ArahTopBar()
                else
                  ArahAppBar(
                    showBack: false,
                    // Busca do território à mão em Explorar e em Território (no Feed, na barra do território).
                    actions: currentIndex == 1 || currentIndex == 3
                        ? [
                            IconButton(
                              key: const ValueKey('shell-search'),
                              tooltip: l10n.searchOpen,
                              onPressed: () => context.push('/search'),
                              icon: const ArahMaterialSymbol('search', size: 24, color: AppDesignTokens.onSurfaceSubtle),
                            ),
                          ]
                        : null,
                    title: Text(switch (currentIndex) {
                      1 => l10n.explore,
                      2 => l10n.post,
                      3 => l10n.myTerritoryTitle,
                      _ => l10n.profile,
                    }),
                  ),
                // Ação recusada por falta de e-mail confirmado: aviso com o reenvio do link.
                const EmailConfirmationBanner(),
                // Como no handoff, o conteúdo rola por baixo da barra inferior
                // (extendBody); as listas usam o padding inferior do MediaQuery.
                Expanded(
                  child: IndexedStack(
                    index: currentIndex,
                    children: _buildScreens(),
                  ),
                ),
              ],
            ),
          ],
        ),
        bottomNavigationBar: _MainShellBottomNav(
          currentIndex: currentIndex,
          onSelect: (index) {
            if (index != 2) {
              _setTab(index);
              return;
            }
            showCreateIntentSheet(
              context,
              onShare: () => _setTab(2),
              territoryId: ref.read(selectedTerritoryIdValueProvider),
            );
          },
          labels: (
            feed: 'Feed',
            explore: l10n.explore,
            post: l10n.navCreate,
            services: l10n.navTerritory,
            profile: l10n.profile,
          ),
        ),
      ),
    );
  }
}

class _MainShellBottomNav extends StatelessWidget {
  const _MainShellBottomNav({
    required this.currentIndex,
    required this.onSelect,
    required this.labels,
  });

  final int currentIndex;
  final ValueChanged<int> onSelect;
  final ({
    String feed,
    String explore,
    String post,
    String services,
    String profile,
  }) labels;

  @override
  Widget build(BuildContext context) {
    final items = <_NavItem>[
      _NavItem(index: 0, label: labels.feed, symbol: 'eco'),
      _NavItem(index: 1, label: labels.explore, symbol: 'explore'),
      _NavItem(index: 2, label: labels.post, symbol: 'add', isCenter: true),
      _NavItem(index: 3, label: labels.services, symbol: 'forest'),
      _NavItem(index: 4, label: labels.profile, symbol: 'person'),
    ];

    return DecoratedBox(
      decoration: BoxDecoration(
        gradient: LinearGradient(
          begin: Alignment.topCenter,
          end: Alignment.bottomCenter,
          // linear-gradient(to top, #0B0C0A 64%, transparente)
          colors: [
            AppDesignTokens.surface.withValues(alpha: 0),
            AppDesignTokens.surface,
          ],
          stops: const [0.0, 0.36],
        ),
        border: const Border(top: BorderSide(color: ArahColors.navBorder)),
      ),
      child: SafeArea(
        top: false,
        child: Padding(
          // 10 de padding + 1 da borda superior (o DecoratedBox não recua o filho).
          padding: const EdgeInsets.fromLTRB(12, 11, 12, 30),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.end,
            children: items.map((item) {
              if (item.isCenter) {
                return SizedBox(
                  // 54 + padding padrão do <button> (6 de cada lado).
                  width: 66,
                  child: _CenterNavButton(
                    label: item.label,
                    selected: currentIndex == item.index,
                    onTap: () => onSelect(item.index),
                  ),
                );
              }
              return Expanded(
                child: _EdgeNavButton(
                  label: item.label,
                  symbol: item.symbol,
                  selected: currentIndex == item.index,
                  onTap: () => onSelect(item.index),
                ),
              );
            }).toList(),
          ),
        ),
      ),
    );
  }
}

class _NavItem {
  const _NavItem({
    required this.index,
    required this.label,
    required this.symbol,
    this.isCenter = false,
  });

  final int index;
  final String label;
  final String symbol;
  final bool isCenter;
}

class _EdgeNavButton extends StatelessWidget {
  const _EdgeNavButton({
    required this.label,
    required this.symbol,
    required this.selected,
    required this.onTap,
  });

  final String label;
  final String symbol;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Colors.transparent,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(16),
        child: Padding(
          // <button> sem padding no CSS herda 1px 6px do navegador.
          padding: const EdgeInsets.symmetric(vertical: 1, horizontal: 6),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              ArahMaterialSymbol(
                symbol,
                size: 25,
                fill: selected ? 1 : 0,
                weight: selected ? 500 : 400,
                color: selected
                    ? AppDesignTokens.primary
                    : AppDesignTokens.onSurfaceSubtle,
              ),
              const SizedBox(height: 5),
              Text(
                label,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: (selected ? ArahType.navLabel.withWeight(FontWeight.w600) : ArahType.navLabel).copyWith(color: selected ? AppDesignTokens.primary : AppDesignTokens.onSurfaceSubtle),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _CenterNavButton extends StatelessWidget {
  const _CenterNavButton({
    required this.label,
    required this.selected,
    required this.onTap,
  });

  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Colors.transparent,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(18),
        child: Padding(
          padding: const EdgeInsets.symmetric(vertical: 1, horizontal: 6),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Container(
                width: 54,
                height: 40,
                decoration: BoxDecoration(
                  borderRadius: BorderRadius.circular(16),
                  gradient: ArahGradients.green,
                  boxShadow: ArahShadows.greenGlow,
                ),
                child: const Center(
                  child: ArahMaterialSymbol(
                    'add',
                    size: 26,
                    color: AppDesignTokens.textOnAccent,
                    weight: 500,
                  ),
                ),
              ),
              const SizedBox(height: 5),
              Text(
                label,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: ArahType.navLabel,
              ),
            ],
          ),
        ),
      ),
    );
  }
}
