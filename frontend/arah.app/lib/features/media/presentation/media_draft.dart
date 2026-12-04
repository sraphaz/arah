import 'package:flutter/foundation.dart';

import '../data/media_item.dart';
import '../data/repositories/media_repository.dart';

/// Limites do app (os mesmos padrões da API: até 10 itens, 1 vídeo de até 50 MB).
const int kMaxMediaItems = 10;
const int kMaxVideos = 1;
const int kMaxVideoBytes = 50 * 1024 * 1024;

/// Uma foto ou vídeo no formulário: já salvo ([remote]) ou escolhido agora (local).
class MediaDraftItem {
  MediaDraftItem.remote(MediaItem this.remote)
      : bytes = null,
        filePath = null,
        fileName = '',
        mimeType = remote.mimeType,
        isVideo = remote.isVideo;

  MediaDraftItem.local({
    required this.fileName,
    required this.mimeType,
    this.bytes,
    this.filePath,
  })  : remote = null,
        isVideo = mimeType.startsWith('video/');

  final MediaItem? remote;

  /// Conteúdo (fotos: também para a miniatura; no web, vídeos também).
  final Uint8List? bytes;

  /// Caminho no aparelho (vídeos no celular, para não carregar tudo na memória).
  final String? filePath;
  final String fileName;
  final String mimeType;
  final bool isVideo;

  /// Id depois do envio (para não enviar de novo se salvar falhar no meio).
  String? uploadedId;

  bool get isLocal => remote == null;
}

/// Por que um arquivo não entrou.
enum MediaRejection { tooMany, oneVideo, videoTooBig }

/// As fotos e vídeos de um formulário: começa com as já salvas, a pessoa põe e tira,
/// e [save] envia as novas e troca a lista no servidor (a primeira foto é a capa).
class MediaDraft extends ChangeNotifier {
  MediaDraft([List<MediaItem> initial = const []])
      : _items = [for (final m in initial) MediaDraftItem.remote(m)],
        _initialIds = [for (final m in initial) m.id];

  final List<MediaDraftItem> _items;
  final List<String> _initialIds;

  List<MediaDraftItem> get items => List.unmodifiable(_items);
  int get videoCount => _items.where((i) => i.isVideo).length;
  bool get isFull => _items.length >= kMaxMediaItems;

  /// Mudou algo desde o que estava salvo.
  bool get changed {
    if (_items.any((i) => i.isLocal)) return true;
    final ids = [for (final i in _items) i.remote!.id];
    return !listEquals(ids, _initialIds);
  }

  /// Põe um arquivo; devolve o motivo quando não cabe.
  MediaRejection? add(MediaDraftItem item, {int sizeBytes = 0}) {
    if (_items.length >= kMaxMediaItems) return MediaRejection.tooMany;
    if (item.isVideo && videoCount >= kMaxVideos) return MediaRejection.oneVideo;
    if (item.isVideo && sizeBytes > kMaxVideoBytes) return MediaRejection.videoTooBig;
    _items.add(item);
    notifyListeners();
    return null;
  }

  void removeAt(int index) {
    _items.removeAt(index);
    notifyListeners();
  }

  /// Leva a foto para a frente (vira a capa).
  void makeCover(int index) {
    if (index <= 0 || index >= _items.length) return;
    _items.insert(0, _items.removeAt(index));
    notifyListeners();
  }

  /// Envia o que é novo e troca a lista de [owner]/[ownerId]. Sem mudança: não chama a API
  /// e devolve null. Em erro, o que já subiu fica guardado para a próxima tentativa.
  Future<List<MediaItem>?> save(MediaRepository repository, String owner, String ownerId) async {
    if (!changed) return null;
    final ids = <String>[];
    for (final item in _items) {
      if (item.remote != null) {
        ids.add(item.remote!.id);
        continue;
      }
      item.uploadedId ??= await repository.uploadFile(
        fileName: item.fileName,
        mimeType: item.mimeType,
        bytes: item.bytes,
        filePath: item.bytes == null ? item.filePath : null,
      );
      ids.add(item.uploadedId!);
    }
    final saved = await repository.replaceOwnerMedia(owner, ownerId, ids);
    _items
      ..clear()
      ..addAll(saved.map(MediaDraftItem.remote));
    _initialIds
      ..clear()
      ..addAll(saved.map((m) => m.id));
    notifyListeners();
    return saved;
  }
}
