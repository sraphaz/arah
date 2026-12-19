import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/safety/data/safety_repository.dart';
import 'package:arah_app/features/safety/presentation/providers/safety_providers.dart';
import 'package:arah_app/features/safety/presentation/screens/blocked_users_screen.dart';
import 'package:arah_app/features/safety/presentation/widgets/safety_sheets.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _FakeSafetyRepository implements SafetyRepository {
  final blocked = <String>[];
  final unblocked = <String>[];
  final contentReports = <String>[];

  @override
  Future<ReportOutcome> reportContent(String kind, String id, {required ReportReason reason, String? details}) async {
    contentReports.add('$kind:$id:${reason.code}');
    return ReportOutcome.created;
  }

  @override
  Future<void> blockUser(String userId) async => blocked.add(userId);

  @override
  Future<void> unblockUser(String userId) async => unblocked.add(userId);

  /// O que a API devolve em GET blocks/users.
  List<({String userId, String displayName})> remote = const [];

  @override
  Future<List<({String userId, String displayName})>> listBlockedUsers() async => remote;

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(Widget home, {List<Override> overrides = const []}) =>
    ProviderScope(
      overrides: overrides,
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: home,
      ),
    );

void main() {
  setUp(() => SharedPreferences.setMockInitialValues({}));

  testWidgets('denúncia só envia depois de escolher o motivo', (tester) async {
    ReportReason? sentReason;
    String? sentDetails;
    await tester.pumpWidget(_app(Scaffold(
      body: Builder(
        builder: (context) => Center(
          child: TextButton(
            onPressed: () => showReportSheet(context,
                submit: (reason, details) async {
              sentReason = reason;
              sentDetails = details;
              return ReportOutcome.created;
            }),
            child: const Text('abrir'),
          ),
        ),
      ),
    )));
    await tester.tap(find.text('abrir'));
    await tester.pumpAndSettle();

    expect(find.text('Por que você está denunciando?'), findsOneWidget);
    await tester.tap(find.text('Enviar denúncia'), warnIfMissed: false);
    await tester.pump();
    expect(sentReason, isNull);

    await tester.tap(find.text('Assédio ou ofensa'));
    await tester.pump();
    await tester.enterText(find.byType(TextField), 'xingou no grupo');
    await tester.scrollUntilVisible(find.text('Enviar denúncia'), 100,
        scrollable: find.byType(Scrollable).first);
    await tester.tap(find.text('Enviar denúncia'));
    await tester.pumpAndSettle();

    expect(sentReason, ReportReason.harassment);
    expect(sentDetails, 'xingou no grupo');
    expect(find.text('Denúncia enviada. Obrigado por cuidar do território.'),
        findsOneWidget);
  });

  testWidgets('"⋯" de um conteúdo denuncia o conteúdo; quem publicou não vê', (tester) async {
    final repo = _FakeSafetyRepository();
    const target = ContentReportTarget(kind: 'stay-listing', id: 's1', label: 'Denunciar hospedagem');
    Widget page(String me) => _app(
          const Scaffold(
            body: Center(
              child: ContentMoreButton(report: target, authorId: 'host', authorName: 'Dona Marta'),
            ),
          ),
          overrides: [
            safetyRepositoryProvider.overrideWithValue(repo),
            currentUserIdProvider.overrideWithValue(me),
          ],
        );

    await tester.pumpWidget(page('host'));
    expect(find.byIcon(Icons.more_horiz), findsNothing);

    await tester.pumpWidget(page('me'));
    await tester.tap(find.byIcon(Icons.more_horiz));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Denunciar hospedagem'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Spam ou golpe'));
    await tester.pump();
    await tester.scrollUntilVisible(find.text('Enviar denúncia'), 100,
        scrollable: find.byType(Scrollable).first);
    await tester.tap(find.text('Enviar denúncia'));
    await tester.pumpAndSettle();

    expect(repo.contentReports, ['stay-listing:s1:SPAM']);
  });

  testWidgets('bloquear pede confirmação e registra a conta', (tester) async {
    final repo = _FakeSafetyRepository();
    late WidgetRef widgetRef;
    await tester.pumpWidget(_app(
      Scaffold(
        body: Consumer(builder: (context, ref, _) {
          widgetRef = ref;
          return Center(
            child: TextButton(
              onPressed: () => showContentActionsSheet(context, ref,
                  postId: 'p1', authorId: 'u9', authorName: 'Dona Lúcia'),
              child: const Text('abrir'),
            ),
          );
        }),
      ),
      overrides: [safetyRepositoryProvider.overrideWithValue(repo)],
    ));
    await tester.tap(find.text('abrir'));
    await tester.pumpAndSettle();

    expect(find.text('Denunciar post'), findsOneWidget);
    expect(find.text('Denunciar Dona Lúcia'), findsOneWidget);
    await tester.tap(find.text('Bloquear Dona Lúcia'));
    await tester.pumpAndSettle();

    expect(find.text('Bloquear Dona Lúcia?'), findsOneWidget);
    await tester.tap(find.text('Bloquear'));
    await tester.pumpAndSettle();

    expect(repo.blocked, ['u9']);
    expect(widgetRef.read(blockedUserIdsProvider), {'u9'});
    expect(find.text('Dona Lúcia foi bloqueado.'), findsOneWidget);
  });

  testWidgets('contas bloqueadas lista e desbloqueia', (tester) async {
    final repo = _FakeSafetyRepository();
    late WidgetRef widgetRef;
    await tester.pumpWidget(_app(
      Consumer(builder: (context, ref, _) {
        widgetRef = ref;
        return const BlockedUsersScreen();
      }),
      overrides: [safetyRepositoryProvider.overrideWithValue(repo)],
    ));
    await tester.pumpAndSettle();
    expect(find.text('Você não bloqueou ninguém.'), findsOneWidget);

    await widgetRef
        .read(blockedUsersProvider.notifier)
        .block(const BlockedUser(userId: 'u9', displayName: 'Dona Lúcia'));
    await tester.pumpAndSettle();
    expect(find.text('Dona Lúcia'), findsOneWidget);

    await tester.tap(find.text('Desbloquear'));
    await tester.pumpAndSettle();
    expect(repo.unblocked, ['u9']);
    expect(find.text('Você não bloqueou ninguém.'), findsOneWidget);
  });

  test('lista de bloqueados vem da API e substitui a cópia do aparelho', () async {
    SharedPreferences.setMockInitialValues({
      blockedUsersKeyFor('me'):
          '[{"userId":"velho","displayName":"Desbloqueado em outro celular"}]',
    });
    final repo = _FakeSafetyRepository()
      ..remote = const [(userId: 'u7', displayName: 'Bloqueado no outro celular')];
    final container = ProviderContainer(overrides: [
      safetyRepositoryProvider.overrideWithValue(repo),
      currentUserIdProvider.overrideWithValue('me'),
    ]);
    addTearDown(container.dispose);

    container.read(blockedUsersProvider);
    await Future<void>.delayed(Duration.zero);
    await Future<void>.delayed(Duration.zero);
    await container.read(blockedUsersProvider.notifier).sync();

    expect(container.read(blockedUserIdsProvider), {'u7'});
    expect(container.read(blockedUsersProvider).single.displayName, 'Bloqueado no outro celular');
  });

  test('aparelho novo (sem cópia) busca os bloqueados na API ao abrir', () async {
    SharedPreferences.setMockInitialValues({});
    final repo = _FakeSafetyRepository()
      ..remote = const [(userId: 'u8', displayName: 'Bloqueado antes')];
    final container = ProviderContainer(overrides: [
      safetyRepositoryProvider.overrideWithValue(repo),
      currentUserIdProvider.overrideWithValue('me'),
    ]);
    addTearDown(container.dispose);

    container.read(blockedUsersProvider);
    for (var i = 0; i < 5; i++) {
      await Future<void>.delayed(Duration.zero);
    }

    expect(container.read(blockedUserIdsProvider), {'u8'});
  });
}
