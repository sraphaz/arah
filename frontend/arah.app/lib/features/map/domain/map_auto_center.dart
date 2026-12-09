/// Quando pôr a câmera do mapa no território sozinho. Abrindo o mapa direto (link ou recarregar a
/// página), o contorno e os pontos chegam depois do mapa: a câmera vai para o território quando
/// chegam, mas nunca por cima de um movimento da pessoa (gesto ou botão de localização). Trocar de
/// território começa de novo.
class MapAutoCenter {
  String? _territory;
  String? _centeredFor;
  bool _userMoved = false;

  /// A pessoa mexeu no mapa (arrastou, deu zoom, tocou em "minha localização").
  void userMoved() => _userMoved = true;

  bool get hasUserMoved => _userMoved;

  /// Se a câmera deve ir para o território agora, com o que já chegou.
  bool shouldCenter({required String? territoryId, required bool hasDetail, required bool hasPins}) {
    if (territoryId == null || territoryId.isEmpty) return false;
    if (territoryId != _territory) {
      _territory = territoryId;
      _centeredFor = null;
      _userMoved = false;
    }
    if (_userMoved || (!hasDetail && !hasPins)) return false;
    final key = '$hasDetail-$hasPins';
    if (_centeredFor == key) return false;
    _centeredFor = key;
    return true;
  }
}
