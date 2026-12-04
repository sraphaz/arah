/// Foto ou vídeo de um pedido, oferta, hospedagem ou compra coletiva (campo `media` das respostas).
class MediaItem {
  const MediaItem({required this.id, required this.url, this.isVideo = false, this.mimeType = ''});

  final String id;
  final String url;
  final bool isVideo;
  final String mimeType;

  static MediaItem? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    final url = json['url']?.toString() ?? '';
    if (id.isEmpty || url.isEmpty) return null;
    return MediaItem(
      id: id,
      url: url,
      isVideo: json['type']?.toString() == 'Video',
      mimeType: json['mimeType']?.toString() ?? '',
    );
  }

  /// Lê a lista `media` (ausente ou inválida: lista vazia).
  static List<MediaItem> listFrom(Object? json) => json is List
      ? json.map(MediaItem.fromJson).whereType<MediaItem>().toList(growable: false)
      : const [];
}

/// A capa: a primeira foto (vídeos não viram capa).
String? mediaCoverUrl(List<MediaItem> media) {
  for (final item in media) {
    if (!item.isVideo) return item.url;
  }
  return null;
}
