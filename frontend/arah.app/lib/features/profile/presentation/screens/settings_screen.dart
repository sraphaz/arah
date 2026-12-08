import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/providers/app_locale_provider.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/providers/theme_mode_provider.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../auth/presentation/providers/auth_state_provider.dart';
import '../../../legal/presentation/widgets/account_data_actions.dart';
import '../../../safety/presentation/providers/safety_providers.dart';
import '../../../territories/presentation/widgets/territory_indicator_bar.dart';
import '../providers/me_profile_provider.dart';
import '../widgets/edit_profile_sheet.dart';
import '../widgets/interests_sheet.dart';
import '../widgets/preferences_sheet.dart';

/// Configurações (`SettingsScreen` do UI kit): grupos em card com linhas de
/// ícone, rótulo, detalhe e seta, e o botão de sair no fim.
class SettingsScreen extends ConsumerWidget {
  const SettingsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final themeMode = ref.watch(themeModeProvider);
    final territoryName = ref.watch(currentTerritoryNameProvider);
    final blockedCount = ref.watch(blockedUsersProvider).length;
    final locale = ref.watch(appLocaleProvider);
    final themeLabel = switch (themeMode) {
      ThemeMode.light => l10n.themeLight,
      ThemeMode.system => l10n.themeSystem,
      ThemeMode.dark => l10n.themeDark,
    };

    return ArahPage(
      title: l10n.settings,
      body: ListView(
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.xs, ArahSpace.page, ArahSpace.xxl),
        children: [
          ArahSettingsGroup(
            title: l10n.settingsAccount,
            children: [
              ArahSettingsRow(
                symbol: 'account_circle',
                label: l10n.editProfile,
                onTap: () => _editProfile(context, ref),
              ),
              ArahSettingsRow(
                symbol: 'landscape',
                label: l10n.myTerritory,
                detail: territoryName,
                onTap: () =>
                    TerritoryIndicatorBar.showTerritorySelectorSheet(context),
              ),
              ArahSettingsRow(
                symbol: 'interests',
                label: l10n.myInterests,
                onTap: () => showModalBottomSheet<void>(
                  context: context,
                  isScrollControlled: true,
                  useSafeArea: true,
                  builder: (_) => const InterestsSheet(),
                ),
              ),
              ArahSettingsRow(
                symbol: 'bookmark',
                label: l10n.saved,
                onTap: () => context.push('/saved'),
              ),
              ArahSettingsRow(
                symbol: 'account_balance_wallet',
                tone: ArahTone.water,
                label: l10n.receivingTitle,
                onTap: () => context.push('/receiving-account'),
              ),
            ],
          ),
          const SizedBox(height: 22),
          ArahSettingsGroup(
            title: l10n.settingsPreferences,
            children: [
              ArahSettingsRow(
                symbol: 'notifications',
                label: l10n.notificationPreferences,
                tone: ArahTone.event,
                onTap: () => showModalBottomSheet<void>(
                  context: context,
                  isScrollControlled: true,
                  useSafeArea: true,
                  builder: (_) => const PreferencesSheet(),
                ),
              ),
              ArahSettingsRow(
                symbol: 'palette',
                label: l10n.appearance,
                detail: themeLabel,
                tone: ArahTone.event,
                onTap: () => _pickTheme(context, ref, themeMode),
              ),
              ArahSettingsRow(
                symbol: 'language',
                label: l10n.appLanguage,
                detail: languageName(locale),
                tone: ArahTone.event,
                onTap: () => _pickLanguage(context, ref, locale),
              ),
            ],
          ),
          const SizedBox(height: 22),
          ArahSettingsGroup(
            title: l10n.settingsPrivacySafety,
            children: [
              ArahSettingsRow(
                symbol: 'block',
                label: l10n.blockedAccounts,
                detail: blockedCount == 0 ? null : '$blockedCount',
                tone: ArahTone.water,
                onTap: () => context.push('/settings/blocked'),
              ),
              ArahSettingsRow(
                symbol: 'group',
                label: l10n.connectionPrivacy,
                tone: ArahTone.water,
                onTap: () => context.push('/settings/connections-privacy'),
              ),
              ArahSettingsRow(
                symbol: 'ios_share',
                label: l10n.exportMyData,
                tone: ArahTone.water,
                onTap: () => exportMyData(context, ref),
              ),
              ArahSettingsRow(
                symbol: 'warning',
                label: l10n.deleteAccount,
                tone: ArahTone.danger,
                onTap: () => deleteMyAccount(context, ref),
              ),
            ],
          ),
          const SizedBox(height: 22),
          ArahSettingsGroup(
            title: l10n.settingsAbout,
            children: [
              ArahSettingsRow(
                symbol: 'article',
                label: l10n.termsOfUse,
                tone: ArahTone.neutral,
                onTap: () => context.push('/legal/terms'),
              ),
              ArahSettingsRow(
                symbol: 'shield',
                label: l10n.privacyPolicy,
                tone: ArahTone.neutral,
                onTap: () => context.push('/legal/privacy'),
              ),
            ],
          ),
          const SizedBox(height: 28),
          ArahButton(
            label: l10n.logoutAllDevices,
            symbol: 'logout',
            kind: ArahButtonKind.ghost,
            expand: true,
            onPressed: () => _logoutAllDevices(context, ref),
          ),
          const SizedBox(height: 10),
          ArahButton(
            label: l10n.logout,
            symbol: 'logout',
            kind: ArahButtonKind.dark,
            expand: true,
            onPressed: () async {
              await ref.read(authStateProvider.notifier).logout();
              if (context.mounted) context.go('/login');
            },
          ),
        ],
      ),
    );
  }

  Future<void> _logoutAllDevices(BuildContext context, WidgetRef ref) async {
    final l10n = AppLocalizations.of(context)!;
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.logoutAllDevices),
        content: Text(l10n.logoutAllDevicesBody),
        actions: [
          TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: Text(l10n.cancel)),
          TextButton(onPressed: () => Navigator.of(ctx).pop(true), child: Text(l10n.logoutAllDevices)),
        ],
      ),
    );
    if (confirmed != true || !context.mounted) return;
    try {
      await ref.read(authStateProvider.notifier).logoutAllDevices();
    } catch (e) {
      if (context.mounted) showErrorSnackBar(context, l10n.errorLoad);
      return;
    }
    if (context.mounted) context.go('/login');
  }

  /// Nome do idioma nele mesmo ("Português", "English").
  static String languageName(Locale locale) => switch (locale.languageCode) {
        'en' => 'English',
        _ => 'Português',
      };

  Future<void> _editProfile(BuildContext context, WidgetRef ref) async {
    final l10n = AppLocalizations.of(context)!;
    try {
      final profile = await ref.read(meProfileProvider.future);
      if (context.mounted) await showEditProfileSheet(context, profile);
    } catch (_) {
      if (context.mounted) showErrorSnackBar(context, l10n.errorLoad);
    }
  }

  void _pickLanguage(BuildContext context, WidgetRef ref, Locale current) {
    showModalBottomSheet<void>(
      context: context,
      builder: (ctx) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(
              ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.lg),
          child: ArahSegmented<String>(
            value: current.languageCode,
            onChanged: (code) {
              ref
                  .read(appLocaleProvider.notifier)
                  .setLocale(Locale(code));
              Navigator.of(ctx).pop();
            },
            options: [
              for (final locale in appLocales)
                (
                  locale.languageCode,
                  languageName(locale),
                  'language',
                  ArahTone.canopy,
                ),
            ],
          ),
        ),
      ),
    );
  }

  void _pickTheme(BuildContext context, WidgetRef ref, ThemeMode current) {
    final l10n = AppLocalizations.of(context)!;
    showModalBottomSheet<void>(
      context: context,
      builder: (ctx) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(
              ArahSpace.page, ArahSpace.lg, ArahSpace.page, ArahSpace.lg),
          child: ArahSegmented<ThemeMode>(
            value: current,
            onChanged: (mode) {
              ref.read(themeModeProvider.notifier).setThemeMode(mode);
              Navigator.of(ctx).pop();
            },
            options: [
              (ThemeMode.dark, l10n.themeDark, 'dark_mode', ArahTone.canopy),
              (ThemeMode.light, l10n.themeLight, 'circle', ArahTone.canopy),
              (ThemeMode.system, l10n.themeSystem, 'settings', ArahTone.canopy),
            ],
          ),
        ),
      ),
    );
  }
}
