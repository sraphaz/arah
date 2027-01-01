import 'dart:async';
import 'dart:ui' as ui;

import 'package:cached_network_image/cached_network_image.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../../auth/presentation/providers/auth_state_provider.dart';

final _privateMediaPath = RegExp(r'^/api/v1/media/([0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})$', caseSensitive: false);

/// Id da mídia quando [url] é o endereço da API, que confere quem pede (chat, post só para moradores,
/// oferta num pedido); null para os links que abrem sem login.
String? privateMediaId(String url) => _privateMediaPath.firstMatch(url)?.group(1);

/// A foto de [url]: `data:` nas demonstrações, com o login quando a mídia é privada, ou direto da rede.
ImageProvider mediaImageProvider(BuildContext context, String url) {
  if (url.startsWith('data:')) return MemoryImage(UriData.parse(url).contentAsBytes());
  final id = privateMediaId(url);
  if (id == null) return CachedNetworkImageProvider(url);
  final container = ProviderScope.containerOf(context, listen: false);
  return PrivateMediaImage(
    mediaId: id,
    accountId: container.read(currentUserIdProvider),
    // O cliente é lido na hora de buscar: o acesso pode ter sido renovado desde que a tela abriu.
    load: (id) => container.read(bffClientProvider).getBytes('media', id),
  );
}

/// Foto que só abre com o login de quem está usando. Fica só na memória, nunca no disco do aparelho
/// (no navegador, a API responde `no-store`), e cada conta tem a sua: quem entra depois não vê a que outra pessoa abriu.
@immutable
class PrivateMediaImage extends ImageProvider<PrivateMediaImage> {
  const PrivateMediaImage({required this.mediaId, required this.accountId, required this.load});

  final String mediaId;
  final String? accountId;
  final Future<List<int>> Function(String mediaId) load;

  @override
  Future<PrivateMediaImage> obtainKey(ImageConfiguration configuration) => SynchronousFuture(this);

  @override
  ImageStreamCompleter loadImage(PrivateMediaImage key, ImageDecoderCallback decode) =>
      MultiFrameImageStreamCompleter(codec: key._fetch(decode), scale: 1, debugLabel: 'media/${key.mediaId}');

  Future<ui.Codec> _fetch(ImageDecoderCallback decode) async {
    try {
      final bytes = await load(mediaId);
      return await decode(await ui.ImmutableBuffer.fromUint8List(Uint8List.fromList(bytes)));
    } catch (_) {
      // A falha não fica guardada: ao voltar à tela, a foto é buscada de novo.
      scheduleMicrotask(() => PaintingBinding.instance.imageCache.evict(this));
      rethrow;
    }
  }

  @override
  bool operator ==(Object other) =>
      other is PrivateMediaImage && other.mediaId == mediaId && other.accountId == accountId;

  @override
  int get hashCode => Object.hash(mediaId, accountId);
}
