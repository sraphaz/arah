/// Rota do perfil de outra pessoa; [name] mostra o nome enquanto carrega.
String personProfileRoute(String userId, {String? name}) {
  final query = (name?.trim().isNotEmpty ?? false)
      ? '?name=${Uri.encodeComponent(name!.trim())}'
      : '';
  return '/people/${Uri.encodeComponent(userId)}$query';
}
