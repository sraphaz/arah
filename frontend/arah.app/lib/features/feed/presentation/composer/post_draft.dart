import 'package:flutter/foundation.dart';

import '../../../media/presentation/media_draft.dart' show kMaxMediaItems;
import 'post_aspect.dart';

/// Uma foto escolhida para o post (ainda no aparelho).
class PostPhoto {
  PostPhoto({required this.bytes, required this.width, required this.height});

  final Uint8List bytes;
  final int width;
  final int height;

  /// Id depois do envio (para não enviar de novo se publicar falhar no meio).
  String? uploadedId;
}

/// As fotos do post na ordem do carrossel e o formato delas (como no Instagram: até 10 fotos, a primeira
/// é a capa e escolhe o formato, a não ser que a pessoa troque).
class PostDraft extends ChangeNotifier {
  PostDraft({this.maxPhotos = kMaxMediaItems});

  final int maxPhotos;
  final List<PostPhoto> _photos = [];
  PostAspect _aspect = PostAspect.portrait;
  bool _aspectChosen = false;

  List<PostPhoto> get photos => List.unmodifiable(_photos);
  PostAspect get aspect => _aspect;
  bool get isEmpty => _photos.isEmpty;
  bool get isFull => _photos.length >= maxPhotos;
  int get remaining => maxPhotos - _photos.length;

  /// Põe as fotos no fim; devolve quantas ficaram de fora por passar do limite.
  int addAll(Iterable<PostPhoto> photos) {
    var skipped = 0;
    for (final photo in photos) {
      if (isFull) {
        skipped++;
        continue;
      }
      _photos.add(photo);
    }
    _syncAspect();
    notifyListeners();
    return skipped;
  }

  void removeAt(int index) {
    if (index < 0 || index >= _photos.length) return;
    _photos.removeAt(index);
    if (_photos.isEmpty) _aspectChosen = false;
    _syncAspect();
    notifyListeners();
  }

  /// Muda a ordem do carrossel (índices como os de `ReorderableListView`).
  void move(int oldIndex, int newIndex) {
    if (oldIndex < 0 || oldIndex >= _photos.length) return;
    final target = newIndex > oldIndex ? newIndex - 1 : newIndex;
    if (target == oldIndex || target < 0 || target >= _photos.length) return;
    _photos.insert(target, _photos.removeAt(oldIndex));
    _syncAspect();
    notifyListeners();
  }

  /// Formato escolhido pela pessoa: vale para todas as fotos e não muda mais sozinho.
  void chooseAspect(PostAspect aspect) {
    // O recorte muda: o que já tinha subido no formato anterior precisa subir de novo.
    if (aspect != _aspect) {
      for (final photo in _photos) {
        photo.uploadedId = null;
      }
    }
    _aspect = aspect;
    _aspectChosen = true;
    notifyListeners();
  }

  void clear() {
    _photos.clear();
    _aspectChosen = false;
    _aspect = PostAspect.portrait;
    notifyListeners();
  }

  // Sem escolha da pessoa, a capa (primeira foto) decide o formato.
  void _syncAspect() {
    if (_aspectChosen || _photos.isEmpty) return;
    final aspect = PostAspect.closestTo(_photos.first.width, _photos.first.height);
    if (aspect == _aspect) return;
    for (final photo in _photos) {
      photo.uploadedId = null;
    }
    _aspect = aspect;
  }
}

/// Título do post quando a pessoa não escreve um: a primeira linha da legenda, até 80 caracteres
/// (cortada no fim de uma palavra). A API ainda pede título; no Instagram só existe a legenda.
String titleFromCaption(String caption, {int max = 80}) {
  final firstLine = caption.trim().split('\n').first.trim();
  if (firstLine.length <= max) return firstLine;
  final cut = firstLine.substring(0, max);
  final space = cut.lastIndexOf(' ');
  return '${(space > max ~/ 2 ? cut.substring(0, space) : cut).trimRight()}…';
}

/// O título foi tirado da legenda (a pessoa não escreveu um)? Aí ele só repetiria o começo do
/// texto, então o card mostra só a legenda, como no Instagram.
bool isTitleFromCaption(String title, String? caption) {
  if (caption == null || caption.trim().isEmpty) return false;
  return title.trim() == titleFromCaption(caption);
}
