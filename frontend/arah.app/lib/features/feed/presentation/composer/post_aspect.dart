import 'dart:typed_data';
import 'dart:ui' as ui;

import 'package:flutter/painting.dart';

/// Formatos de post do Instagram: quadrado (1:1), retrato (4:5) e paisagem (1,91:1).
/// Como lá, a primeira foto escolhe o formato e todas as fotos do post saem nele.
enum PostAspect {
  square(1),
  portrait(4 / 5),
  landscape(1.91);

  const PostAspect(this.ratio);

  /// Largura ÷ altura.
  final double ratio;

  /// Formato mais próximo de uma foto com essa largura e altura.
  static PostAspect closestTo(int width, int height) {
    if (width <= 0 || height <= 0) return PostAspect.portrait;
    final ratio = width / height;
    return PostAspect.values.reduce((a, b) => (ratio - a.ratio).abs() <= (ratio - b.ratio).abs() ? a : b);
  }
}

/// Largura de saída (padrão do Instagram: 1080 px de largura).
const int kPostOutputWidth = 1080;

/// Área central da imagem com o formato pedido (o mesmo corte que a prévia mostra com `BoxFit.cover`).
Rect centerCropRect(int width, int height, double ratio) {
  final w = width.toDouble();
  final h = height.toDouble();
  if (w / h > ratio) {
    final cropWidth = h * ratio;
    return Rect.fromLTWH((w - cropWidth) / 2, 0, cropWidth, h);
  }
  final cropHeight = w / ratio;
  return Rect.fromLTWH(0, (h - cropHeight) / 2, w, cropHeight);
}

/// Tamanho final: no máximo [kPostOutputWidth] de largura, sem ampliar foto pequena.
Size outputSize(Rect crop, double ratio) {
  final width = crop.width < kPostOutputWidth ? crop.width.roundToDouble() : kPostOutputWidth.toDouble();
  return Size(width, (width / ratio).roundToDouble());
}

/// Dimensões de uma imagem (sem guardar a imagem decodificada).
Future<Size> imageSize(Uint8List bytes) async {
  final codec = await ui.instantiateImageCodec(bytes);
  final frame = await codec.getNextFrame();
  final size = Size(frame.image.width.toDouble(), frame.image.height.toDouble());
  frame.image.dispose();
  codec.dispose();
  return size;
}

/// Recorta a foto no formato do post (corte central) e reduz para 1080 px de largura. Devolve PNG.
/// O arquivo publicado já sai no formato escolhido: o feed mostra exatamente o que a prévia mostrou.
Future<Uint8List> cropToAspect(Uint8List bytes, PostAspect aspect) async {
  final codec = await ui.instantiateImageCodec(bytes);
  final frame = await codec.getNextFrame();
  final source = frame.image;
  try {
    final crop = centerCropRect(source.width, source.height, aspect.ratio);
    final size = outputSize(crop, aspect.ratio);
    final recorder = ui.PictureRecorder();
    final canvas = ui.Canvas(recorder);
    canvas.drawImageRect(
      source,
      crop,
      Offset.zero & size,
      ui.Paint()..filterQuality = ui.FilterQuality.high,
    );
    final picture = recorder.endRecording();
    final output = await picture.toImage(size.width.toInt(), size.height.toInt());
    final data = await output.toByteData(format: ui.ImageByteFormat.png);
    output.dispose();
    picture.dispose();
    return data!.buffer.asUint8List();
  } finally {
    source.dispose();
    codec.dispose();
  }
}
