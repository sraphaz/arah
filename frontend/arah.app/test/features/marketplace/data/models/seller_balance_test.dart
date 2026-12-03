import 'package:arah_app/features/marketplace/data/models/seller_balance.dart';
import 'package:flutter_test/flutter_test.dart';

String _plain(String s) => s.replaceAll('\u00a0', ' ');

void main() {
  test('SellerBalance.fromJson mapeia centavos e moeda', () {
    final balance = SellerBalance.fromJson({
      'pendingAmountInCents': 1500,
      'readyForPayoutAmountInCents': 2200,
      'paidAmountInCents': 3000,
      'currency': 'BRL',
    });
    expect(balance.pendingAmountInCents, 1500);
    expect(balance.readyForPayoutAmountInCents, 2200);
    expect(balance.paidAmountInCents, 3000);
    expect(_plain(balance.formatCents(1500, locale: 'pt')), 'R\$ 15,00');
    expect(balance.formatCents(1500, locale: 'en'), 'R\$15.00');
    expect(balance.isEmpty, isFalse);
  });

  test('SellerBalance.zero representa ausência de ledger (404)', () {
    final balance = SellerBalance.zero();
    expect(balance.isEmpty, isTrue);
    expect(_plain(balance.formatCents(0, locale: 'pt')), 'R\$ 0,00');
  });
}
