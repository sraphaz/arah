import 'package:arah_app/core/utils/money.dart';
import 'package:flutter_test/flutter_test.dart';

String _plain(String s) => s.replaceAll(' ', ' ');

void main() {
  test('formatMoney usa o símbolo e a pontuação do idioma', () {
    expect(_plain(formatMoney(1234.5, currency: 'BRL', locale: 'pt')), r'R$ 1.234,50');
    expect(formatMoney(18, currency: 'brl', locale: 'en'), r'R$18.00');
    // Sem moeda: real.
    expect(_plain(formatMoney(18, locale: 'pt')), r'R$ 18,00');
  });
}
