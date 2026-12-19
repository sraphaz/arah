import 'package:arah_app/core/utils/status_words.dart';
import 'package:arah_app/l10n/app_localizations_pt.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  final l10n = AppLocalizationsPt();
  test('situações da API viram palavras em português', () {
    expect(statusWord(l10n, 'ACTIVE'), 'Ativa');
    expect(statusWord(l10n, 'past_due'), 'Pagamento atrasado');
    expect(statusWord(l10n, 'Cancelled'), 'Cancelada');
    expect(statusWord(l10n, 'ARCHIVED'), 'Arquivada');
    expect(statusWord(l10n, 'SOMETHING_NEW'), 'SOMETHING NEW');
  });
}
