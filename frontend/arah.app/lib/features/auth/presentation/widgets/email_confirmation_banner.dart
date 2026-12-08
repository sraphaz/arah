import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/network/email_confirmation_signal.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_material_symbol.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/repositories/auth_repository.dart';
import '../providers/auth_state_provider.dart';

/// Aviso no shell quando a API recusou uma ação por falta de e-mail confirmado (403 `email_not_confirmed`):
/// explica o motivo e oferece reenviar o link. Some ao fechar ou ao trocar de conta.
class EmailConfirmationBanner extends ConsumerStatefulWidget {
  const EmailConfirmationBanner({super.key});

  @override
  ConsumerState<EmailConfirmationBanner> createState() => _EmailConfirmationBannerState();
}

class _EmailConfirmationBannerState extends ConsumerState<EmailConfirmationBanner> {
  late int _seen = emailNotConfirmedSignal.value;
  bool _visible = false;
  bool _sending = false;

  @override
  void initState() {
    super.initState();
    emailNotConfirmedSignal.addListener(_onSignal);
  }

  @override
  void dispose() {
    emailNotConfirmedSignal.removeListener(_onSignal);
    super.dispose();
  }

  void _onSignal() {
    if (!mounted || emailNotConfirmedSignal.value == _seen) return;
    setState(() {
      _seen = emailNotConfirmedSignal.value;
      _visible = true;
    });
  }

  Future<void> _resend() async {
    final token = ref.read(authStateProvider).valueOrNull?.accessToken;
    if (token == null || token.isEmpty) return;
    final l10n = AppLocalizations.of(context)!;
    setState(() => _sending = true);
    try {
      await ref.read(authRepositoryProvider).resendEmailConfirmation(token);
      if (mounted) showSuccessSnackBar(context, l10n.emailConfirmResent);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorLoad);
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    // Outra conta (ou sem conta): o aviso não vale mais.
    ref.listen(authStateProvider, (previous, next) {
      if (previous?.valueOrNull?.accessToken != next.valueOrNull?.accessToken && _visible) {
        setState(() => _visible = false);
      }
    });
    if (!_visible) return const SizedBox.shrink();
    final l10n = AppLocalizations.of(context)!;
    final scheme = Theme.of(context).colorScheme;
    return Material(
      key: const ValueKey('email-confirmation-banner'),
      color: scheme.secondaryContainer,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
          AppConstants.spacingMd,
          AppConstants.spacingSm,
          AppConstants.spacingXs,
          AppConstants.spacingSm,
        ),
        child: Row(
          children: [
            ArahMaterialSymbol('mail', size: 20, color: scheme.onSecondaryContainer),
            const SizedBox(width: AppConstants.spacingSm),
            Expanded(
              child: Text(
                l10n.emailConfirmBanner,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(color: scheme.onSecondaryContainer),
              ),
            ),
            TextButton(
              onPressed: _sending ? null : _resend,
              child: Text(l10n.emailConfirmResend),
            ),
            IconButton(
              tooltip: l10n.close,
              onPressed: () => setState(() => _visible = false),
              icon: ArahMaterialSymbol('close', size: 18, color: scheme.onSecondaryContainer),
            ),
          ],
        ),
      ),
    );
  }
}
