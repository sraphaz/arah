import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Texto que outra tela sugere para a publicação (ex.: "Dizer oi"). O compositor usa e limpa; a pessoa
/// muda como quiser e nada é publicado sozinho.
final composerSuggestionProvider = StateProvider<String?>((ref) => null);
