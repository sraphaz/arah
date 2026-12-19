import '../../l10n/app_localizations.dart';

/// Situação vinda da API (ACTIVE, Pending, past_due…) em palavra para a tela.
/// Desconhecida: devolve como veio, sem travessão nem sublinhado.
String statusWord(AppLocalizations l10n, String? raw) {
  final key = (raw ?? '').replaceAll(RegExp(r'[_\s-]'), '').toUpperCase();
  return switch (key) {
    'ACTIVE' || 'APPROVED' => l10n.statusWordActive,
    'PENDING' || 'PENDINGAPPROVAL' => l10n.statusWordPending,
    'CANCELED' || 'CANCELLED' => l10n.statusWordCanceled,
    'EXPIRED' => l10n.statusWordExpired,
    'PAUSED' => l10n.statusWordPaused,
    'INACTIVE' || 'DISABLED' => l10n.statusWordInactive,
    'PASTDUE' => l10n.statusWordPastDue,
    'SUSPENDED' => l10n.statusWordSuspended,
    'CLOSED' => l10n.statusWordClosed,
    'OPEN' => l10n.statusWordOpen,
    _ => (raw ?? '').replaceAll('_', ' '),
  };
}
