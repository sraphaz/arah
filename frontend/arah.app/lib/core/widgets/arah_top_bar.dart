import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../providers/current_territory_name_provider.dart';
import '../theme/app_design_tokens.dart';
import '../theme/handoff_paint.dart';
import '../../features/chat/presentation/providers/chat_provider.dart';
import '../../l10n/app_localizations.dart';
import '../../features/notifications/presentation/providers/notifications_provider.dart';
import '../../features/territories/presentation/widgets/territory_indicator_bar.dart';
import 'arah_material_symbol.dart';

/// TopBar território-primeiro (ADR-021): território ativo + Mensagens + Notificações.
class ArahTopBar extends ConsumerWidget {
  const ArahTopBar({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final territory = ref.watch(currentTerritoryItemProvider);
    final notifications = ref.watch(notificationsProvider);
    final hasUnreadNotifications =
        notifications.items.any((item) => !item.isRead);
    final hasUnreadChat = ref.watch(chatHasUnreadProvider);
    final territoryName = territory != null && territory.name.isNotEmpty
        ? territory.name
        : l10n.chooseTerritory;

    // Handoff: TopBar (chrome.jsx) — padding 6/16/14, gap 10. Os botões têm
    // 44px de alvo (40 visíveis), então padding e gaps perdem 2px por lado.
    return SafeArea(
      bottom: false,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(16, 6 - _hitInset, 16 - _hitInset, 14 - _hitInset),
        child: Row(
          children: [
            Expanded(
              child: GestureDetector(
                behavior: HitTestBehavior.opaque,
                onTap: () =>
                    TerritoryIndicatorBar.showTerritorySelectorSheet(context),
                child: Row(
                  children: [
                    Container(
                      width: 40,
                      height: 40,
                      decoration: BoxDecoration(
                        borderRadius: BorderRadius.circular(13),
                        border: Border.all(color: HandoffSurface.lineHi),
                        gradient: const CssLinearGradient(
                          angle: 150,
                          colors: [HandoffColors.logoTileStart, HandoffColors.logoTileEnd],
                        ),
                        boxShadow: HandoffSurface.shadowSoft,
                      ),
                      foregroundDecoration: const InsetTopHighlight(
                        borderRadius: 13,
                      ),
                      alignment: Alignment.center,
                      child: Image.asset(
                        'assets/images/arah-logo.png',
                        height: 28,
                        fit: BoxFit.fitHeight,
                        filterQuality: FilterQuality.high,
                      ),
                    ),
                    const SizedBox(width: 10),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Text(
                            l10n.topBarTerritoryLabel.toUpperCase(),
                            style: hSans(10.5,
                                weight: FontWeight.w600,
                                letterSpacing: 1.2,
                                color: AppDesignTokens.onSurfaceSubtle),
                          ),
                          const SizedBox(height: 1),
                          Row(
                            children: [
                              Flexible(
                                child: Text(
                                  territoryName,
                                  style: hDisplay(19, letterSpacing: -0.3),
                                  maxLines: 1,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                              const SizedBox(width: 5),
                              const ArahMaterialSymbol(
                                'unfold_more',
                                size: 17,
                                color: AppDesignTokens.onSurfaceSubtle,
                              ),
                            ],
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(width: 10 - _hitInset),
            _TopIconButton(
              key: const ValueKey('top-bar-search'),
              tooltip: l10n.searchOpen,
              symbol: 'search',
              showBadge: false,
              onPressed: () => context.push('/search'),
            ),
            const SizedBox(width: 10 - 2 * _hitInset),
            _TopIconButton(
              tooltip: l10n.chat,
              symbol: 'forum',
              showBadge: hasUnreadChat,
              onPressed: () => context.push('/chat'),
            ),
            const SizedBox(width: 10 - 2 * _hitInset),
            _TopIconButton(
              tooltip: l10n.notifications,
              symbol: 'notifications',
              showBadge: hasUnreadNotifications,
              onPressed: () => context.push('/notifications'),
            ),
          ],
        ),
      ),
    );
  }
}

/// Alvo de toque dos botões da top bar e quanto ele passa do desenho (40px).
const double _hitSize = 44;
const double _hitInset = (_hitSize - 40) / 2;

class _TopIconButton extends StatelessWidget {
  const _TopIconButton({
    super.key,
    required this.tooltip,
    required this.symbol,
    required this.showBadge,
    required this.onPressed,
  });

  final String tooltip;
  final String symbol;
  final bool showBadge;
  final VoidCallback onPressed;

  @override
  Widget build(BuildContext context) {
    return Tooltip(
      message: tooltip,
      child: Material(
        color: Colors.transparent,
        // Alvo de toque de 44px; o desenho continua com 40px.
        child: InkWell(
          onTap: onPressed,
          borderRadius: BorderRadius.circular(14),
          child: SizedBox.square(
            dimension: _hitSize,
            child: Center(
              child: Container(
            width: 40,
            height: 40,
            decoration: BoxDecoration(
              borderRadius: BorderRadius.circular(12),
              border: Border.all(color: HandoffSurface.line),
            ),
            child: Stack(
              children: [
                Center(
                  child: ArahMaterialSymbol(
                    symbol,
                    size: 21,
                    color: AppDesignTokens.onSurfaceMuted,
                  ),
                ),
                if (showBadge)
                  Positioned(
                    top: 7,
                    right: 8,
                    child: Container(
                      width: 8,
                      height: 8,
                      decoration: BoxDecoration(
                        shape: BoxShape.circle,
                        color: AppDesignTokens.warning,
                        border: Border.all(
                            color: AppDesignTokens.surfaceElevated, width: 1.5),
                      ),
                    ),
                  ),
              ],
            ),
          ),
            ),
          ),
        ),
      ),
    );
  }
}
