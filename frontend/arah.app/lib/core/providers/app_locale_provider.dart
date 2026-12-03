import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../config/constants.dart';

/// Idiomas que o app oferece em Configurações, na ordem da lista.
const appLocales = [Locale('pt'), Locale('en')];

/// Idioma do app, escolhido em Configurações e guardado no aparelho.
/// Padrão: português (o território do piloto é brasileiro).
final appLocaleProvider =
    StateNotifierProvider<AppLocaleNotifier, Locale>((ref) => AppLocaleNotifier());

class AppLocaleNotifier extends StateNotifier<Locale> {
  AppLocaleNotifier() : super(appLocales.first) {
    _load();
  }

  Future<void> _load() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final code = prefs.getString(AppConstants.keyAppLocale);
      if (code == null || !mounted) return;
      for (final locale in appLocales) {
        if (locale.languageCode == code) state = locale;
      }
    } catch (_) {
      // Sem armazenamento: fica no padrão.
    }
  }

  Future<void> setLocale(Locale locale) async {
    if (!appLocales.any((l) => l.languageCode == locale.languageCode)) return;
    state = locale;
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString(AppConstants.keyAppLocale, locale.languageCode);
    } catch (_) {
      // Sem armazenamento: vale até fechar o app.
    }
  }
}
