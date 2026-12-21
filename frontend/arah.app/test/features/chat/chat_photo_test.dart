import 'dart:convert';

import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/chat/data/models/chat_models.dart';
import 'package:arah_app/features/chat/data/repositories/chat_repository.dart';
import 'package:arah_app/features/chat/presentation/providers/chat_provider.dart';
import 'package:arah_app/features/chat/presentation/screens/chat_conversation_screen.dart';
import 'package:arah_app/features/media/data/media_item.dart';
import 'package:arah_app/features/media/data/repositories/media_repository.dart';
import 'package:arah_app/features/media/presentation/media_providers.dart';
import 'package:arah_app/features/media/presentation/media_widgets.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:image_picker/image_picker.dart';

final _png = base64Decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==');
const _pngUrl =
    'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==';

class _FakePicker extends ImagePicker {
  @override
  Future<XFile?> pickImage({
    required ImageSource source,
    double? maxWidth,
    double? maxHeight,
    int? imageQuality,
    CameraDevice preferredCameraDevice = CameraDevice.rear,
    bool requestFullMetadata = true,
  }) async =>
      XFile.fromData(_png, mimeType: 'image/png', name: 'margem.png', path: 'margem.png');
}

class _FakeChat implements ChatRepository {
  final sent = <String>[];
  final messages = <ChatMessage>[
    ChatMessage(
      id: 'm1',
      text: '',
      senderUserId: 'other',
      senderName: 'Dona Lúcia',
      createdAtUtc: DateTime.utc(2026, 12, 21, 10),
      mediaUrl: _pngUrl,
    ),
  ];

  @override
  Future<List<ChatMessage>> getMessages(String conversationId, {int limit = 50}) async => messages;

  @override
  Future<void> markRead({required String conversationId, required String messageId}) async {}

  @override
  Future<ChatMessage> sendMessage({required String conversationId, required String text, String? mediaId}) async {
    sent.add('$text|${mediaId ?? ''}');
    return ChatMessage(
      id: 'm2',
      text: text,
      senderUserId: 'me',
      createdAtUtc: DateTime.utc(2026, 12, 21, 11),
      mediaUrl: mediaId == null ? null : _pngUrl,
    );
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeMedia implements MediaRepository {
  final uploads = <String>[];

  @override
  Future<String> uploadFile({required String fileName, required String mimeType, String? filePath, List<int>? bytes}) async {
    uploads.add('$fileName:$mimeType');
    return 'photo-1';
  }

  @override
  Future<List<MediaItem>> replaceOwnerMedia(String owner, String ownerId, List<String> mediaIds) async => const [];

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(_FakeChat chat, _FakeMedia media, {String title = 'Joana'}) => ProviderScope(
      overrides: [
        chatRepositoryProvider.overrideWithValue(chat),
        mediaRepositoryProvider.overrideWithValue(media),
        currentUserIdProvider.overrideWithValue('me'),
      ],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: ChatConversationScreen(conversationId: 'c1', title: title, picker: _FakePicker()),
      ),
    );

void main() {
  test('mensagem traz a foto quando há mediaUrl', () {
    final m = ChatMessage.fromJson({'id': 'x', 'text': null, 'senderUserId': 'u', 'mediaUrl': 'https://x/f.jpg'});
    expect(m.mediaUrl, 'https://x/f.jpg');
    expect(m.text, '');
    expect(ChatMessage.fromJson({'id': 'y', 'text': 'oi', 'mediaUrl': ''}).mediaUrl, isNull);
  });

  testWidgets('foto recebida aparece no balão', (tester) async {
    await tester.pumpWidget(_app(_FakeChat(), _FakeMedia()));
    await tester.pumpAndSettle();

    final bubble = find.byKey(const ValueKey('chat-message-m1'));
    expect(bubble, findsOneWidget);
    expect(find.descendant(of: bubble, matching: find.byType(MediaImage)), findsOneWidget);
  });

  testWidgets('anexar foto, ver a prévia e enviar só a foto', (tester) async {
    final semantics = tester.ensureSemantics();
    final chat = _FakeChat();
    final media = _FakeMedia();
    await tester.pumpWidget(_app(chat, media));
    await tester.pumpAndSettle();

    await tester.tap(find.byKey(const ValueKey('chat-attach')));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Escolher da galeria'));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('chat-photo-preview')), findsOneWidget);

    await tester.tap(find.bySemanticsLabel('Enviar'));
    await tester.pumpAndSettle();

    expect(media.uploads, ['margem.png:image/png']);
    expect(chat.sent, ['|photo-1']);
    expect(find.byKey(const ValueKey('chat-photo-preview')), findsNothing);
    expect(find.byKey(const ValueKey('chat-message-m2')), findsOneWidget);
    semantics.dispose();
  });

  testWidgets('tirar a foto antes de enviar', (tester) async {
    await tester.pumpWidget(_app(_FakeChat(), _FakeMedia()));
    await tester.pumpAndSettle();
    await tester.tap(find.byKey(const ValueKey('chat-attach')));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Escolher da galeria'));
    await tester.pumpAndSettle();

    await tester.tap(find.byKey(const ValueKey('chat-photo-remove')));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('chat-photo-preview')), findsNothing);
  });

  testWidgets('em canal, o nome de quem enviou aparece', (tester) async {
    await tester.pumpWidget(_app(_FakeChat(), _FakeMedia(), title: 'Conselho de Moradores'));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('chat-sender-m1')), findsOneWidget);
    expect(find.text('Dona Lúcia'), findsOneWidget);
  });

  testWidgets('na conversa direta, o nome já é o título', (tester) async {
    await tester.pumpWidget(_app(_FakeChat(), _FakeMedia(), title: 'Dona Lúcia'));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('chat-sender-m1')), findsNothing);
  });

  test('nome de quem enviou vem da API', () {
    final m = ChatMessage.fromJson({'id': 'x', 'text': 'oi', 'senderUserId': 'u', 'senderDisplayName': ' Ana '});
    expect(m.senderName, 'Ana');
    expect(ChatMessage.fromJson({'id': 'y', 'text': 'oi'}).senderName, isNull);
  });
}
