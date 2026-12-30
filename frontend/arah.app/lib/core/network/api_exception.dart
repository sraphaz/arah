/// Exceção de chamada à API/BFF.
class ApiException implements Exception {
  ApiException(this.message, {this.statusCode, this.body, this.originalError, this.serverError, this.code});
  final String message;
  final int? statusCode;
  final String? body;
  final Object? originalError;
  /// Mensagem de erro retornada pela API (ex: campo "error" do JSON).
  final String? serverError;

  /// Código de erro da API (campo "code" do JSON), quando houver.
  final String? code;

  /// Ação recusada porque a conta ainda não confirmou o e-mail.
  bool get isEmailNotConfirmed => statusCode == 403 && code == 'email_not_confirmed';

  bool get isUnauthorized => statusCode == 401;
  bool get isRateLimited => statusCode == 429;
  bool get isForbidden => statusCode == 403;

  static final _knownErrors = <String, String>{
    'Email is required.': 'E-mail é obrigatório.',
    'Display name is required.': 'Nome é obrigatório.',
    'Password must be at least 6 characters.': 'A senha deve ter no mínimo 6 caracteres.',
    'Email and password are required.': 'E-mail e senha são obrigatórios.',
    'Invalid email or password.': 'E-mail ou senha inválidos.',
    'Invalid email or password': 'E-mail ou senha inválidos.',
    'User already exists with this email.': 'Já existe uma conta com este e-mail.',
    'Email already registered.': 'Já existe uma conta com este e-mail.',
    'Confirm your email before doing this.': 'Confirme seu e-mail para continuar: abra o link que enviamos.',
    'Too many failed attempts for this account. Try again later or reset your password.':
        'Muitas tentativas com senha errada. Tente de novo em alguns minutos ou redefina a senha.',
    'Too many attempts. Sign in again.': 'Muitas tentativas. Entre de novo.',
    'You already reviewed this stay.': 'Você já avaliou esta estadia.',
    'This stay cannot be reviewed now.': 'Esta estadia não pode mais ser avaliada.',
  };

  /// Mensagem para exibir ao usuário. Em 4xx, prefere [serverError] da API quando existir, para não suprimir o erro real.
  /// Nunca mostra detalhe técnico (código HTTP, nome de exceção, endereço do servidor).
  String get userMessage {
    if (isUnauthorized) return 'Sessão expirada. Faça login novamente.';
    if (isRateLimited) return 'Muitas tentativas. Tente em alguns minutos.';
    // 4xx (exceto 401): mostrar mensagem da API (serverError) quando existir, senão fallback genérico
    if (statusCode != null && statusCode! >= 400 && statusCode! < 500) {
      if (serverError != null && serverError!.trim().isNotEmpty) return _knownErrors[serverError!] ?? serverError!;
      if (isForbidden) return 'Você não tem permissão para fazer isso.';
      if (statusCode == 404) return 'Não encontramos o que você procurava.';
      return genericMessage;
    }
    if (statusCode != null && statusCode! >= 500) return serverDownMessage;
    // Erro de rede (sem status HTTP): sem internet, servidor inacessível ou conexão recusada.
    final lower = message.toLowerCase();
    if (statusCode == null &&
        (message.contains('rede') || lower.contains('network') || lower.contains('connection') || lower.contains('xmlhttprequest') || lower.contains('socket'))) {
      return offlineMessage;
    }
    // Resposta 2xx que o app não conseguiu ler (formato inesperado).
    if (statusCode != null && statusCode! < 400) return unreadableMessage;
    final raw = serverError ?? message;
    if (raw.startsWith('Resposta inválida')) return unreadableMessage;
    final known = _knownErrors[raw];
    if (known != null) return known;
    return looksTechnical(raw) ? genericMessage : raw;
  }

  static const offlineMessage = 'Sem conexão com o Arah. Confira sua internet e tente de novo.';
  static const serverDownMessage = 'O Arah está instável agora. Tente de novo em instantes.';
  static const unreadableMessage = 'Não conseguimos ler a resposta do servidor. Tente de novo.';
  static const genericMessage = 'Algo deu errado. Tente de novo.';

  /// Texto que só faz sentido para quem programa (não deve chegar à tela).
  static bool looksTechnical(String text) {
    final t = text.trim();
    if (t.isEmpty) return true;
    return RegExp(r'^HTTP \d+|Exception|Error:|subtype|Null check|type .* is not|localhost|BFF|stack', caseSensitive: false).hasMatch(t);
  }

  @override
  String toString() => 'ApiException($message, statusCode: $statusCode)';
}
