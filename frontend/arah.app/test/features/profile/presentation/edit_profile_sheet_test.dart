import 'package:arah_app/features/profile/data/models/me_profile.dart';
import 'package:arah_app/features/profile/data/repositories/me_profile_repository.dart';
import 'package:arah_app/features/profile/presentation/providers/me_profile_provider.dart';
import 'package:arah_app/features/profile/presentation/widgets/edit_profile_sheet.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeMeProfileRepository implements MeProfileRepository {
  final calls = <String>[];

  @override
  Future<MeProfile> updateDisplayName(String displayName) async {
    calls.add('name:$displayName');
    return _profile;
  }

  @override
  Future<MeProfile> updateBio(String? bio) async {
    calls.add('bio:$bio');
    return _profile;
  }

  @override
  Future<MeProfile> getProfile() async => _profile;

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

final _profile = MeProfile(
  id: 'u1',
  displayName: 'Ana Souza',
  bio: 'Moro perto da praia.',
  createdAtUtc: DateTime.utc(2026, 1, 1),
);

void main() {
  test('tipo da imagem vem dos bytes, não do nome', () {
    final webp = [0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50];
    expect(imageMimeType(webp, null, 'foto.jpg'), 'image/webp');
    expect(imageMimeType(const [0x89, 0x50, 0x4E, 0x47], null, 'x'), 'image/png');
    expect(imageMimeType(const [0xFF, 0xD8, 0xFF, 0xE0], 'image/png', 'x.png'),
        'image/jpeg');
    expect(imageMimeType(const [1, 2, 3], 'image/heic', 'x'), 'image/heic');
    expect(imageMimeType(const [1, 2, 3], null, 'x.gif'), 'image/gif');
  });

  testWidgets('salva só o que mudou', (tester) async {
    final repo = _FakeMeProfileRepository();
    await tester.pumpWidget(ProviderScope(
      overrides: [meProfileRepositoryProvider.overrideWithValue(repo)],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(
          body: Builder(
            builder: (context) => TextButton(
              onPressed: () => showEditProfileSheet(context, _profile),
              child: const Text('abrir'),
            ),
          ),
        ),
      ),
    ));
    await tester.tap(find.text('abrir'));
    await tester.pumpAndSettle();

    expect(find.text('Editar perfil'), findsOneWidget);
    expect(find.text('Trocar foto'), findsOneWidget);

    await tester.enterText(find.byType(TextField).first, 'Ana S.');
    await tester.tap(find.text('Salvar'));
    await tester.pumpAndSettle();

    expect(repo.calls, ['name:Ana S.']);
    expect(find.text('Perfil atualizado'), findsOneWidget);
  });
}
