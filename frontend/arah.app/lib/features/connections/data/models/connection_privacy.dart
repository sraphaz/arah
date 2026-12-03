/// Quem pode me adicionar (ConnectionRequestPolicy da API).
enum WhoCanAddMe { anyone, residentsOnly, connectionsOnly, disabled }

/// Quem vê minhas conexões (ConnectionVisibility da API).
enum WhoCanSeeConnections { onlyMe, myConnections, territoryMembers, everyone }

/// Privacidade das conexões (GET/PUT connections/privacy).
class ConnectionPrivacy {
  const ConnectionPrivacy({
    this.whoCanAddMe = WhoCanAddMe.anyone,
    this.whoCanSeeConnections = WhoCanSeeConnections.myConnections,
    this.showConnectionsInProfile = true,
  });

  final WhoCanAddMe whoCanAddMe;
  final WhoCanSeeConnections whoCanSeeConnections;
  final bool showConnectionsInProfile;

  /// Nome do valor na API ("ResidentsOnly"…): o enum Dart em PascalCase.
  static String apiName(Enum value) =>
      value.name[0].toUpperCase() + value.name.substring(1);

  static T _parse<T extends Enum>(List<T> values, Object? raw, T fallback) {
    final text = raw?.toString().toLowerCase() ?? '';
    for (final value in values) {
      if (value.name.toLowerCase() == text) return value;
    }
    return fallback;
  }

  factory ConnectionPrivacy.fromJson(Map<String, dynamic> json) =>
      ConnectionPrivacy(
        whoCanAddMe: _parse(
            WhoCanAddMe.values, json['whoCanAddMe'], WhoCanAddMe.anyone),
        whoCanSeeConnections: _parse(WhoCanSeeConnections.values,
            json['whoCanSeeMyConnections'], WhoCanSeeConnections.myConnections),
        showConnectionsInProfile: json['showConnectionsInProfile'] != false,
      );

  ConnectionPrivacy copyWith({
    WhoCanAddMe? whoCanAddMe,
    WhoCanSeeConnections? whoCanSeeConnections,
    bool? showConnectionsInProfile,
  }) =>
      ConnectionPrivacy(
        whoCanAddMe: whoCanAddMe ?? this.whoCanAddMe,
        whoCanSeeConnections: whoCanSeeConnections ?? this.whoCanSeeConnections,
        showConnectionsInProfile:
            showConnectionsInProfile ?? this.showConnectionsInProfile,
      );

  Map<String, dynamic> toJson() => {
        'whoCanAddMe': apiName(whoCanAddMe),
        'whoCanSeeMyConnections': apiName(whoCanSeeConnections),
        'showConnectionsInProfile': showConnectionsInProfile,
      };
}
