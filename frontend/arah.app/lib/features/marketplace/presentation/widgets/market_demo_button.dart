import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/network/bff_client.dart';
import '../../../../core/providers/app_providers.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../providers/marketplace_provider.dart';

/// Dados de demonstração do Mercado (lojas, produtos, evento e votação fictícios). Só a administração.
class MarketDemoRepository {
  MarketDemoRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  Future<bool> canRun(String territoryId) async {
    final response = await _client.get('territories', '${Uri.encodeComponent(territoryId)}/market-demo');
    final data = response.data;
    return data is Map<String, dynamic> && data['canRun'] == true;
  }

  /// Devolve (criou algo?, lojas criadas).
  Future<(bool, int)> run(String territoryId) async {
    final response = await _client.post('territories', '${Uri.encodeComponent(territoryId)}/market-demo');
    final data = response.data;
    if (data is! Map<String, dynamic>) return (false, 0);
    final stores = data['stores'];
    return (data['status']?.toString() == 'Done', stores is num ? stores.toInt() : 0);
  }
}

final marketDemoRepositoryProvider = Provider<MarketDemoRepository>(
  (ref) => MarketDemoRepository(client: ref.watch(bffClientProvider)),
);

final marketDemoCanRunProvider = FutureProvider.autoDispose.family<bool, String>((ref, territoryId) async {
  try {
    return await ref.watch(marketDemoRepositoryProvider).canRun(territoryId);
  } catch (_) {
    return false;
  }
});

class MarketDemoButton extends ConsumerStatefulWidget {
  const MarketDemoButton({super.key, required this.territoryId});

  final String territoryId;

  @override
  ConsumerState<MarketDemoButton> createState() => _MarketDemoButtonState();
}

class _MarketDemoButtonState extends ConsumerState<MarketDemoButton> {
  bool _running = false;

  Future<void> _run() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _running = true);
    try {
      final (created, stores) = await ref.read(marketDemoRepositoryProvider).run(widget.territoryId);
      if (!mounted) return;
      setState(() => _running = false);
      showSuccessSnackBar(context, created ? l10n.marketDemoCreated('$stores') : l10n.marketDemoAlready);
      await ref.read(marketplaceProvider.notifier).search('');
    } catch (e) {
      if (!mounted) return;
      setState(() => _running = false);
      showErrorSnackBar(context, e is ApiException ? e.userMessage : l10n.marketDemoError);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final canRun = ref.watch(marketDemoCanRunProvider(widget.territoryId)).valueOrNull ?? false;
    if (!canRun) return const SizedBox.shrink();
    return Padding(
      padding: const EdgeInsets.fromLTRB(ArahSpace.page, 0, ArahSpace.page, ArahSpace.lg),
      child: ArahButton(
        label: l10n.marketDemoCreate,
        symbol: 'storefront',
        kind: ArahButtonKind.ghost,
        expand: true,
        loading: _running,
        onPressed: _running ? null : _run,
      ),
    );
  }
}
