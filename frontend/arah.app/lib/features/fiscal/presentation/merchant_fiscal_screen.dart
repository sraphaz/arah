import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/merchant_fiscal.dart';
import 'merchant_fiscal_providers.dart';

/// Regimes que valem para cada documento: CPF vende como pessoa física; MEI e empresas têm CNPJ.
const _cpfRegimes = ['PessoaFisica'];
const _cnpjRegimes = ['Mei', 'SimplesNacional', 'LucroPresumido', 'LucroReal'];

String merchantRegimeLabel(AppLocalizations l10n, String regime) => switch (regime) {
      'PessoaFisica' => l10n.fiscalRegimePessoaFisica,
      'Mei' => l10n.fiscalRegimeMei,
      'SimplesNacional' => l10n.fiscalRegimeSimples,
      'LucroPresumido' => l10n.fiscalRegimePresumido,
      'LucroReal' => l10n.fiscalRegimeReal,
      _ => regime,
    };

/// Situação do cadastro em uma linha (usada também em Minha loja).
String merchantFiscalStatusLabel(AppLocalizations l10n, MerchantFiscalStatus status) {
  final p = status.profile;
  if (p == null) return l10n.fiscalStatusMissing;
  if (p.isApproved) return l10n.fiscalStatusApproved;
  if (p.isRejected) return l10n.fiscalStatusRejected;
  return l10n.fiscalStatusPending;
}

/// Cadastro fiscal da loja (FASE62.a): CPF ou CNPJ, nome ou razão social, regime e município. Com o
/// pacote fiscal ativo no território, a loja só vende depois da conferência.
class MerchantFiscalScreen extends ConsumerStatefulWidget {
  const MerchantFiscalScreen({super.key, required this.storeId});

  final String storeId;

  @override
  ConsumerState<MerchantFiscalScreen> createState() => _MerchantFiscalScreenState();
}

class _MerchantFiscalScreenState extends ConsumerState<MerchantFiscalScreen> {
  String get storeId => widget.storeId;

  @override
  void initState() {
    super.initState();
    // Minha loja pode estar com a situação antiga em cache (ex.: a conferência terminou depois):
    // ao abrir a tela, sempre busca de novo, para o motivo de uma recusa aparecer.
    Future.microtask(() {
      if (mounted) ref.invalidate(merchantFiscalProvider(storeId));
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(merchantFiscalProvider(storeId));
    return async.when(
      loading: () => ArahPage(title: l10n.fiscalTitle, body: const Center(child: CircularProgressIndicator())),
      error: (e, _) => ArahPage(
        title: l10n.fiscalTitle,
        body: ArahPageMessage(
          child: ArahErrorState(
            message: e is ApiException ? e.userMessage : l10n.errorLoad,
            retryLabel: l10n.tryAgain,
            onRetry: () => ref.invalidate(merchantFiscalProvider(storeId)),
          ),
        ),
      ),
      data: (status) => _FiscalForm(
        key: ValueKey('${status.profile?.kycStatus}-${status.profile?.revision}'),
        storeId: storeId,
        status: status,
        onRefresh: () => ref.refresh(merchantFiscalProvider(storeId).future),
      ),
    );
  }
}

class _FiscalForm extends ConsumerStatefulWidget {
  const _FiscalForm({super.key, required this.storeId, required this.status, required this.onRefresh});

  final String storeId;
  final MerchantFiscalStatus status;
  final Future<void> Function() onRefresh;

  @override
  ConsumerState<_FiscalForm> createState() => _FiscalFormState();
}

class _FiscalFormState extends ConsumerState<_FiscalForm> {
  late String _type = widget.status.profile?.taxIdType ?? 'Cpf';
  late String _regime = widget.status.profile?.taxRegime ?? 'PessoaFisica';
  late final _taxId = TextEditingController(text: widget.status.profile?.taxId ?? '');
  late final _name = TextEditingController(text: widget.status.profile?.legalName ?? '');
  late final _ibge = TextEditingController(
    text: widget.status.profile?.municipalityIbge ?? widget.status.defaultMunicipalityIbge ?? '',
  );
  late final _cnae = TextEditingController(text: widget.status.profile?.cnae ?? '');
  bool _sending = false;

  @override
  void dispose() {
    for (final c in [_taxId, _name, _ibge, _cnae]) {
      c.dispose();
    }
    super.dispose();
  }

  void _setType(String type) {
    setState(() {
      _type = type;
      final allowed = type == 'Cpf' ? _cpfRegimes : _cnpjRegimes;
      if (!allowed.contains(_regime)) _regime = allowed.first;
    });
  }

  /// Primeiro problema do formulário (null: pode enviar).
  String? _problem(AppLocalizations l10n) {
    final digits = BrazilianDocument.digits(_taxId.text);
    final valid = _type == 'Cpf' ? BrazilianDocument.isValidCpf(digits) : BrazilianDocument.isValidCnpj(digits);
    if (!valid) return _type == 'Cpf' ? l10n.fiscalInvalidCpf : l10n.fiscalInvalidCnpj;
    if (_name.text.trim().length < 2) return l10n.fiscalInvalidName;
    if (BrazilianDocument.digits(_ibge.text).length != 7) return l10n.fiscalInvalidIbge;
    final cnae = BrazilianDocument.digits(_cnae.text);
    if (cnae.isNotEmpty && cnae.length != 7) return l10n.fiscalInvalidCnae;
    return null;
  }

  Future<void> _submit() async {
    final l10n = AppLocalizations.of(context)!;
    final problem = _problem(l10n);
    if (problem != null) {
      showErrorSnackBar(context, problem);
      return;
    }
    setState(() => _sending = true);
    // Pega o container antes de esperar: se a pessoa sair da tela no meio, ainda dá para atualizar a situação.
    final container = ProviderScope.containerOf(context, listen: false);
    final storeId = widget.storeId;
    try {
      await container.read(merchantFiscalRepositoryProvider).submit(
            storeId,
            taxIdType: _type,
            taxId: _taxId.text,
            legalName: _name.text,
            municipalityIbge: _ibge.text,
            taxRegime: _regime,
            cnae: _cnae.text,
          );
      container.invalidate(merchantFiscalProvider(storeId));
      if (!mounted) return;
      showSuccessSnackBar(context, l10n.fiscalSent);
      if (context.canPop()) {
        context.pop();
      } else {
        setState(() => _sending = false);
      }
    } catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorSave);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final status = widget.status;
    final profile = status.profile;
    final regimes = _type == 'Cpf' ? _cpfRegimes : _cnpjRegimes;
    final (noticeSymbol, noticeTone, noticeText) = switch (profile) {
      null => ('storefront', ArahTone.event, status.required ? l10n.fiscalLeadRequired : l10n.fiscalLeadOptional),
      MerchantFiscalProfile(isApproved: true) => ('verified', ArahTone.canopy, l10n.fiscalApprovedBody),
      MerchantFiscalProfile(isRejected: true) => ('warning', ArahTone.alert, l10n.fiscalRejectedBody(profile.reviewNote ?? '')),
      _ => ('schedule', ArahTone.water, l10n.fiscalPendingBody),
    };

    return ArahPage(
      title: l10n.fiscalTitle,
      body: ArahPageList(
        gap: ArahSpace.md,
        onRefresh: widget.onRefresh,
        children: [
          ArahNotice(symbol: noticeSymbol, tone: noticeTone, child: Text(noticeText, style: context.type.bodySm)),
          ArahEyebrow(l10n.fiscalDocument),
          Wrap(
            spacing: ArahSpace.sm,
            children: [
              ArahChip(label: 'CPF', active: _type == 'Cpf', onTap: _sending ? null : () => _setType('Cpf')),
              ArahChip(label: 'CNPJ', active: _type == 'Cnpj', onTap: _sending ? null : () => _setType('Cnpj')),
            ],
          ),
          TextField(
            controller: _taxId,
            enabled: !_sending,
            keyboardType: TextInputType.number,
            inputFormatters: [FilteringTextInputFormatter.allow(RegExp(r'[0-9./-]'))],
            decoration: InputDecoration(labelText: _type == 'Cpf' ? l10n.fiscalCpf : l10n.fiscalCnpj),
          ),
          TextField(
            controller: _name,
            enabled: !_sending,
            maxLength: 150,
            textCapitalization: TextCapitalization.words,
            decoration: InputDecoration(labelText: _type == 'Cpf' ? l10n.fiscalFullName : l10n.fiscalLegalName),
          ),
          DropdownButtonFormField<String>(
            value: _regime,
            decoration: InputDecoration(labelText: l10n.fiscalRegime),
            items: [
              for (final r in regimes) DropdownMenuItem(value: r, child: Text(merchantRegimeLabel(l10n, r))),
            ],
            onChanged: _sending ? null : (v) => setState(() => _regime = v ?? _regime),
          ),
          ArahEyebrow(l10n.fiscalWhere),
          TextField(
            controller: _ibge,
            enabled: !_sending,
            keyboardType: TextInputType.number,
            inputFormatters: [FilteringTextInputFormatter.digitsOnly, LengthLimitingTextInputFormatter(7)],
            decoration: InputDecoration(labelText: l10n.fiscalIbge, helperText: l10n.fiscalIbgeHint),
          ),
          TextField(
            controller: _cnae,
            enabled: !_sending,
            keyboardType: TextInputType.number,
            inputFormatters: [FilteringTextInputFormatter.allow(RegExp(r'[0-9./-]'))],
            decoration: InputDecoration(labelText: l10n.fiscalCnae, helperText: l10n.fiscalCnaeHint),
          ),
          Text(l10n.fiscalPrivacy, style: context.type.caption),
          ArahButton(
            label: profile == null ? l10n.fiscalSend : l10n.fiscalResend,
            expand: true,
            loading: _sending,
            onPressed: _sending ? null : _submit,
          ),
        ],
      ),
    );
  }
}
