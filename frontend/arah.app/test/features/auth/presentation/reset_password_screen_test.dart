import 'package:arah_app/app_router.dart';
import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/storage/secure_storage_service.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/auth/data/repositories/auth_repository.dart';
import 'package:arah_app/features/auth/presentation/screens/reset_password_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _RecordingAuthRepository extends AuthRepository {
  _RecordingAuthRepository({this.fail = false})
      : super(config: const AppConfig(bffBaseUrl: 'http://test'), secureStorage: SecureStorageService());
  final bool fail;
  final calls = <Map<String, String>>[];

  @override
  Future<void> resetPassword({required String email, required String token, required String newPassword}) async {
    calls.add({'email': email, 'token': token, 'password': newPassword});
    if (fail) {
      throw ApiException('bad', statusCode: 400, serverError: 'Invalid or expired link.');
    }
  }

  @override
  Future<void> forgotPassword(String email) async {}
}

Widget _app(AuthRepository repo) {
  final router = GoRouter(
    initialLocation: '/reset-password?email=ana%40example.com&token=abc.123.sig',
    routes: [
      GoRoute(
        path: '/reset-password',
        builder: (_, s) => ResetPasswordScreen(
          email: s.uri.queryParameters['email'],
          token: s.uri.queryParameters['token'],
        ),
      ),
      GoRoute(path: '/login', builder: (_, __) => const Text('login-route')),
    ],
  );
  return ProviderScope(
    overrides: [authRepositoryProvider.overrideWithValue(repo)],
    child: MaterialApp.router(
      theme: AppTheme.dark,
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      routerConfig: router,
    ),
  );
}

Future<void> _fillPasswords(WidgetTester tester, String a, String b) async {
  final fields = find.byType(TextFormField);
  await tester.enterText(fields.at(2), a);
  await tester.enterText(fields.at(3), b);
  await tester.tap(find.text('Salvar nova senha'));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('opened from the email link, saves the new password and goes to login', (tester) async {
    final repo = _RecordingAuthRepository();
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.text('ana@example.com'), findsOneWidget);
    expect(find.text('abc.123.sig'), findsOneWidget);
    await _fillPasswords(tester, 'nova-senha', 'nova-senha');

    expect(repo.calls.single, {'email': 'ana@example.com', 'token': 'abc.123.sig', 'password': 'nova-senha'});
    expect(find.text('login-route'), findsOneWidget);
  });

  testWidgets('does not send when the passwords differ', (tester) async {
    final repo = _RecordingAuthRepository();
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    await _fillPasswords(tester, 'nova-senha', 'outra-senha');

    expect(repo.calls, isEmpty);
  });

  testWidgets('an expired link offers a new one', (tester) async {
    final repo = _RecordingAuthRepository(fail: true);
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    await _fillPasswords(tester, 'nova-senha', 'nova-senha');

    expect(find.text('Enviar outro link'), findsOneWidget);
  });

  test('email links opened as a path land on the right screen', () {
    expect(initialLocationFor(Uri.parse('https://app.arah.example/reset-password?token=a.b.c&email=x%40y.z')),
        '/reset-password?token=a.b.c&email=x%40y.z');
    expect(initialLocationFor(Uri.parse('https://app.arah.example/')), '/');
    expect(initialLocationFor(Uri.parse('https://app.arah.example/#/home')), '/');
    expect(initialLocationFor(Uri.parse('https://app.arah.example/events/e1')), '/events');
    expect(initialLocationFor(Uri.parse('https://app.arah.example/orders/o1')), '/marketplace');
    expect(initialLocationFor(Uri.parse('https://app.arah.example/insights')), '/insights');
    expect(initialLocationFor(Uri.parse('https://app.arah.example/projects/p1')), '/projects/p1');
    expect(initialLocationFor(Uri.parse('https://app.arah.example/stays/s1')), '/stays/s1');
    expect(initialLocationFor(Uri.parse('https://app.arah.example/whatever')), '/');
  });
}
