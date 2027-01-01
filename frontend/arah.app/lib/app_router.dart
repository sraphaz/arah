import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:latlong2/latlong.dart';

import 'core/config/app_config.dart';
import 'core/design_system_gallery_screen.dart';
import 'core/design_system.dart';
import 'l10n/app_localizations.dart';
import 'core/links/app_links.dart';
import 'features/marketplace/presentation/screens/producers_screen.dart';
import 'features/marketplace/presentation/screens/product_link_screen.dart';
import 'features/territories/presentation/screens/join_territory_screen.dart';
import 'features/services/presentation/screens/services_hub_screen.dart';
import 'core/providers/territory_provider.dart';
import 'core/theme/arah_motion.dart';
import 'core/widgets/arah_scaffold.dart';
import 'core/widgets/arah_loading_indicator.dart';
import 'features/marketplace/presentation/screens/open_store_journey_screen.dart';
import 'features/marketplace/presentation/screens/place_claims_screen.dart';
import 'features/marketplace/presentation/screens/territory_fees_screen.dart';
import 'features/payments/presentation/receiving_account_screen.dart';
import 'features/membership/presentation/screens/residency_requests_screen.dart';
import 'features/intelligence/presentation/intelligence_alert_screen.dart';
import 'features/intelligence/presentation/intelligence_policy_screen.dart';
import 'features/purchases/presentation/purchases_screen.dart';
import 'features/territories/presentation/screens/territory_features_screen.dart';
import 'features/territories/presentation/screens/territory_data_sources_screen.dart';
import 'features/curation/presentation/curation_validations_screen.dart';
import 'features/demands/presentation/demand_detail_screen.dart';
import 'features/group_buys/presentation/group_buy_detail_screen.dart';
import 'features/group_buys/presentation/group_buys_screen.dart';
import 'features/stays/presentation/stay_detail_screen.dart';
import 'features/stays/presentation/stays_screen.dart';
import 'features/deliveries/presentation/deliveries_screen.dart';
import 'features/founding/presentation/founding_journey_screen.dart';
import 'features/deliveries/presentation/delivery_detail_screen.dart';
import 'features/demands/presentation/demands_screen.dart';
import 'features/demands/presentation/trades_screen.dart';
import 'features/metrics/presentation/metrics_screen.dart';
import 'features/territory_finance/presentation/territory_finance_screen.dart';
import 'features/projects/presentation/project_detail_screen.dart';
import 'features/projects/presentation/projects_screen.dart';
import 'features/profile/presentation/screens/person_profile_screen.dart';
import 'features/auth/presentation/screens/login_screen.dart';
import 'features/auth/presentation/screens/confirm_email_screen.dart';
import 'features/auth/presentation/screens/reset_password_screen.dart';
import 'features/auth/presentation/providers/auth_state_provider.dart';
import 'features/home/presentation/screens/main_shell_screen.dart';
import 'features/map/presentation/screens/map_screen.dart';
import 'features/events/data/models/event_item.dart';
import 'features/events/presentation/screens/event_link_screen.dart';
import 'features/insights/presentation/territory_insights_screen.dart';
import 'features/search/search_screen.dart';
import 'features/events/presentation/screens/events_screen.dart';
import 'features/connections/presentation/screens/connection_privacy_screen.dart';
import 'features/connections/presentation/screens/connections_screen.dart';
import 'features/alerts/presentation/screens/alerts_screen.dart';
import 'features/membership/presentation/screens/membership_screen.dart';
import 'features/membership/presentation/screens/residency_journey_screen.dart';
import 'features/marketplace/presentation/screens/marketplace_screen.dart';
import 'features/marketplace/presentation/screens/checkout_journey_screen.dart';
import 'features/marketplace/presentation/screens/add_product_journey_screen.dart';
import 'features/chat/presentation/screens/chat_list_screen.dart';
import 'features/services/presentation/screens/coming_soon_journey_screen.dart';
import 'features/chat/presentation/screens/chat_conversation_screen.dart';
import 'features/moderation/presentation/screens/moderation_screen.dart';
import 'features/governance/presentation/screens/create_voting_screen.dart';
import 'features/governance/presentation/screens/governance_screen.dart';
import 'features/feed/presentation/screens/post_detail_screen.dart';
import 'features/feed/presentation/screens/saved_screen.dart';
import 'features/profile/presentation/screens/settings_screen.dart';
import 'features/assets/presentation/screens/assets_screen.dart';
import 'features/subscriptions/presentation/screens/subscriptions_screen.dart';
import 'features/notifications/presentation/screens/notifications_screen.dart';
import 'features/onboarding/presentation/screens/onboarding_screen.dart';
import 'features/legal/data/models/policy_document.dart';
import 'features/legal/presentation/screens/policy_screen.dart';
import 'features/legal/presentation/widgets/policy_gate.dart';
import 'features/safety/presentation/screens/blocked_users_screen.dart';
import 'features/wallet/data/wallet.dart';
import 'features/wellness/presentation/wellness_offering_screen.dart';
import 'features/wellness/presentation/wellness_provider_screen.dart';
import 'features/wellness/presentation/wellness_screen.dart';
import 'features/wellness/presentation/wellness_space_screen.dart';
import 'features/wallet/presentation/fund_allocate_journey.dart';
import 'features/wallet/presentation/fund_screen.dart';
import 'features/wallet/presentation/wallet_credits_screen.dart';
import 'features/wallet/presentation/wallet_give_credit_journey.dart';
import 'features/wallet/presentation/wallet_receive_screen.dart';
import 'features/wallet/presentation/wallet_rules_screen.dart';
import 'features/wallet/presentation/wallet_screen.dart';
import 'features/wallet/presentation/wallet_send_journey.dart';
import 'features/wallet/presentation/wallet_settings_screen.dart';
import 'features/fiscal/presentation/merchant_fiscal_screen.dart';

GoRoute _fadeRoute({
  required String path,
  required Widget Function(BuildContext, GoRouterState) builder,
}) {
  return GoRoute(
    path: path,
    pageBuilder: (context, state) => ArahMotion.fadePage(
      key: state.pageKey,
      name: state.matchedLocation,
      child: builder(context, state),
    ),
  );
}

/// Links de e-mail chegam como caminho (`/reset-password?token=…`, `/events/{id}`, `/orders/{id}`), não como
/// `#/…`: o app abre a tela certa (o servidor web precisa devolver o app para esses caminhos). Caminho sem tela
/// própria cai na seção mais próxima; desconhecido vai para o início.
String initialLocationFor(Uri base) {
  if (base.fragment.isNotEmpty) return '/';
  final segments = base.pathSegments.where((s) => s.isNotEmpty && s != 'index.html').toList();
  if (segments.isEmpty) return '/';
  final first = segments.first;
  final query = base.hasQuery ? '?${base.query}' : '';
  final mapped = deepLinkRedirect(Uri(path: '/${segments.join('/')}', query: base.hasQuery ? base.query : null));
  if (mapped != null) return mapped;
  switch (first) {
    case 'orders':
      return '/marketplace';
    case 'events' ||
          'alerts' ||
          'marketplace' ||
          'reset-password' ||
          'confirm-email' ||
          'wallet' ||
          'join' ||
          'post' ||
          'projects' ||
          'products':
      return '/${segments.join('/')}$query';
    case 'chat' || 'group-buys' || 'stays' || 'deliveries' || 'demands' || 'people':
      return segments.length > 1 ? '/$first/${segments[1]}' : '/$first';
    default:
      return '/';
  }
}

/// Caminhos dos links (e-mail, App Links e Universal Links) que não são telas do app: a seção mais próxima.
/// `null` quando o caminho já é uma tela.
String? deepLinkRedirect(Uri uri) {
  final segments = uri.pathSegments.where((s) => s.isNotEmpty).toList();
  if (segments.length < 2) return null;
  return switch (segments.first) {
    // `/events/{id}` e `/events/new` são telas (EventLinkScreen, formulário); só o que for além disso cai na agenda.
    'events' => segments.length == 2 ? null : '/events',
    'alerts' => '/alerts',
    'orders' => '/marketplace',
    // Página pública aberta com o app instalado, ou num site que ainda não encaminha /p: abre o projeto no app.
    'p' when segments.length == 3 && segments[1] == 'projects' => '/projects/${Uri.encodeComponent(segments[2])}',
    _ => null,
  };
}

/// Rotas com guard de auth e onboarding: sem token → /login; com token sem território → /onboarding; com território → /home.
final goRouterProvider = Provider<GoRouter>((ref) {
  final config = ref.watch(appConfigProvider);
  final auth = ref.watch(authStateProvider);
  final territory = ref.watch(selectedTerritoryIdProvider);

  final hasToken = auth.valueOrNull?.accessToken != null &&
      (auth.valueOrNull!.accessToken.isNotEmpty);
  final territoryLoading = territory.isLoading;
  final hasTerritory = territory.valueOrNull != null && territory.valueOrNull!.isNotEmpty;

  final initialLocation = initialLocationFor(Uri.base);
  final pending = ref.watch(pendingLinkProvider);

  return GoRouter(
    initialLocation: initialLocation,
    redirect: (BuildContext context, GoRouterState state) {
      // Link aberto no app instalado (App Links / Universal Links) para um caminho sem tela própria.
      final linked = deepLinkRedirect(state.uri);
      if (linked != null) return linked;
      final location = state.matchedLocation;

      // Galeria do design system: sem login, só quando habilitada no build.
      if (location == '/design-system' && DesignSystemGalleryScreen.enabled) {
        return null;
      }
      // Nova senha pelo link do e-mail: abre com ou sem sessão.
      if (location == '/reset-password') return null;
      // Confirmação do e-mail pelo link: também abre com ou sem sessão.
      if (location == '/confirm-email') return null;
      // Termos e privacidade: quem ainda não tem conta precisa poder ler antes de se cadastrar.
      if (location == '/legal/terms' || location == '/legal/privacy') return null;
      if (auth.isLoading) return null;
      if (!hasToken) {
        if (location == '/login') return null;
        // Link que trouxe a pessoa: depois de entrar, volta para ele. Só o link, não qualquer tela:
        // quem saiu da conta não reabre onde estava.
        final target = state.uri.toString();
        if (location != '/' && (location == '/join' || target == initialLocation)) pending.keep(target);
        return '/login';
      }

      // Sem território salvo → onboarding (seleção). Com território → feed. O usuário só vira visitante ao concluir o onboarding.
      if (territoryLoading && location == '/') return null;
      if (!territoryLoading &&
          !pending.isEmpty &&
          (location == '/' || location == '/login' || location == '/home' || location == '/onboarding')) {
        return pending.take();
      }
      if (hasTerritory) {
        if (location == '/') return '/home';
        if (location == '/onboarding') return '/home';
      } else {
        if (location == '/') return '/onboarding';
        if (location == '/home') return '/onboarding';
      }
      if (location == '/login' && hasToken) return hasTerritory ? '/home' : '/onboarding';
      return null;
    },
    routes: [
      if (DesignSystemGalleryScreen.enabled)
        _fadeRoute(
          path: '/design-system',
          builder: (_, __) => const DesignSystemGalleryScreen(),
        ),
      GoRoute(
        path: '/',
        builder: (_, __) => const _SplashOrRedirect(),
      ),
      GoRoute(
        path: '/login',
        builder: (_, __) => LoginScreen(bffBaseUrl: config.bffBaseUrl),
      ),
      GoRoute(
        path: '/reset-password',
        builder: (_, state) => ResetPasswordScreen(
          email: state.uri.queryParameters['email'],
          token: state.uri.queryParameters['token'],
        ),
      ),
      GoRoute(
        path: '/confirm-email',
        builder: (_, state) => ConfirmEmailScreen(token: state.uri.queryParameters['token']),
      ),
      GoRoute(
        path: '/onboarding',
        builder: (_, __) => const PolicyGate(child: OnboardingScreen()),
      ),
      GoRoute(
        path: '/home',
        builder: (_, __) => const PolicyGate(child: MainShellScreen()),
      ),
      _fadeRoute(
        path: '/join',
        builder: (_, state) => PolicyGate(
          child: JoinTerritoryScreen(
            territoryId: state.uri.queryParameters['territoryId'] ?? '',
            to: state.uri.queryParameters['to'],
          ),
        ),
      ),
      _fadeRoute(
        path: '/products/:itemId',
        builder: (_, state) => ProductLinkScreen(
          itemId: state.pathParameters['itemId'] ?? '',
          query: state.uri.queryParameters['q'] ?? '',
        ),
      ),
      _fadeRoute(
        path: '/map',
        builder: (_, state) {
          final territoryId = state.uri.queryParameters['territoryId'];
          // ?lat=&lon=: abre centralizado num ponto (ex.: área de um alerta).
          final lat = double.tryParse(state.uri.queryParameters['lat'] ?? '');
          final lon = double.tryParse(state.uri.queryParameters['lon'] ?? '');
          return MapScreen(territoryId: territoryId, focus: lat != null && lon != null ? LatLng(lat, lon) : null);
        },
      ),
      _fadeRoute(
        path: '/events',
        builder: (_, state) {
          final territoryId = state.uri.queryParameters['territoryId'];
          return EventsScreen(territoryId: territoryId);
        },
      ),
      _fadeRoute(
        path: '/events/new',
        builder: (_, state) => EventCreateLinkScreen(
          territoryId: state.uri.queryParameters['territoryId'],
          tradeFair: state.uri.queryParameters['kind'] == 'trade-fair',
        ),
      ),
      _fadeRoute(
        path: '/events/:eventId',
        builder: (_, state) => EventLinkScreen(
          eventId: state.pathParameters['eventId'] ?? '',
          territoryId: state.uri.queryParameters['territoryId'],
          initial: state.extra is EventItem ? state.extra! as EventItem : null,
        ),
      ),
      _fadeRoute(
        path: '/insights',
        builder: (_, __) => const TerritoryInsightsScreen(),
      ),
      _fadeRoute(
        path: '/search',
        builder: (_, state) => SearchScreen(initialQuery: state.uri.queryParameters['q'] ?? ''),
      ),
      _fadeRoute(
        path: '/connections',
        builder: (_, __) => const ConnectionsScreen(),
      ),
      _fadeRoute(
        path: '/alerts',
        builder: (_, state) => AlertsScreen(openCreate: state.uri.queryParameters['create'] == '1'),
      ),
      _fadeRoute(
        path: '/membership',
        builder: (_, __) => const MembershipScreen(),
      ),
      _fadeRoute(
        path: '/residency-journey',
        builder: (_, __) => const ResidencyJourneyScreen(),
      ),
      _fadeRoute(
        path: '/marketplace',
        builder: (_, __) => const MarketplaceScreen(),
      ),
      _fadeRoute(
        path: '/producers',
        builder: (_, __) => const ProducersScreen(),
      ),
      _fadeRoute(
        path: '/checkout-journey',
        builder: (_, __) => const CheckoutJourneyScreen(),
      ),
      _fadeRoute(
        path: '/add-product-journey',
        builder: (_, state) {
          final itemId = state.uri.queryParameters['itemId'];
          return AddProductJourneyScreen(itemId: itemId);
        },
      ),
      _fadeRoute(
        path: '/coming-soon',
        builder: (_, state) {
          final title = state.uri.queryParameters['title'] ?? '';
          final phase = state.uri.queryParameters['phase'];
          return ComingSoonJourneyScreen(title: title, phase: phase);
        },
      ),
      _fadeRoute(
        path: '/chat',
        builder: (_, __) => const ChatListScreen(),
      ),
      _fadeRoute(
        path: '/chat/:conversationId',
        builder: (_, state) {
          final id = state.pathParameters['conversationId'] ?? '';
          final title = state.uri.queryParameters['title'];
          return ChatConversationScreen(conversationId: id, title: title);
        },
      ),
      _fadeRoute(
        path: '/moderation',
        builder: (_, __) => const ModerationScreen(),
      ),
      _fadeRoute(
        path: '/governance/new',
        builder: (_, state) => Consumer(
          builder: (context, ref, _) => CreateVotingScreen(
            territoryId: ref.watch(selectedTerritoryIdValueProvider) ?? '',
            initialType: state.uri.queryParameters['type'],
          ),
        ),
      ),
      _fadeRoute(
        path: '/governance/votings/:votingId',
        builder: (_, state) => GovernanceScreen(
          territoryId: state.uri.queryParameters['territoryId'],
          focusVotingId: state.pathParameters['votingId'],
        ),
      ),
      _fadeRoute(
        path: '/governance',
        builder: (_, state) {
          final territoryId = state.uri.queryParameters['territoryId'];
          return GovernanceScreen(territoryId: territoryId);
        },
      ),
      _fadeRoute(
        path: '/post',
        builder: (_, state) {
          final territoryId = state.uri.queryParameters['territoryId'] ?? '';
          final postId = state.uri.queryParameters['postId'] ?? '';
          return PostDetailScreen(territoryId: territoryId, postId: postId);
        },
      ),
      _fadeRoute(
        path: '/residency-requests',
        builder: (_, __) => const ResidencyRequestsScreen(),
      ),
      _fadeRoute(
        // Política da inteligência do território (curadoria ajusta; todo mundo vê).
        path: '/intelligence/policy',
        builder: (_, __) => const IntelligencePolicyScreen(),
      ),
      _fadeRoute(
        // Alerta da inteligência territorial: /intelligence/alert?id=... ou ?postId=... (do post no feed).
        path: '/intelligence/alert',
        builder: (_, state) => IntelligenceAlertScreen(
          alertId: state.uri.queryParameters['id'],
          postId: state.uri.queryParameters['postId'],
          territoryId: state.uri.queryParameters['territoryId'],
        ),
      ),
      _fadeRoute(
        path: '/territory-features',
        builder: (_, __) => const TerritoryFeaturesScreen(),
      ),
      _fadeRoute(
        path: '/territory-data-sources',
        builder: (_, __) => const TerritoryDataSourcesScreen(),
      ),
      _fadeRoute(
        path: '/curation-validations',
        builder: (_, __) => const CurationValidationsScreen(),
      ),
      _fadeRoute(
        path: '/territory-finance',
        builder: (_, __) => const TerritoryFinanceScreen(),
      ),
      _fadeRoute(
        // Diretório completo, aberto do fim de "Meu Território" (ADR-026).
        path: '/services',
        builder: (context, __) => ArahPage(
          title: AppLocalizations.of(context)!.allFeaturesTitle,
          body: const ServicesHubScreen(),
        ),
      ),
      _fadeRoute(
        path: '/metrics',
        builder: (_, __) => const MetricsScreen(),
      ),
      _fadeRoute(
        path: '/group-buys',
        builder: (_, state) => GroupBuysScreen(openCreate: state.uri.queryParameters['create'] == '1'),
      ),
      _fadeRoute(
        path: '/group-buys/:groupBuyId',
        builder: (_, state) => GroupBuyDetailScreen(groupBuyId: state.pathParameters['groupBuyId'] ?? ''),
      ),
      _fadeRoute(
        path: '/stays',
        builder: (_, state) {
          final tab = StaysTab.values.firstWhere(
            (t) => t.name == state.uri.queryParameters['tab'],
            orElse: () => StaysTab.explore,
          );
          // A chave muda com a aba: um link para outra aba troca a tela mesmo já estando em /stays.
          return StaysScreen(key: ValueKey('stays-${tab.name}'), initialTab: tab);
        },
      ),
      _fadeRoute(
        path: '/stays/:listingId',
        builder: (_, state) => StayDetailScreen(listingId: state.pathParameters['listingId'] ?? ''),
      ),
      _fadeRoute(
        path: '/wellness',
        builder: (_, state) {
          // Links antigos para a aba da agenda abrem a Minha agenda.
          if (state.uri.queryParameters['tab'] == 'agenda') return const WellnessAgendaScreen();
          final tab = WellnessTab.values.firstWhere(
            (t) => t.name == state.uri.queryParameters['tab'],
            orElse: () => WellnessTab.spaces,
          );
          // A chave muda com a aba: um link para outra aba troca a tela mesmo já estando em /wellness.
          return WellnessScreen(key: ValueKey('wellness-${tab.name}'), initialTab: tab);
        },
      ),
      _fadeRoute(
        path: '/wellness/agenda',
        builder: (_, __) => const WellnessAgendaScreen(),
      ),
      _fadeRoute(
        path: '/wellness/provider',
        builder: (_, __) => const WellnessProviderScreen(),
      ),
      _fadeRoute(
        path: '/wellness/spaces/:spaceId',
        builder: (_, state) => WellnessSpaceScreen(spaceId: state.pathParameters['spaceId'] ?? ''),
      ),
      _fadeRoute(
        path: '/wellness/offerings/:offeringId',
        builder: (_, state) => WellnessOfferingScreen(offeringId: state.pathParameters['offeringId'] ?? ''),
      ),
      _fadeRoute(
        path: '/founding',
        builder: (_, __) => const FoundingJourneyScreen(),
      ),
      _fadeRoute(
        path: '/deliveries',
        builder: (_, state) => DeliveriesScreen(
          key: ValueKey('deliveries-${state.uri.queryParameters['tab']}'),
          initialTab: DeliveriesTab.values.firstWhere(
            (t) => t.name == state.uri.queryParameters['tab'],
            orElse: () => DeliveriesTab.mine,
          ),
        ),
      ),
      _fadeRoute(
        path: '/deliveries/:deliveryId',
        builder: (_, state) => DeliveryDetailScreen(deliveryId: state.pathParameters['deliveryId'] ?? ''),
      ),
      _fadeRoute(
        path: '/store-fiscal',
        builder: (_, state) => MerchantFiscalScreen(storeId: state.uri.queryParameters['storeId'] ?? ''),
      ),
      _fadeRoute(
        path: '/wallet',
        builder: (_, __) => const WalletScreen(),
      ),
      _fadeRoute(
        path: '/wallet/send',
        builder: (_, state) {
          final to = state.uri.queryParameters['to']?.trim() ?? '';
          return WalletSendJourney(
            territoryId: state.uri.queryParameters['territory'],
            initialRecipient: to.isEmpty
                ? null
                : WalletRecipient(userId: to, displayName: state.uri.queryParameters['name']?.trim() ?? ''),
          );
        },
      ),
      _fadeRoute(
        path: '/wallet/receive',
        builder: (_, __) => const WalletReceiveScreen(),
      ),
      _fadeRoute(
        path: '/wallet/credits',
        builder: (_, __) => const WalletCreditsScreen(),
      ),
      _fadeRoute(
        path: '/wallet/credits/give',
        builder: (_, __) => const WalletGiveCreditJourney(),
      ),
      _fadeRoute(
        path: '/wallet/fund',
        builder: (_, __) => const FundScreen(),
      ),
      _fadeRoute(
        path: '/wallet/fund/allocate',
        builder: (_, __) => const FundAllocateJourney(),
      ),
      _fadeRoute(
        path: '/wallet/rules',
        builder: (_, __) => const WalletRulesScreen(),
      ),
      _fadeRoute(
        path: '/wallet/settings',
        builder: (_, __) => const WalletSettingsScreen(),
      ),
      _fadeRoute(
        path: '/trades',
        builder: (_, __) => const TradesScreen(),
      ),
      _fadeRoute(
        path: '/projects',
        builder: (_, state) => ProjectsScreen(openCreate: state.uri.queryParameters['create'] == '1'),
      ),
      _fadeRoute(
        path: '/projects/:projectId',
        builder: (_, state) => ProjectDetailScreen(projectId: state.pathParameters['projectId'] ?? ''),
      ),
      _fadeRoute(
        path: '/demands',
        builder: (_, __) => const DemandsScreen(),
      ),
      _fadeRoute(
        path: '/demands/:demandId',
        builder: (_, state) => DemandDetailScreen(demandId: state.pathParameters['demandId'] ?? ''),
      ),
      _fadeRoute(
        path: '/people/:userId',
        builder: (_, state) => PersonProfileScreen(
          userId: state.pathParameters['userId'] ?? '',
          initialName: state.uri.queryParameters['name'],
        ),
      ),
      _fadeRoute(
        path: '/receiving-account',
        builder: (_, __) => const ReceivingAccountScreen(),
      ),
      _fadeRoute(
        path: '/saved',
        builder: (_, __) => const SavedScreen(),
      ),
      _fadeRoute(
        path: '/settings',
        builder: (_, __) => const SettingsScreen(),
      ),
      _fadeRoute(
        path: '/settings/connections-privacy',
        builder: (_, __) => const ConnectionPrivacyScreen(),
      ),
      _fadeRoute(
        path: '/settings/blocked',
        builder: (_, __) => const BlockedUsersScreen(),
      ),
      _fadeRoute(
        path: '/legal/terms',
        builder: (_, __) => const PolicyScreen(kind: PolicyKind.terms),
      ),
      _fadeRoute(
        path: '/legal/privacy',
        builder: (_, __) => const PolicyScreen(kind: PolicyKind.privacy),
      ),
      _fadeRoute(
        path: '/assets',
        builder: (_, __) => const AssetsScreen(),
      ),
      _fadeRoute(
        path: '/subscriptions',
        builder: (_, __) => const SubscriptionsScreen(),
      ),
      _fadeRoute(
        path: '/open-store-journey',
        builder: (_, state) => OpenStoreJourneyScreen(
          placeId: state.uri.queryParameters['placeId'],
          placeName: state.uri.queryParameters['placeName'],
        ),
      ),
      _fadeRoute(
        path: '/place-claims',
        builder: (_, __) => const PlaceClaimsScreen(),
      ),
      _fadeRoute(
        path: '/territory-fees',
        builder: (_, __) => const TerritoryFeesScreen(),
      ),
      _fadeRoute(
        path: '/purchases',
        builder: (_, __) => const PurchasesScreen(),
      ),
      _fadeRoute(
        path: '/notifications',
        builder: (_, __) => const NotificationsScreen(),
      ),
    ],
  );
});

class _SplashOrRedirect extends StatelessWidget {
  const _SplashOrRedirect();

  @override
  Widget build(BuildContext context) {
    return const ArahScaffold(
      showWatermark: true,
      body: Center(child: ArahLoadingIndicator()),
    );
  }
}
