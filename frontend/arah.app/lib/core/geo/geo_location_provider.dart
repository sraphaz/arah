import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';

/// Par de coordenadas (graus decimais) para enviar ao backend (X-Geo-Latitude, X-Geo-Longitude).
class GeoPosition {
  const GeoPosition({required this.latitude, required this.longitude});
  final double latitude;
  final double longitude;
}

/// Estado da última posição conhecida. Null até que [GeoLocationNotifier.fetch] seja chamado com sucesso.
/// Para convergência com território: o app deve chamar fetch (ex.: ao abrir o shell ou a tela de feed).
final geoLocationStateProvider =
    StateNotifierProvider<GeoLocationNotifier, GeoPosition?>((ref) {
  return GeoLocationNotifier();
});

class GeoLocationNotifier extends StateNotifier<GeoPosition?> {
  /// [platformFetch] substitui a consulta ao GPS (testes).
  GeoLocationNotifier({Future<GeoPosition?> Function()? platformFetch})
      : _platformFetch = platformFetch,
        super(null);

  final Future<GeoPosition?> Function()? _platformFetch;

  /// Obtém a posição atual e atualiza o estado. Não faz nada se permissão for negada.
  /// Chamar ao iniciar o app ou ao entrar na área do feed/território.
  ///
  /// Devolve a posição obtida nesta chamada, ou null se não deu (sem serviço,
  /// sem permissão, falha): quem precisa de posição *de agora* (verificar
  /// residência) usa o retorno, nunca o estado, que pode ser antigo.
  Future<GeoPosition?> fetch() async {
    // Erro de plataforma (ex.: permissão ausente no manifesto, serviço indisponível) vira "sem
    // posição": quem chama mostra a lista sem localização em vez de ficar carregando para sempre.
    try {
      final injected = _platformFetch;
      if (injected == null) return await _fetch();
      final position = await injected();
      if (position != null) state = position;
      return position;
    } catch (_) {
      return null;
    }
  }

  Future<GeoPosition?> _fetch() async {
    final serviceEnabled = await Geolocator.isLocationServiceEnabled();
    if (!serviceEnabled) {
      return null;
    }

    var permission = await Geolocator.checkPermission();
    if (permission == LocationPermission.denied) {
      permission = await Geolocator.requestPermission();
      // Pequena pausa após o usuário aceitar para o sistema registrar a permissão (evita falha na 1ª getCurrentPosition no Web).
      if (permission == LocationPermission.whileInUse || permission == LocationPermission.always) {
        await Future<void>.delayed(const Duration(milliseconds: 300));
      }
    }
    if (permission == LocationPermission.denied ||
        permission == LocationPermission.deniedForever) {
      return null;
    }

    // Obter posição; em alguns contextos (ex.: Web) a primeira chamada após aceitar permissão pode falhar — tentar até 2x.
    for (var attempt = 0; attempt < 2; attempt++) {
      try {
        final position = await Geolocator.getCurrentPosition(
          locationSettings: LocationSettings(
            accuracy: LocationAccuracy.medium,
            timeLimit: Duration(seconds: attempt == 0 ? 8 : 12),
          ),
        );
        final fresh = GeoPosition(
          latitude: position.latitude,
          longitude: position.longitude,
        );
        state = fresh;
        return fresh;
      } catch (_) {
        if (attempt == 0) {
          await Future<void>.delayed(const Duration(milliseconds: 400));
        }
      }
    }
    return null;
  }

  /// Limpa a posição (ex.: usuário desativou localização).
  void clear() {
    state = null;
  }
}
