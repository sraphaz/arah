import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/auth/data/models/auth_models.dart';
import 'package:arah_app/features/auth/data/repositories/auth_repository.dart';
import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/membership/data/models/residency_request.dart';
import 'package:arah_app/features/membership/data/repositories/residency_requests_repository.dart';
import 'package:arah_app/features/membership/presentation/providers/residency_requests_provider.dart';
import 'package:arah_app/features/profile/data/models/me_profile.dart';
import 'package:arah_app/features/profile/presentation/providers/me_profile_provider.dart';
import 'package:arah_app/features/profile/presentation/screens/profile_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

class _FakeAuthStateNotifierWithSession extends AuthStateNotifier {
  _FakeAuthStateNotifierWithSession();
  @override
  Future<AuthSession?> build() async => const AuthSession(
        accessToken: 'test-token',
        user: AuthUser(id: '1', displayName: 'Test User', email: 'test@test.com'),
      );
}

class _FakeRequests implements ResidencyRequestsRepository {
  _FakeRequests(this.items);

  final List<ResidencyRequest> items;

  @override
  Future<List<ResidencyRequest>> listIncoming({int pageSize = 50}) async => items;

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

void main() {
  testWidgets('ProfileScreen when logged in shows profile and account tools', (WidgetTester tester) async {
    final profile = MeProfile(
      id: '1',
      displayName: 'Test User',
      email: 'test@test.com',
      createdAtUtc: DateTime.utc(2024, 1, 1),
    );

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          authStateProvider.overrideWith(() => _FakeAuthStateNotifierWithSession()),
          meProfileProvider.overrideWith((ref) async => profile),
          meInterestsProvider.overrideWith((ref) async => const ['Pesca artesanal']),
          residencyRequestsRepositoryProvider.overrideWithValue(_FakeRequests([
            ResidencyRequest.fromJson({
              'joinRequestId': 'j1',
              'territoryId': 't1',
              'requesterUserId': 'u9',
              'requesterDisplayName': 'Seu Zé',
            })!,
          ])),
        ],
        child: MaterialApp(
          theme: AppTheme.dark,
          locale: const Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          // Na MainShell o título "Perfil" vem do cabeçalho da aba.
          home: const Scaffold(body: ProfileScreen()),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Test User'), findsOneWidget);
    expect(find.text('Minha conta'), findsOneWidget);
    expect(find.text('Mensagens'), findsOneWidget);
    // Pedido para morar que chegou para mim aparece como atalho.
    expect(find.text('Pedidos para morar'), findsOneWidget);
    expect(find.text('1 esperando resposta'), findsOneWidget);
    // Os interesses ficam abaixo da dobra na lista do perfil.
    await tester.scrollUntilVisible(find.text('Pesca artesanal'), 300);
    expect(find.text('Pesca artesanal'), findsOneWidget);
  });
}
