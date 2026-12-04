import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/chat/data/models/chat_models.dart';
import 'package:arah_app/features/chat/data/repositories/chat_repository.dart';
import 'package:arah_app/features/chat/presentation/providers/chat_provider.dart';
import 'package:arah_app/features/chat/presentation/screens/chat_list_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _FakeChatRepository implements ChatRepository {
  _FakeChatRepository(this.direct);

  final List<DirectConversation> direct;
  final opened = <String>[];

  @override
  Future<List<DirectConversation>> listDirect(String territoryId) async => direct;

  @override
  Future<String> openDirect({required String territoryId, required String userId}) async {
    opened.add(userId);
    return 'c-$userId';
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(ChatRepository repo) => ProviderScope(
      overrides: [
        chatRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: ChatListScreen(),
      ),
    );

void main() {
  setUp(() => SharedPreferences.setMockInitialValues({}));

  test('conversa direta vem da API', () {
    final dm = DirectConversation.fromJson({
      'conversationId': 'c1',
      'otherUserId': 'u2',
      'otherDisplayName': 'Dona Marta',
      'lastPreview': 'Separei o robalo',
      'lastMessageAtUtc': '2026-12-03T12:00:00Z',
      'lastMessageIsMine': false,
      'hasUnread': true,
    })!;
    expect(dm.otherDisplayName, 'Dona Marta');
    expect(dm.hasUnread, isTrue);
    expect(DirectConversation.fromJson({'otherUserId': 'x'}), isNull);
  });

  testWidgets('abre na aba Conversas com a última mensagem e não lidas', (tester) async {
    await tester.pumpWidget(_app(_FakeChatRepository([
      DirectConversation(
        conversationId: 'c1',
        otherUserId: 'u2',
        otherDisplayName: 'Dona Marta',
        lastPreview: 'Separei o robalo, viu?',
        lastMessageAt: DateTime.now().toUtc().subtract(const Duration(hours: 1)),
        hasUnread: true,
      ),
      DirectConversation(
        conversationId: 'c2',
        otherUserId: 'u3',
        otherDisplayName: 'Coletivo Maré',
        lastPreview: 'Até amanhã',
        lastMessageAt: DateTime.now().toUtc().subtract(const Duration(days: 1)),
        lastMessageIsMine: true,
      ),
    ])));
    await tester.pumpAndSettle();

    expect(find.text('Conversas'), findsOneWidget);
    expect(find.text('Dona Marta'), findsOneWidget);
    expect(find.text('Separei o robalo, viu?'), findsOneWidget);
    expect(find.text('Você: Até amanhã'), findsOneWidget);
    expect(find.text('1h'), findsOneWidget);
  });

  testWidgets('sem conversas, explica como começar uma', (tester) async {
    await tester.pumpWidget(_app(_FakeChatRepository(const [])));
    await tester.pumpAndSettle();
    expect(find.text('Nenhuma conversa ainda.'), findsOneWidget);
  });
}
