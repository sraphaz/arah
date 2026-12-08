import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/widgets/arah_brand_header.dart';
import '../../../../core/widgets/arah_button.dart';
import '../../../../core/widgets/arah_glass_card.dart';
import '../../../../core/widgets/arah_scaffold.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/repositories/auth_repository.dart';

/// Abre pelo link do e-mail (`/confirm-email?token=…`), com ou sem sessão: confirma o e-mail na hora e
/// mostra o resultado. Link inválido ou vencido: orienta a pedir outro dentro do app.
class ConfirmEmailScreen extends ConsumerStatefulWidget {
  const ConfirmEmailScreen({super.key, this.token});

  final String? token;

  @override
  ConsumerState<ConfirmEmailScreen> createState() => _ConfirmEmailScreenState();
}

enum _ConfirmState { working, done, invalid }

class _ConfirmEmailScreenState extends ConsumerState<ConfirmEmailScreen> {
  var _state = _ConfirmState.working;

  @override
  void initState() {
    super.initState();
    _confirm();
  }

  Future<void> _confirm() async {
    final token = widget.token?.trim() ?? '';
    if (token.isEmpty) {
      setState(() => _state = _ConfirmState.invalid);
      return;
    }
    try {
      await ref.read(authRepositoryProvider).confirmEmail(token);
      if (mounted) setState(() => _state = _ConfirmState.done);
    } catch (_) {
      if (mounted) setState(() => _state = _ConfirmState.invalid);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final message = switch (_state) {
      _ConfirmState.working => l10n.emailConfirmWorking,
      _ConfirmState.done => l10n.emailConfirmDone,
      _ConfirmState.invalid => l10n.emailConfirmInvalid,
    };
    return ArahScaffold(
      showWatermark: false,
      body: SafeArea(
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.symmetric(horizontal: AppConstants.spacingLg),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 420),
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  ArahBrandHeader(subtitle: l10n.emailConfirmTitle),
                  const SizedBox(height: AppConstants.spacing2xl),
                  ArahGlassCard(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        if (_state == _ConfirmState.working)
                          const Padding(
                            padding: EdgeInsets.only(bottom: AppConstants.spacingMd),
                            child: Center(child: CircularProgressIndicator()),
                          ),
                        Text(
                          message,
                          key: const ValueKey('confirm-email-message'),
                          textAlign: TextAlign.center,
                          style: Theme.of(context).textTheme.bodyLarge,
                        ),
                        if (_state != _ConfirmState.working) ...[
                          const SizedBox(height: AppConstants.spacingLg),
                          ArahButton(
                            label: l10n.emailConfirmContinue,
                            onPressed: () => context.go('/'),
                            expand: true,
                          ),
                        ],
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
