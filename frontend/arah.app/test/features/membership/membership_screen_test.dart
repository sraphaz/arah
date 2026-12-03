import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/features/membership/presentation/screens/membership_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref, MembershipInfo membership) {
    state = MembershipState(membership: membership);
  }

  @override
  Future<void> refresh() async {}
}

Widget _app(MembershipInfo membership) => ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        currentTerritoryNameProvider.overrideWithValue('Camburi'),
        membershipProvider.overrideWith((ref) => _FakeMembershipNotifier(ref, membership)),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: MembershipScreen(),
      ),
    );

void main() {
  test('verificação vem das flags; datas antigas não valem', () {
    final both = MembershipInfo.fromJson({
      'id': 'm1',
      'role': 'RESIDENT',
      'residencyVerification': 'GeoVerified, DocumentVerified',
    });
    expect(both.isGeoVerified, isTrue);
    expect(both.isDocumentVerified, isTrue);
    final byDate = MembershipInfo.fromJson({
      'id': 'm1',
      'role': 'RESIDENT',
      'residencyVerification': 'None',
      'lastGeoVerifiedAtUtc': '2026-11-01T10:00:00Z',
    });
    // Voltou a morar depois de mudar: flags zeradas, data antiga guardada.
    expect(byDate.isGeoVerified, isFalse);
    expect(byDate.isVerified, isFalse);
  });

  testWidgets('visitante vê o pedido de residência, sem verificação', (tester) async {
    await tester.pumpWidget(_app(const MembershipInfo(
        id: 'm1', userId: 'u1', territoryId: 't1', role: 'VISITOR')));
    await tester.pumpAndSettle();

    expect(find.text('Solicitar residência'), findsOneWidget);
    expect(find.text('Verificar por localização'), findsNothing);
  });

  testWidgets('morador sem verificação vê as duas formas', (tester) async {
    await tester.pumpWidget(_app(const MembershipInfo(
        id: 'm1', userId: 'u1', territoryId: 't1', role: 'RESIDENT',
        residencyVerification: 'None')));
    await tester.pumpAndSettle();

    expect(find.text('Residência ainda não verificada.'), findsOneWidget);
    expect(find.text('Verificar por localização'), findsOneWidget);
    expect(find.text('Enviar comprovante'), findsOneWidget);
    expect(find.text('Solicitar residência'), findsNothing);
  });

  testWidgets('morador verificado vê a data e nada a fazer', (tester) async {
    await tester.pumpWidget(_app(MembershipInfo(
        id: 'm1', userId: 'u1', territoryId: 't1', role: 'RESIDENT',
        residencyVerification: 'DocumentVerified',
        lastDocumentVerifiedAt: DateTime(2026, 11, 20))));
    await tester.pumpAndSettle();

    expect(find.textContaining('por comprovante em'), findsOneWidget);
    expect(find.text('Enviar comprovante'), findsNothing);
  });
}
