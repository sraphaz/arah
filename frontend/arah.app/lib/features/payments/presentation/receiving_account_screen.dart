import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers/app_providers.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../data/receiving_account.dart';

final receivingAccountRepositoryProvider = Provider<ReceivingAccountRepository>(
  (ref) => ReceivingAccountRepository(client: ref.watch(bffClientProvider)),
);

/// A minha conta de recebimento (null: ainda não cadastrei).
final receivingAccountProvider = FutureProvider.autoDispose<ReceivingAccount?>(
  (ref) => ref.watch(receivingAccountRepositoryProvider).get(),
);

/// "Receber pelo Arah": quem vende, hospeda ou organiza diz para onde vai o dinheiro.
class ReceivingAccountScreen extends ConsumerWidget {
  const ReceivingAccountScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final async = ref.watch(receivingAccountProvider);
    final body = async.when(
      loading: () => const Center(child: CircularProgressIndicator()),
      error: (e, _) => ArahPageMessage(
        child: ArahErrorState(
          message: e is ApiException ? e.userMessage : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: () => ref.invalidate(receivingAccountProvider),
        ),
      ),
      data: (account) => _ReceivingForm(account: account),
    );
    return ArahPage(title: l10n.receivingTitle, body: body);
  }
}

class _ReceivingForm extends ConsumerStatefulWidget {
  const _ReceivingForm({required this.account});

  final ReceivingAccount? account;

  @override
  ConsumerState<_ReceivingForm> createState() => _ReceivingFormState();
}

class _ReceivingFormState extends ConsumerState<_ReceivingForm> {
  late final _holder = TextEditingController(text: widget.account?.holderName);
  final _document = TextEditingController();
  late final _pixKey = TextEditingController(text: widget.account?.pixKey);
  late ReceivingDocumentType _documentType = widget.account?.documentType ?? ReceivingDocumentType.cpf;
  late PixKeyType _pixType = widget.account?.pixKeyType ?? PixKeyType.cpf;
  late ReceivingAccount? _account = widget.account;
  bool _saving = false;

  @override
  void dispose() {
    for (final c in [_holder, _document, _pixKey]) {
      c.dispose();
    }
    super.dispose();
  }

  String? _problem(AppLocalizations l10n) {
    if (_holder.text.trim().length < 3) return l10n.receivingInvalidName;
    final cpf = _documentType == ReceivingDocumentType.cpf;
    if (cpf ? !isValidCpf(_document.text) : !isValidCnpj(_document.text)) {
      return cpf ? l10n.receivingInvalidCpf : l10n.receivingInvalidCnpj;
    }
    // Chave igual ao documento: pode deixar em branco que usamos o documento.
    final key = _usesDocumentAsKey && _pixKey.text.trim().isEmpty ? _document.text : _pixKey.text;
    if (!isValidPixKey(_pixType, key)) return l10n.receivingInvalidPix;
    return null;
  }

  bool get _usesDocumentAsKey =>
      (_pixType == PixKeyType.cpf && _documentType == ReceivingDocumentType.cpf) ||
      (_pixType == PixKeyType.cnpj && _documentType == ReceivingDocumentType.cnpj);

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context)!;
    final problem = _problem(l10n);
    if (problem != null) {
      showErrorSnackBar(context, problem);
      return;
    }
    setState(() => _saving = true);
    try {
      final saved = await ref.read(receivingAccountRepositoryProvider).save(
            holderName: _holder.text,
            documentType: _documentType,
            document: onlyDigits(_document.text),
            pixKeyType: _pixType,
            pixKey: _usesDocumentAsKey && _pixKey.text.trim().isEmpty ? onlyDigits(_document.text) : _pixKey.text,
          );
      if (!mounted) return;
      setState(() {
        _account = saved;
        _saving = false;
        _document.clear();
        _pixKey.text = saved.pixKey;
      });
      showSuccessSnackBar(context, l10n.receivingSaved);
    } catch (e) {
      if (!mounted) return;
      setState(() => _saving = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.errorLoad);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final account = _account;
    final cpf = _documentType == ReceivingDocumentType.cpf;
    return ArahPageList(
      gap: ArahSpace.md,
      children: [
        Text(l10n.receivingLead, style: context.type.bodySm.copyWith(color: context.appColors.onSurfaceVariant)),
        if (account != null) _StatusCard(account: account),
        TextField(
          controller: _holder,
          enabled: !_saving,
          maxLength: 120,
          textCapitalization: TextCapitalization.words,
          decoration: InputDecoration(labelText: l10n.receivingHolderLabel),
        ),
        ArahSegmented<ReceivingDocumentType>(
          options: [
            (ReceivingDocumentType.cpf, l10n.receivingPerson, 'person', ArahTone.canopy),
            (ReceivingDocumentType.cnpj, l10n.receivingCompany, 'storefront', ArahTone.water),
          ],
          value: _documentType,
          onChanged: (v) {
            if (_saving) return;
            setState(() {
              _documentType = v;
              // A chave segue o documento quando era o próprio documento.
              if (_pixType == PixKeyType.cpf || _pixType == PixKeyType.cnpj) {
                _pixType = v == ReceivingDocumentType.cpf ? PixKeyType.cpf : PixKeyType.cnpj;
              }
            });
          },
        ),
        TextField(
          controller: _document,
          enabled: !_saving,
          keyboardType: TextInputType.number,
          decoration: InputDecoration(
            labelText: cpf ? l10n.receivingCpfLabel : l10n.receivingCnpjLabel,
            hintText: account?.documentMasked,
            helperText: account == null ? null : l10n.receivingDocumentHint,
          ),
        ),
        Text(l10n.receivingPixTypeLabel, style: context.type.label),
        Wrap(
          spacing: ArahSpace.xs,
          runSpacing: ArahSpace.xs,
          children: [
            for (final (type, label) in [
              (PixKeyType.cpf, l10n.receivingCpfLabel),
              (PixKeyType.cnpj, l10n.receivingCnpjLabel),
              (PixKeyType.email, l10n.receivingPixEmail),
              (PixKeyType.phone, l10n.receivingPixPhone),
              (PixKeyType.random, l10n.receivingPixRandom),
            ])
              ChoiceChip(
                label: Text(label),
                selected: _pixType == type,
                onSelected: _saving ? null : (_) => setState(() => _pixType = type),
              ),
          ],
        ),
        TextField(
          controller: _pixKey,
          enabled: !_saving,
          keyboardType: switch (_pixType) {
            PixKeyType.email => TextInputType.emailAddress,
            PixKeyType.phone => TextInputType.phone,
            PixKeyType.cpf || PixKeyType.cnpj => TextInputType.number,
            PixKeyType.random => TextInputType.text,
          },
          decoration: InputDecoration(
            labelText: l10n.receivingPixKeyLabel,
            helperText: _usesDocumentAsKey
                ? l10n.receivingPixFromDocument(cpf ? l10n.receivingCpfLabel : l10n.receivingCnpjLabel)
                : null,
          ),
        ),
        Row(
          children: [
            ArahMaterialSymbol('lock', size: 16, color: context.appColors.onSurfaceVariant),
            const SizedBox(width: ArahSpace.xs),
            Expanded(child: Text(l10n.receivingPrivacy, style: context.type.caption)),
          ],
        ),
        ArahButton(
          label: l10n.receivingSave,
          symbol: 'check',
          expand: true,
          loading: _saving,
          onPressed: _saving ? null : _save,
        ),
      ],
    );
  }
}

class _StatusCard extends StatelessWidget {
  const _StatusCard({required this.account});

  final ReceivingAccount account;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final (title, body, tone, symbol) = account.canReceive
        ? (l10n.receivingStatusActive, '${account.holderName} · ${account.documentMasked}', ArahTone.canopy, 'verified')
        : account.isRejected
            ? (l10n.receivingStatusRejected, account.statusReason ?? l10n.receivingStatusRejectedBody, ArahTone.danger, 'warning')
            : (l10n.receivingStatusPending, l10n.receivingStatusPendingBody, ArahTone.alert, 'schedule');
    return ArahCard(
      glow: account.canReceive,
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          ArahIconTile(symbol: symbol, tone: tone),
          const SizedBox(width: ArahSpace.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(title, style: context.type.cardTitle),
                const SizedBox(height: ArahSpace.xxs),
                Text(body, style: context.type.bodySm),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
