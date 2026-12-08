/// O que as fontes abertas sabem de um lugar do mapa além do nome: descrição, foto pública com o
/// crédito, endereço, telefone, site e horário. Campos que a fonte não tem ficam nulos.
class MapPlaceDetails {
  const MapPlaceDetails({
    this.description,
    this.imageUrl,
    this.imageCredit,
    this.address,
    this.phone,
    this.website,
    this.openingHours,
    this.source,
  });

  factory MapPlaceDetails.fromJson(Map<String, dynamic> json) {
    String? text(String key) {
      final value = json[key]?.toString().trim();
      return value == null || value.isEmpty ? null : value;
    }

    return MapPlaceDetails(
      description: text('description'),
      imageUrl: text('imageUrl'),
      imageCredit: text('imageCredit'),
      address: text('address'),
      phone: text('phone'),
      website: text('website'),
      openingHours: text('openingHours'),
      source: text('source'),
    );
  }

  final String? description;
  final String? imageUrl;
  final String? imageCredit;
  final String? address;
  final String? phone;
  final String? website;
  final String? openingHours;

  /// Código da fonte (ex.: `osm`), para o crédito dos dados.
  final String? source;

  bool get isEmpty =>
      description == null && imageUrl == null && address == null && phone == null && website == null &&
      openingHours == null;
}
