import 'package:arah_app/features/map/domain/map_auto_center.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('abrindo direto no mapa: centraliza quando o contorno e os pontos chegam, uma vez cada', () {
    final c = MapAutoCenter();
    expect(c.shouldCenter(territoryId: null, hasDetail: false, hasPins: false), isFalse);
    expect(c.shouldCenter(territoryId: 'A', hasDetail: false, hasPins: false), isFalse); // nada chegou
    expect(c.shouldCenter(territoryId: 'A', hasDetail: false, hasPins: true), isTrue); // pontos chegaram
    expect(c.shouldCenter(territoryId: 'A', hasDetail: false, hasPins: true), isFalse); // mesma coisa: não repete
    expect(c.shouldCenter(territoryId: 'A', hasDetail: true, hasPins: true), isTrue); // contorno chegou
  });

  test('depois que a pessoa mexe no mapa (gesto ou localização), os dados não puxam a câmera', () {
    final c = MapAutoCenter();
    expect(c.shouldCenter(territoryId: 'A', hasDetail: true, hasPins: false), isTrue);
    c.userMoved();
    expect(c.shouldCenter(territoryId: 'A', hasDetail: true, hasPins: true), isFalse);
  });

  test('trocar de território começa de novo, e o gesto no novo território vale', () {
    final c = MapAutoCenter();
    c.shouldCenter(territoryId: 'A', hasDetail: true, hasPins: true);
    c.userMoved();
    // B ainda carregando: a troca zera o gesto de A.
    expect(c.shouldCenter(territoryId: 'B', hasDetail: false, hasPins: false), isFalse);
    expect(c.hasUserMoved, isFalse);
    // A pessoa mexe em B antes dos dados: quando chegam, a câmera fica onde ela deixou.
    c.userMoved();
    expect(c.shouldCenter(territoryId: 'B', hasDetail: true, hasPins: true), isFalse);
  });
}
