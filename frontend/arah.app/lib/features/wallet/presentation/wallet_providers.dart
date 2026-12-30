import 'dart:math';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/api_exception.dart';
import '../../../core/providers/app_providers.dart';
import '../../../core/providers/paged_list.dart';
import '../data/community_fund.dart';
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

final communityFundRepositoryProvider = Provider<CommunityFundRepository>(
  (ref) => CommunityFundRepository(client: ref.watch(bffClientProvider)),
);

/// Quanto há na caixa comum e se posso usar.
final communityFundProvider = FutureProvider.autoDispose.family<CommunityFund, String>(
  (ref, territoryId) => ref.watch(communityFundRepositoryProvider).get(territoryId),
);

/// O que entrou na caixa comum e o que saiu dela, em páginas.
final fundEntriesProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<FundEntry>, PagedListState<FundEntry>, String>((ref, territoryId) {
  final repo = ref.watch(communityFundRepositoryProvider);
  return PagedListNotifier<FundEntry>((page) async {
    final result = await repo.entries(territoryId, page: page);
    return (items: result.items, hasMore: result.hasMore);
  }, (e) => e.id);
});

/// Ajustes da moeda do território (a tela da curadoria).
final walletSettingsProvider = FutureProvider.autoDispose.family<WalletSettings, String>(
  (ref, territoryId) => ref.watch(walletRepositoryProvider).settings(territoryId),
);

/// O que mudou nas regras da moeda, em páginas.
final rulesHistoryProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<CurrencyRulesRevision>, PagedListState<CurrencyRulesRevision>, String>((ref, territoryId) {
  final repo = ref.watch(walletRepositoryProvider);
  return PagedListNotifier<CurrencyRulesRevision>((page) async {
    final result = await repo.rulesHistory(territoryId, page: page);
    return (items: result.items, hasMore: result.hasMore);
  }, (r) => r.id);
});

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

/// A resposta não chegou (rede ou servidor): pode ter sido lançado ou não. Só vale repetir o mesmo pedido,
/// com a mesma chave; com outro valor, a API devolveria o primeiro como se fosse o novo.
bool isWalletWriteUnconfirmed(Object error) {
  final status = error is ApiException ? error.statusCode : null;
  return status == null || status < 400 || status >= 500;
}

/// Envios, créditos e caixa comum; atualizam saldo, movimentações e as listas públicas.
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

  Future<void> contributeToFund({required String territoryId, required int amount, required String idempotencyKey}) async {
    try {
      await _ref.read(communityFundRepositoryProvider).contribute(territoryId: territoryId, amount: amount, idempotencyKey: idempotencyKey);
    } finally {
      // Mesmo com erro: a resposta pode ter se perdido depois de lançar.
      _refreshFund(territoryId);
    }
  }

  Future<void> allocateFund({
    required String territoryId,
    required String toUserId,
    required int amount,
    required String purpose,
    required String idempotencyKey,
  }) async {
    try {
      await _ref.read(communityFundRepositoryProvider).allocate(
            territoryId: territoryId,
            toUserId: toUserId,
            amount: amount,
            purpose: purpose,
            idempotencyKey: idempotencyKey,
          );
    } finally {
      _refreshFund(territoryId);
    }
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
    _ref.invalidate(rulesHistoryProvider(territoryId));
    _ref.invalidate(walletSummaryProvider(territoryId));
    return settings;
  }

  void _refreshFund(String territoryId) {
    _refresh(territoryId);
    _ref.invalidate(communityFundProvider(territoryId));
    _ref.invalidate(fundEntriesProvider(territoryId));
  }

  void _refresh(String territoryId) {
    _ref.invalidate(walletSummaryProvider(territoryId));
    _ref.invalidate(walletEntriesProvider(territoryId));
  }
}

final walletActionsProvider = Provider<WalletActions>((ref) => WalletActions(ref));
