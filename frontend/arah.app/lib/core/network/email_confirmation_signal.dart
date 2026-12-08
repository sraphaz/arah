import 'package:flutter/foundation.dart';

/// Sobe cada vez que a API recusa uma ação por falta de e-mail confirmado (403 `email_not_confirmed`).
/// O shell escuta e mostra o aviso com o reenvio do link, sem cada tela tratar esse caso.
final emailNotConfirmedSignal = ValueNotifier<int>(0);

/// Código de erro da API para conta com senha que ainda não confirmou o e-mail.
const emailNotConfirmedCode = 'email_not_confirmed';
