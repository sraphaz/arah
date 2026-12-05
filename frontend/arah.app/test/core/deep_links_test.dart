import 'package:arah_app/app_router.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('links to paths without their own screen go to the closest section', () {
    expect(deepLinkRedirect(Uri.parse('/events/e1')), '/events');
    expect(deepLinkRedirect(Uri.parse('/alerts/a1')), '/alerts');
    expect(deepLinkRedirect(Uri.parse('/orders/o1')), '/marketplace');
    expect(deepLinkRedirect(Uri.parse('/events')), isNull);
    expect(deepLinkRedirect(Uri.parse('/stays/s1')), isNull);
    expect(deepLinkRedirect(Uri.parse('/reset-password?token=x')), isNull);
  });

  test('the wallet receive link keeps who receives', () {
    expect(initialLocationFor(Uri.parse('https://app.example/wallet/send?to=u1&territoryId=t1')),
        '/wallet/send?to=u1&territoryId=t1');
  });
}
