import 'dart:typed_data';
import 'dart:ui';

import 'package:arah_app/features/feed/presentation/composer/post_aspect.dart';
import 'package:arah_app/features/feed/presentation/composer/post_draft.dart';
import 'package:flutter_test/flutter_test.dart';

PostPhoto _photo(int width, int height) => PostPhoto(bytes: Uint8List(0), width: width, height: height);

void main() {
  group('formato do post (como no Instagram)', () {
    test('a foto escolhe o formato mais próximo: 1:1, 4:5 ou 1,91:1', () {
      expect(PostAspect.closestTo(1080, 1080), PostAspect.square);
      expect(PostAspect.closestTo(1152, 1536), PostAspect.portrait); // 3:4 fica no retrato
      expect(PostAspect.closestTo(1080, 1920), PostAspect.portrait); // story vira retrato
      expect(PostAspect.closestTo(1920, 1080), PostAspect.landscape);
      expect(PostAspect.closestTo(0, 0), PostAspect.portrait);
    });

    test('o recorte é central e no formato pedido', () {
      expect(centerCropRect(2000, 1000, 1), const Rect.fromLTWH(500, 0, 1000, 1000));
      expect(centerCropRect(1000, 2000, 0.8), const Rect.fromLTWH(0, 375, 1000, 1250));
      final wide = centerCropRect(1000, 1000, 1.91);
      expect(wide.width, 1000);
      expect(wide.height, closeTo(1000 / 1.91, 0.001));
    });

    test('a saída tem no máximo 1080 de largura e não amplia foto pequena', () {
      expect(outputSize(const Rect.fromLTWH(0, 0, 3000, 3750), 0.8), const Size(1080, 1350));
      expect(outputSize(const Rect.fromLTWH(0, 0, 640, 640), 1), const Size(640, 640));
    });
  });

  group('rascunho do carrossel', () {
    test('até 10 fotos; a capa define o formato até a pessoa escolher outro', () {
      final draft = PostDraft();
      expect(draft.addAll([for (var i = 0; i < 12; i++) _photo(1920, 1080)]), 2);
      expect(draft.photos, hasLength(10));
      expect(draft.isFull, isTrue);
      expect(draft.aspect, PostAspect.landscape);

      draft.chooseAspect(PostAspect.square);
      draft.removeAt(0);
      expect(draft.aspect, PostAspect.square, reason: 'a escolha da pessoa não muda sozinha');
    });

    test('a ordem muda como no ReorderableListView e a nova capa decide o formato', () {
      final draft = PostDraft();
      final square = _photo(1000, 1000);
      final tall = _photo(1080, 1350);
      final wide = _photo(1910, 1000);
      draft.addAll([square, tall, wide]);
      expect(draft.aspect, PostAspect.square);

      draft.move(2, 0); // a paisagem vira capa
      expect(draft.photos, [wide, square, tall]);
      expect(draft.aspect, PostAspect.landscape);

      draft.move(0, 3); // de volta para o fim
      expect(draft.photos, [square, tall, wide]);
    });

    test('trocar o formato invalida o que já subiu (o recorte mudou)', () {
      final draft = PostDraft();
      final photo = _photo(1080, 1350)..uploadedId = 'm1';
      draft.addAll([photo]);
      draft.chooseAspect(PostAspect.portrait);
      expect(photo.uploadedId, 'm1');
      draft.chooseAspect(PostAspect.square);
      expect(photo.uploadedId, isNull);
    });
  });

  test('sem título, vale a primeira linha da legenda (até 80 caracteres)', () {
    expect(titleFromCaption('Fundação do território de Socorro\nVenham todos!'), 'Fundação do território de Socorro');
    final long = 'palavra ' * 20;
    final title = titleFromCaption(long);
    expect(title.length, lessThanOrEqualTo(81));
    expect(title.endsWith('…'), isTrue);
  });

  test('título tirado da legenda é reconhecido; título escrito pela pessoa não', () {
    const caption = 'Hoje fundamos o Território de Socorro no Arah! Assembleia sábado, 20/12, às 10h, na Praça da Matriz.';
    expect(isTitleFromCaption(titleFromCaption(caption), caption), isTrue);
    expect(isTitleFromCaption('Fundação de Socorro', caption), isFalse);
    expect(isTitleFromCaption('Qualquer', null), isFalse);
    expect(isTitleFromCaption('Qualquer', '  '), isFalse);
  });
}
