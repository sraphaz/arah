import 'dart:math';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../../../core/providers/paged_list.dart';
import '../data/wallet.dart';

final walletRepositoryProvider = Provider<WalletRepository>(
  (ref) => WalletRepository(client: ref.watch(bffClientProvider)),
);

/// Minha carteira no território.
final walletSummaryProvider = FutureProvider.autoDispose.family<WalletSummary, String>(
  (ref, territoryId) => ref.watch(walletRepositoryProvider).summary(territoryId),
);

/// Minhas movimentações, em páginas ("Carregar mais").
final walletEntriesProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<WalletEntry>, PagedListState<WalletEntry>, String>((ref, territoryId) {
  final repo = ref.watch(walletRepositoryProvider);
  return PagedListNotifier<WalletEntry>((page) async {
    final result = await repo.entries(territoryId, page: page);
    return (items: result.items, hasMore: result.hasMore);
  }, (e) => e.id);
});

/// Créditos comunitários do território (lista pública), em páginas.
final walletCreditsProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<WalletCredit>, PagedListState<WalletCredit>, String>((ref, territoryId) {
  final repo = ref.watch(walletRepositoryProvider);
  return PagedListNotifier<WalletCredit>((page) async {
    final result = await repo.credits(territoryId, page: page);
    return (items: result.items, hasMore: result.hasMore);
  }, (c) => c.id);
});

/// Ajustes da moeda do território (a tela da curadoria).
final walletSettingsProvider = FutureProvider.autoDispose.family<WalletSettings, String>(
  (ref, territoryId) => ref.watch(walletRepositoryProvider).settings(territoryId),
);

typedef RecipientQuery = ({String territoryId, String query});

/// Membros do território pelo nome, para escolher para quem enviar.
final walletRecipientsProvider = FutureProvider.autoDispose.family<List<WalletRecipient>, RecipientQuery>(
  (ref, key) => ref.watch(walletRepositoryProvider).recipients(key.territoryId, query: key.query),
);

/// Chave de um envio ou crédito: a mesma em novas tentativas, para não lançar duas vezes.
String newWalletKey() {
  final random = Random.secure();
  return List.generate(16, (_) => random.nextInt(256).toRadixString(16).padLeft(2, '0')).join();
}

/// Envios e créditos; atualizam saldo, movimentações e a lista pública.
class WalletActions {
  WalletActions(this._ref);

  final Ref _ref;

  WalletRepository get _repo => _ref.read(walletRepositoryProvider);

  Future<WalletEntry> transfer({
    required String territoryId,
    required String toUserId,
    required int amount,
    String? note,
    required String idempotencyKey,
  }) async {
    final entry = await _repo.transfer(
      territoryId: territoryId,
      toUserId: toUserId,
      amount: amount,
      note: note,
      idempotencyKey: idempotencyKey,
    );
    _refresh(territoryId);
    return entry;
  }

  Future<WalletCredit> credit({
    required String territoryId,
    required String toUserId,
    required int amount,
    required String reason,
    required String idempotencyKey,
  }) async {
    final credit = await _repo.credit(
      territoryId: territoryId,
      toUserId: toUserId,
      amount: amount,
      reason: reason,
      idempotencyKey: idempotencyKey,
    );
    _refresh(territoryId);
    _ref.invalidate(walletCreditsProvider(territoryId));
    return credit;
  }

  Future<WalletSettings> updateSettings({
    required String territoryId,
    required String currencyName,
    required String currencySymbol,
    required int monthlyCreditCap,
    required int maxTransfer,
    required int maxCredit,
    required List<int> transferPresets,
    required List<int> creditPresets,
  }) async {
    final settings = await _repo.updateSettings(
      territoryId: territoryId,
      currencyName: currencyName,
      currencySymbol: currencySymbol,
      monthlyCreditCap: monthlyCreditCap,
      maxTransfer: maxTransfer,
      maxCredit: maxCredit,
      transferPresets: transferPresets,
      creditPresets: creditPresets,
    );
    _ref.invalidate(walletSettingsProvider(territoryId));
    _ref.invalidate(walletSummaryProvider(territoryId));
    return settings;
  }

  void _refresh(String territoryId) {
    _ref.invalidate(walletSummaryProvider(territoryId));
    _ref.invalidate(walletEntriesProvider(territoryId));
  }
}

final walletActionsProvider = Provider<WalletActions>((ref) => WalletActions(ref));
