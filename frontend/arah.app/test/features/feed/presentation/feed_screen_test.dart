import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/feed/presentation/providers/feed_context_provider.dart';
import 'package:arah_app/features/feed/presentation/providers/feed_provider.dart';
import 'package:arah_app/features/feed/presentation/providers/today_provider.dart';
import 'package:arah_app/features/feed/presentation/screens/feed_screen.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/features/territories/presentation/providers/territories_list_provider.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeFeedNotifier extends FeedNotifier {
  _FakeFeedNotifier(
    Ref ref,
    List<dynamic> items, {
    bool hasMore = false,
  }) : super(ref, null) {
    state = FeedState(items: items, hasMore: hasMore);
  }
}

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(Ref ref, MembershipInfo membership) : super(ref) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

Widget _buildApp({
  List<FeedContextItem> contextItems = const [],
  MediaQueryData? mediaQuery,
  List<dynamic>? items,
  bool hasMore = false,
}) {
  final feedItems = items ??
      <dynamic>[
        {
          'post': {
            'id': 'p1',
            'title': 'Mutirão de limpeza no costão neste sábado',
            'content': 'Encontro às 8h na praça da capela. Traga luvas e água.',
            'type': 'alert',
            'visibility': 'Public',
            'createdAtUtc': DateTime.now()
                .toUtc()
                .subtract(const Duration(hours: 2))
                .toIso8601String(),
            'isHighlighted': true,
          },
          'counts': {'likes': 64, 'comments': 12, 'shares': 0},
          'userInteractions': {'liked': false, 'shared': false},
          'metadata': {'canDelete': false, 'isHighlighted': true},
          'author': {
            'displayName': 'Conselho de Moradores',
            'handle': 'conselho.camburi',
            'membership': 'MORADOR',
          },
          'media': <dynamic>[],
        },
        {
          'post': {
            'id': 'p2',
            'title': 'Chegou robalo fresco na peixaria',
            'content': 'Pescado da manhã pelo seu Tião.',
            'type': 'general',
            'visibility': 'Public',
            'createdAtUtc': DateTime.now()
                .toUtc()
                .subtract(const Duration(hours: 5))
                .toIso8601String(),
          },
          'counts': {'likes': 38, 'comments': 7, 'shares': 0},
          'userInteractions': {'liked': false, 'shared': false},
          'metadata': {'canDelete': false},
          'author': {
            'displayName': 'Dona Marta',
            'handle': 'marta.peixaria',
            'membership': 'MORADOR',
          },
          'media': <dynamic>[],
        },
        {
          'post': {
            'id': 'p3',
            'title': 'Roda de conversa: água e saneamento',
            'content': 'Próxima terça, 19h, no centro comunitário.',
            'type': 'general',
            'visibility': 'ResidentsOnly',
            'createdAtUtc': DateTime.now()
                .toUtc()
                .subtract(const Duration(days: 1))
                .toIso8601String(),
          },
          'counts': {'likes': 91, 'comments': 28, 'shares': 0},
          'userInteractions': {'liked': false, 'shared': false},
          'metadata': {'canDelete': false},
          'author': {
            'displayName': 'Coletivo Maré',
            'handle': 'coletivo.mare',
            'membership': 'MORADOR',
          },
          'media': <dynamic>[],
        },
      ];

  final child = ProviderScope(
    overrides: [
      selectedTerritoryIdValueProvider.overrideWith((ref) => 't1'),
      territoriesListProvider.overrideWith(
        (ref) async => const [
          TerritoryItem(
            id: 't1',
            name: 'Camburi',
            region: 'São Sebastião · SP',
            description: 'Vila caiçara entre a mata e o mar.',
            memberCount: 1284,
          ),
        ],
      ),
      feedContextItemsProvider('t1').overrideWith((ref) => contextItems),
      todayDigestProvider('t1').overrideWith((ref) => const TodayDigest()),
      feedNotifierProvider('t1').overrideWith(
        (ref) => _FakeFeedNotifier(ref, feedItems, hasMore: hasMore),
      ),
      membershipProvider.overrideWith(
        (ref) => _FakeMembershipNotifier(
          ref,
          const MembershipInfo(
            id: 'm1',
            userId: 'u1',
            territoryId: 't1',
            role: 'VISITOR',
          ),
        ),
      ),
    ],
    child: MaterialApp(
      locale: const Locale('pt'),
      theme: AppTheme.dark,
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: const Scaffold(body: FeedScreen()),
    ),
  );

  if (mediaQuery == null) return child;
  return MediaQuery(data: mediaQuery, child: child);
}

void main() {
  testWidgets('FeedScreen filtra avisos e vizinhança', (tester) async {
    tester.view.physicalSize = const Size(780, 1688);
    tester.view.devicePixelRatio = 2;
    addTearDown(() {
      tester.view.resetPhysicalSize();
      tester.view.resetDevicePixelRatio();
    });

    await tester.pumpWidget(_buildApp());
    await tester.pumpAndSettle();

    expect(
        find.text('Mutirão de limpeza no costão neste sábado'), findsOneWidget);
    expect(find.text('Chegou robalo fresco na peixaria'), findsOneWidget);

    await tester.tap(find.text('Avisos').first);
    await tester.pumpAndSettle();
    expect(
        find.text('Mutirão de limpeza no costão neste sábado'), findsOneWidget);
    expect(find.text('Chegou robalo fresco na peixaria'), findsNothing);

    await tester.tap(find.text('Vizinhança'));
    await tester.pumpAndSettle();
    expect(find.text('Chegou robalo fresco na peixaria'), findsOneWidget);
    expect(find.text('Roda de conversa: água e saneamento'), findsNothing);
  });

  testWidgets('FeedScreen permanece utilizável em viewport mobile estreita',
      (tester) async {
    tester.view.physicalSize = const Size(720, 1560);
    tester.view.devicePixelRatio = 2;
    addTearDown(() {
      tester.view.resetPhysicalSize();
      tester.view.resetDevicePixelRatio();
    });

    await tester.pumpWidget(
      _buildApp(
        mediaQuery: const MediaQueryData(
          size: Size(360, 780),
          devicePixelRatio: 2,
          textScaler: TextScaler.linear(1.1),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(tester.takeException(), isNull);
    expect(find.text('Você é visitante de Camburi'), findsOneWidget);
    expect(
        find.text('Mutirão de limpeza no costão neste sábado'), findsOneWidget);
  });

  testWidgets(
      'FeedScreen mantém carregar mais quando o filtro esvazia a página atual',
      (tester) async {
    tester.view.physicalSize = const Size(780, 1688);
    tester.view.devicePixelRatio = 2;
    addTearDown(() {
      tester.view.resetPhysicalSize();
      tester.view.resetDevicePixelRatio();
    });

    await tester.pumpWidget(
      _buildApp(
        items: [
          {
            'post': {
              'id': 'p3',
              'title': 'Roda de conversa: água e saneamento',
              'content': 'Próxima terça, 19h, no centro comunitário.',
              'type': 'general',
              'visibility': 'ResidentsOnly',
              'createdAtUtc': DateTime.now()
                  .toUtc()
                  .subtract(const Duration(days: 1))
                  .toIso8601String(),
            },
            'counts': {'likes': 91, 'comments': 28, 'shares': 0},
            'userInteractions': {'liked': false, 'shared': false},
            'metadata': {'canDelete': false},
            'author': {
              'displayName': 'Coletivo Maré',
              'handle': 'coletivo.mare',
              'membership': 'MORADOR',
            },
            'media': <dynamic>[],
          },
        ],
        hasMore: true,
      ),
    );
    await tester.pumpAndSettle();

    await tester.tap(find.text('Vizinhança').first);
    await tester.pumpAndSettle();

    expect(find.text('Carregar mais'), findsOneWidget);
    expect(find.text('Roda de conversa: água e saneamento'), findsNothing);
  });

  testWidgets('FeedScreen mantém menu de ações em cards de alerta deletáveis',
      (tester) async {
    tester.view.physicalSize = const Size(780, 1688);
    tester.view.devicePixelRatio = 2;
    addTearDown(() {
      tester.view.resetPhysicalSize();
      tester.view.resetDevicePixelRatio();
    });

    await tester.pumpWidget(
      _buildApp(
        items: [
          {
            'post': {
              'id': 'p1',
              'title': 'Mutirão de limpeza no costão neste sábado',
              'content':
                  'Encontro às 8h na praça da capela. Traga luvas e água.',
              'type': 'alert',
              'visibility': 'Public',
              'createdAtUtc': DateTime.now()
                  .toUtc()
                  .subtract(const Duration(hours: 2))
                  .toIso8601String(),
              'isHighlighted': true,
            },
            'counts': {'likes': 64, 'comments': 12, 'shares': 0},
            'userInteractions': {'liked': false, 'shared': false},
            'metadata': {'canDelete': true, 'isHighlighted': true},
            'author': {
              'displayName': 'Conselho de Moradores',
              'handle': 'conselho.camburi',
              'membership': 'MORADOR',
            },
            'media': <dynamic>[],
          },
        ],
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byIcon(Icons.more_horiz), findsOneWidget);
    expect(find.text('Alerta'), findsOneWidget);
  });

  testWidgets('FeedScreen intercala cartões contextuais com verbo próprio',
      (tester) async {
    // Viewport alto para todos os itens estarem montados e comparáveis.
    tester.view.physicalSize = const Size(780, 12000);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);

    Map<String, dynamic> post(int n) => {
          'post': {
            'id': 'p$n',
            'title': 'Publicação $n',
            'content': 'Texto $n',
            'type': 'general',
            'visibility': 'Public',
            'createdAtUtc': DateTime.now()
                .toUtc()
                .subtract(Duration(hours: n))
                .toIso8601String(),
          },
          'counts': {'likes': 0, 'comments': 0, 'shares': 0},
          'userInteractions': {'liked': false, 'shared': false},
          'metadata': {'canDelete': false},
          'author': {
            'displayName': 'Vizinha $n',
            'handle': 'vizinha$n',
            'membership': 'MORADOR',
          },
          'media': <dynamic>[],
        };

    await tester.pumpWidget(_buildApp(
      items: [for (var n = 1; n <= 6; n++) post(n)],
      contextItems: [
        FeedContextItem(
          kind: FeedContextKind.event,
          id: 'e1',
          title: 'Mutirão de plantio na margem',
          subtitle: 'Ponte Velha',
          date: DateTime(2026, 12, 27, 8),
          route: '/events?territoryId=t1',
        ),
        const FeedContextItem(
          kind: FeedContextKind.groupBuy,
          id: 'g1',
          title: 'Adubo orgânico',
          progress: 0.7,
          progressLabel: '21/30 sacos',
          route: '/group-buys/g1',
        ),
      ],
    ));
    await tester.pumpAndSettle();

    double y(String text) => tester.getTopLeft(find.text(text)).dy;

    // 1º cartão entre a 2ª e a 3ª publicação; 2º entre a 5ª e a 6ª.
    expect(y('Mutirão de plantio na margem'), greaterThan(y('Publicação 2')));
    expect(y('Mutirão de plantio na margem'), lessThan(y('Publicação 3')));
    expect(y('Adubo orgânico'), greaterThan(y('Publicação 5')));
    expect(y('Adubo orgânico'), lessThan(y('Publicação 6')));

    expect(find.text('Evento'), findsOneWidget);
    expect(find.text('Participar'), findsOneWidget);
    expect(find.text('Entrar na compra'), findsOneWidget);
    expect(find.text('21/30 sacos'), findsOneWidget);

    // Com filtro ativo, só publicações.
    await tester.tap(find.text('Vizinhança').first);
    await tester.pumpAndSettle();
    expect(find.text('Mutirão de plantio na margem'), findsNothing);
    expect(find.text('Adubo orgânico'), findsNothing);
  });

  testWidgets('cartão de projeto mostra a capa e leva ao que falta', (tester) async {
    tester.view.physicalSize = const Size(780, 4000);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);

    await tester.pumpWidget(_buildApp(
      items: const [],
      contextItems: const [
        FeedContextItem(
          kind: FeedContextKind.project,
          id: 'pr1',
          title: 'Mata ciliar do Rio do Peixe',
          subtitle: 'Replantar a margem',
          progress: 0.33,
          imageUrl:
              'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==',
          route: '/projects/pr1',
        ),
      ],
    ));
    await tester.pumpAndSettle();

    expect(find.text('Projeto'), findsOneWidget);
    expect(find.text('Ver o que falta'), findsOneWidget);
    expect(find.byKey(const ValueKey('feed-context-image-pr1')), findsOneWidget);
  });

  testWidgets('cartão contextual mostra quem organiza', (tester) async {
    tester.view.physicalSize = const Size(780, 4000);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);

    await tester.pumpWidget(_buildApp(
      items: const [],
      contextItems: [
        FeedContextItem(
          kind: FeedContextKind.event,
          id: 'e1',
          title: 'Mutirão de plantio na margem',
          date: DateTime(2026, 12, 27, 8),
          authorName: 'Associação Amigos do Rio',
          route: '/events/e1?territoryId=t1',
        ),
        const FeedContextItem(
          kind: FeedContextKind.need,
          id: 'd1',
          title: 'Carona para as mudas',
          authorName: 'Joana Prado',
          route: '/demands/d1',
        ),
      ],
    ));
    await tester.pumpAndSettle();

    expect(find.text('Associação Amigos do Rio organiza'), findsOneWidget);
    expect(find.text('Joana Prado pede'), findsOneWidget);
    expect(find.byKey(const ValueKey('feed-context-author-e1')), findsOneWidget);
  });
}
