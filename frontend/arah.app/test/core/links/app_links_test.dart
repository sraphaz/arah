import 'package:arah_app/app_router.dart';
import 'package:arah_app/core/links/app_links.dart';
import 'package:arah_app/features/feed/presentation/widgets/feed_item_card.dart' show postLink;
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('AC-F67-7: o convite abre o app no território certo', () {
    expect(territoryLink('t1', origin: 'https://app.example'), 'https://app.example/join?territoryId=t1');
  });

  test('AC-F67-8: o link do conteúdo guarda território e destino inteiros', () {
    final link = Uri.parse(postLink('t1', 'p1'));
    expect(link.path, '/join');
    expect(link.queryParameters['territoryId'], 't1');
    expect(safeAppPath(link.queryParameters['to']), '/post?territoryId=t1&postId=p1');
    // O roteador recebe o mesmo destino, sem perder a parte codificada.
    final opened = Uri.parse(initialLocationFor(link));
    expect(opened.path, '/join');
    expect(opened.queryParameters['to'], '/post?territoryId=t1&postId=p1');
  });

  test('um link não leva para fora do app nem volta ao convite', () {
    for (final bad in [null, '', '/', 'projects/p1', '//evil.example/x', 'https://evil.example', r'/\evil.example', '/join?territoryId=t2', '/login']) {
      expect(safeAppPath(bad), isNull, reason: '$bad');
    }
    expect(safeAppPath('/projects/p1'), '/projects/p1');
  });

  test('AC-F67-9: a página pública tem endereço próprio e, sem o encaminhamento, abre no app', () {
    final link = publicProjectLink('p1', origin: 'https://app.example');
    expect(link, 'https://app.example/p/projects/p1');
    expect(initialLocationFor(Uri.parse(link)), '/projects/p1');
    // Com o app instalado, o link chega direto ao roteador.
    expect(deepLinkRedirect(Uri.parse(link)), '/projects/p1');
  });

  test('o destino guardado volta uma vez só', () {
    final pending = PendingLink()..keep('/projects/p1');
    expect(pending.isEmpty, isFalse);
    expect(pending.take(), '/projects/p1');
    expect(pending.take(), isNull);
  });
}
