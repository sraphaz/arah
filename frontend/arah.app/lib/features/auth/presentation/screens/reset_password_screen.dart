import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_brand_header.dart';
import '../../../../core/widgets/arah_button.dart';
import '../../../../core/widgets/arah_glass_card.dart';
import '../../../../core/widgets/arah_scaffold.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/repositories/auth_repository.dart';

/// Nova senha com o link do e-mail: aberto pelo link, o código e o e-mail já vêm preenchidos; senão, a
/// pessoa cola o código. O link vale uma vez e vence (configurável no servidor).
class ResetPasswordScreen extends ConsumerStatefulWidget {
  const ResetPasswordScreen({super.key, this.email, this.token});

  final String? email;
  final String? token;

  @override
  ConsumerState<ResetPasswordScreen> createState() => _ResetPasswordScreenState();
}

class _ResetPasswordScreenState extends ConsumerState<ResetPasswordScreen> {
  final _formKey = GlobalKey<FormState>();
  late final _emailController = TextEditingController(text: widget.email ?? '');
  late final _tokenController = TextEditingController(text: widget.token ?? '');
  final _passwordController = TextEditingController();
  final _confirmController = TextEditingController();
  bool _saving = false;
  bool _invalidLink = false;

  @override
  void dispose() {
    _emailController.dispose();
    _tokenController.dispose();
    _passwordController.dispose();
    _confirmController.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!(_formKey.currentState?.validate() ?? false)) return;
    final l10n = AppLocalizations.of(context)!;
    setState(() {
      _saving = true;
      _invalidLink = false;
    });
    try {
      await ref.read(authRepositoryProvider).resetPassword(
            email: _emailController.text,
            token: _tokenController.text,
            newPassword: _passwordController.text,
          );
    } catch (e) {
      if (!mounted) return;
      final invalid = e is ApiException && e.statusCode == 400 && (e.serverError ?? '').contains('link');
      setState(() {
        _saving = false;
        _invalidLink = invalid;
      });
      showErrorSnackBar(
        context,
        invalid ? l10n.resetPasswordInvalid : (e is ApiException ? e.userMessage : ApiException.genericMessage),
      );
      return;
    }
    if (!mounted) return;
    showSuccessSnackBar(context, l10n.resetPasswordDone);
    context.go('/login');
  }

  Future<void> _resend() async {
    final email = _emailController.text.trim();
    if (email.isEmpty) return;
    final l10n = AppLocalizations.of(context)!;
    try {
      await ref.read(authRepositoryProvider).forgotPassword(email);
      if (mounted) showSuccessSnackBar(context, l10n.forgotPasswordSent);
    } catch (e) {
      if (mounted) showErrorSnackBar(context, e is ApiException ? e.userMessage : ApiException.genericMessage);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    return ArahScaffold(
      showWatermark: false,
      body: SafeArea(
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.symmetric(horizontal: AppConstants.spacingLg),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 420),
              child: Form(
                key: _formKey,
                child: Column(
                  mainAxisAlignment: MainAxisAlignment.center,
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Align(
                      alignment: Alignment.centerLeft,
                      child: TextButton.icon(
                        onPressed: _saving ? null : () => context.go('/login'),
                        icon: const Icon(Icons.arrow_back, size: 20),
                        label: Text(l10n.back),
                      ),
                    ),
                    ArahBrandHeader(subtitle: l10n.resetPasswordSubtitle),
                    const SizedBox(height: AppConstants.spacing2xl),
                    ArahGlassCard(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          Text(l10n.resetPasswordTitle, style: Theme.of(context).textTheme.titleMedium),
                          const SizedBox(height: AppConstants.spacingLg),
                          TextFormField(
                            controller: _emailController,
                            keyboardType: TextInputType.emailAddress,
                            autocorrect: false,
                            decoration: InputDecoration(
                              labelText: l10n.email,
                              hintText: l10n.emailHint,
                              border: const OutlineInputBorder(),
                            ),
                            validator: (v) => (v == null || v.trim().isEmpty) ? l10n.informEmail : null,
                          ),
                          const SizedBox(height: AppConstants.spacingMd),
                          TextFormField(
                            controller: _tokenController,
                            autocorrect: false,
                            decoration: InputDecoration(
                              labelText: l10n.resetPasswordCode,
                              hintText: l10n.resetPasswordCodeHint,
                              border: const OutlineInputBorder(),
                            ),
                            validator: (v) => (v == null || v.trim().isEmpty) ? l10n.resetPasswordCodeHint : null,
                          ),
                          const SizedBox(height: AppConstants.spacingMd),
                          TextFormField(
                            controller: _passwordController,
                            obscureText: true,
                            decoration: InputDecoration(
                              labelText: l10n.resetPasswordNew,
                              hintText: l10n.passwordHint,
                              border: const OutlineInputBorder(),
                            ),
                            validator: (v) {
                              if (v == null || v.trim().isEmpty) return l10n.passwordHint;
                              if (v.length < 6) return l10n.passwordMinLength;
                              return null;
                            },
                          ),
                          const SizedBox(height: AppConstants.spacingMd),
                          TextFormField(
                            controller: _confirmController,
                            obscureText: true,
                            textInputAction: TextInputAction.done,
                            onFieldSubmitted: (_) => _save(),
                            decoration: InputDecoration(
                              labelText: l10n.confirmPassword,
                              hintText: l10n.confirmPasswordHint,
                              border: const OutlineInputBorder(),
                            ),
                            validator: (v) {
                              if (v == null || v.isEmpty) return l10n.confirmPasswordHint;
                              if (v != _passwordController.text) return l10n.passwordsDontMatch;
                              return null;
                            },
                          ),
                          const SizedBox(height: AppConstants.spacingLg),
                          ArahButton(
                            label: l10n.resetPasswordSave,
                            onPressed: _saving ? null : _save,
                            loading: _saving,
                            expand: true,
                          ),
                          if (_invalidLink) ...[
                            const SizedBox(height: AppConstants.spacingSm),
                            TextButton(onPressed: _resend, child: Text(l10n.resetPasswordResend)),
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
      ),
    );
  }
}
