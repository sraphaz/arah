import 'dart:typed_data';

import 'package:arah_app/features/media/data/media_item.dart';
import 'package:arah_app/features/media/data/repositories/media_repository.dart';
import 'package:arah_app/features/media/presentation/media_draft.dart';
import 'package:arah_app/features/media/presentation/media_widgets.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

/// PNG 1×1 em data URL (as telas de teste não acessam a rede).
const _png =
    'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==';

class _FakeMedia implements MediaRepository {
  final calls = <String>[];
  var _next = 0;

  @override
  Future<String> uploadFile({required String fileName, required String mimeType, String? filePath, List<int>? bytes}) async {
    calls.add('upload:$fileName:$mimeType');
    return 'new${_next++}';
  }

  @override
  Future<List<MediaItem>> replaceOwnerMedia(String owner, String ownerId, List<String> mediaIds) async {
    calls.add('put:$owner:$ownerId:${mediaIds.join(',')}');
    return [for (final id in mediaIds) MediaItem(id: id, url: _png, isVideo: id == 'v1')];
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

MediaDraftItem _photo(String name) =>
    MediaDraftItem.local(fileName: name, mimeType: 'image/jpeg', bytes: Uint8List.fromList([1, 2, 3]));

MediaDraftItem _video(String name) => MediaDraftItem.local(fileName: name, mimeType: 'video/mp4', filePath: '/tmp/$name');

Widget _app(Widget child) => MaterialApp(
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: Scaffold(body: Padding(padding: const EdgeInsets.all(16), child: child)),
    );

void main() {
  test('lê a lista media da API e a capa é a primeira foto', () {
    final media = MediaItem.listFrom([
      {'id': 'v1', 'url': 'https://x/v.mp4', 'type': 'Video', 'mimeType': 'video/mp4'},
      {'id': 'p1', 'url': 'https://x/p.jpg', 'type': 'Image'},
      {'id': '', 'url': 'sem id'},
      'lixo',
    ]);
    expect(media.map((m) => m.id), ['v1', 'p1']);
    expect(media.first.isVideo, isTrue);
    expect(mediaCoverUrl(media), 'https://x/p.jpg');
    expect(MediaItem.listFrom(null), isEmpty);
  });

  test('limites: até 10 itens, 1 vídeo, vídeo até 50 MB', () {
    final draft = MediaDraft();
    expect(draft.add(_video('a.mp4'), sizeBytes: kMaxVideoBytes + 1), MediaRejection.videoTooBig);
    expect(draft.add(_video('a.mp4'), sizeBytes: 1000), isNull);
    expect(draft.add(_video('b.mp4')), MediaRejection.oneVideo);
    for (var i = 0; i < 9; i++) {
      expect(draft.add(_photo('$i.jpg')), isNull);
    }
    expect(draft.isFull, isTrue);
    expect(draft.add(_photo('x.jpg')), MediaRejection.tooMany);
  });

  test('salvar envia só as novas, na ordem, e sem mudança não chama a API', () async {
    final repo = _FakeMedia();
    final draft = MediaDraft([const MediaItem(id: 'old', url: _png)]);
    expect(await draft.save(repo, 'demand', 'd1'), isNull);
    expect(repo.calls, isEmpty);

    draft.add(_photo('nova.jpg'));
    draft.makeCover(1);
    final saved = await draft.save(repo, 'demand', 'd1');

    expect(repo.calls, ['upload:nova.jpg:image/jpeg', 'put:demand:d1:new0,old']);
    expect(saved!.map((m) => m.id), ['new0', 'old']);
    expect(draft.changed, isFalse);

    draft.removeAt(0);
    await draft.save(repo, 'demand', 'd1');
    expect(repo.calls.last, 'put:demand:d1:old');
  });

  test('se a troca falhar, o que já subiu não sobe de novo', () async {
    final repo = _FailingOnce();
    final draft = MediaDraft()..add(_photo('a.jpg'));
    await expectLater(draft.save(repo, 'stay-listing', 's1'), throwsException);
    await draft.save(repo, 'stay-listing', 's1');
    expect(repo.calls.where((c) => c.startsWith('upload')), hasLength(1));
  });

  testWidgets('o campo mostra as miniaturas, a capa, remove e adiciona', (tester) async {
    final draft = MediaDraft([
      const MediaItem(id: 'p1', url: _png),
      const MediaItem(id: 'v1', url: 'https://x/v.mp4', isVideo: true),
    ]);
    final semantics = tester.ensureSemantics();
    addTearDown(semantics.dispose);
    await tester.pumpWidget(_app(MediaPickerField(draft: draft)));
    await tester.pump();

    expect(find.text('Fotos e vídeos'), findsOneWidget);
    expect(find.text('Capa'), findsOneWidget);
    expect(find.text('Adicionar'), findsOneWidget);
    expect(find.bySemanticsLabel(RegExp('Vídeo')), findsOneWidget);

    await tester.tap(find.byTooltip('Remover').last);
    await tester.pump();
    expect(draft.items.map((i) => i.remote!.id), ['p1']);

    await tester.tap(find.text('Adicionar'));
    await tester.pumpAndSettle();
    expect(find.text('Escolher fotos'), findsOneWidget);
    expect(find.text('Escolher vídeo'), findsOneWidget);
    expect(find.text('Tirar foto'), findsOneWidget);
  });

  testWidgets('a galeria mostra a posição e abre em tela cheia', (tester) async {
    await tester.pumpWidget(_app(const MediaGallery(media: [
      MediaItem(id: 'p1', url: _png),
      MediaItem(id: 'p2', url: _png),
    ])));
    await tester.pump();
    expect(find.text('1 de 2'), findsOneWidget);

    await tester.tap(find.byType(MediaImage).first);
    await tester.pumpAndSettle();
    expect(find.byType(MediaViewerScreen), findsOneWidget);
    expect(find.byTooltip('Fechar'), findsOneWidget);
  });
}

class _FailingOnce extends _FakeMedia {
  var _failed = false;

  @override
  Future<List<MediaItem>> replaceOwnerMedia(String owner, String ownerId, List<String> mediaIds) {
    if (!_failed) {
      _failed = true;
      throw Exception('offline');
    }
    return super.replaceOwnerMedia(owner, ownerId, mediaIds);
  }
}
