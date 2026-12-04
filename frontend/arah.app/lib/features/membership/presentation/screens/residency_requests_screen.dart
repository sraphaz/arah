import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/utils/relative_time.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../profile/presentation/person_route.dart';
import '../../../territories/presentation/providers/territories_list_provider.dart';
import '../../data/repositories/residency_requests_repository.dart';
import '../../data/models/residency_request.dart';
import '../providers/residency_requests_provider.dart';

/// Pedidos para morar que chegaram para mim: quem pede, a mensagem e
/// aprovar (vira moradora) ou recusar.
class ResidencyRequestsScreen extends ConsumerWidget {
  const ResidencyRequestsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final state = ref.watch(residencyRequestsProvider);
    final notifier = ref.read(residencyRequestsProvider.notifier);

    final Widget body;
    if (state.isLoading && state.items.isEmpty) {
      body = const Center(child: CircularProgressIndicator());
    } else if (state.error != null && state.items.isEmpty) {
      body = ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahErrorState(
          message: state.error is ApiException
              ? (state.error as ApiException).userMessage
              : l10n.errorLoad,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      );
    } else if (state.items.isEmpty) {
      body = ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahEmptyState(
          symbol: 'how_to_reg',
          title: l10n.residencyRequestsEmpty,
          description: l10n.residencyRequestsEmptyHint,
        ),
      );
    } else {
      body = ArahPageList(
        onRefresh: notifier.refresh,
        gap: ArahSpace.md,
        children: [
          Text(l10n.residencyRequestsLead, style: context.type.bodySm),
          for (final request in state.items)
            _RequestCard(
              request: request,
              busy: state.busyIds.contains(request.id),
            ),
        ],
      );
    }

    return ArahPage(title: l10n.residencyRequestsTitle, body: body);
  }
}

class _RequestCard extends ConsumerWidget {
  const _RequestCard({required this.request, required this.busy});

  final ResidencyRequest request;
  final bool busy;

  Future<void> _decide(BuildContext context, WidgetRef ref, {required bool approve}) async {
    final l10n = AppLocalizations.of(context)!;
    final name = request.requesterName.isEmpty ? l10n.someone : request.requesterName;
    if (!approve) {
      final confirmed = await showDialog<bool>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: Text(l10n.residencyRequestRejectTitle(name)),
          content: Text(l10n.residencyRequestRejectBody),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
            TextButton(onPressed: () => Navigator.pop(ctx, true), child: Text(l10n.residencyRequestReject)),
          ],
        ),
      );
      if (confirmed != true || !context.mounted) return;
    }
    try {
      await ref.read(residencyRequestsProvider.notifier).decide(request, approve: approve);
      if (context.mounted) {
        showSuccessSnackBar(
          context,
          approve ? l10n.residencyRequestApproved(name) : l10n.residencyRequestRejected(name),
        );
      }
    } on AlreadyDecidedException {
      if (context.mounted) showErrorSnackBar(context, l10n.residencyRequestAlreadyDecided);
    } catch (e) {
      if (context.mounted) {
        showErrorSnackBar(
          context,
          e is ApiException && e.statusCode == 403
              ? l10n.residencyRequestForbidden
              : (e is ApiException ? e.userMessage : l10n.residencyRequestError),
        );
      }
    }
  }

  /// Mostra o comprovante privado (baixado na hora, não fica salvo).
  Future<void> _showProof(BuildContext context, WidgetRef ref) async {
    final l10n = AppLocalizations.of(context)!;
    List<int> bytes;
    try {
      bytes = await ref.read(residencyRequestsRepositoryProvider).downloadProof(
            territoryId: request.territoryId,
            evidenceId: request.proofEvidenceId!,
          );
    } catch (e) {
      if (context.mounted) {
        showErrorSnackBar(
          context,
          e is ApiException && (e.statusCode == 403 || e.statusCode == 401)
              ? l10n.residencyRequestProofForbidden
              : l10n.residencyRequestProofError,
        );
      }
      return;
    }
    if (!context.mounted) return;
    await showDialog<void>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.residencyRequestViewProof),
        content: InteractiveViewer(
          child: Image.memory(
            Uint8List.fromList(bytes),
            fit: BoxFit.contain,
            errorBuilder: (_, __, ___) => Text(l10n.residencyRequestProofUnreadable),
          ),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: Text(l10n.close)),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final name = request.requesterName.isEmpty ? l10n.someone : request.requesterName;
    final when = relativeTimeLabel(context, request.createdAtUtc);
    // Quem recebe pedidos de mais de um território precisa ver para qual é.
    final territoryName = request.territoryId.isEmpty
        ? null
        : ref.watch(territoryDetailProvider(request.territoryId)).valueOrNull?.name;

    return ArahCard(
      padding: const EdgeInsets.all(14),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          ArahTapTarget(
            onTap: () => context.push(personProfileRoute(request.requesterUserId, name: name)),
            semanticLabel: l10n.viewProfileOf(name),
            child: Row(
              children: [
                ArahAvatar(name: name, size: 42),
                const SizedBox(width: 11),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(name, style: context.type.cardTitle, overflow: TextOverflow.ellipsis),
                      if (when.isNotEmpty)
                        Text(l10n.residencyRequestAsked(when), style: context.type.caption),
                      if (territoryName != null && territoryName.isNotEmpty)
                        Text(l10n.residencyRequestTerritory(territoryName),
                            style: context.type.caption),
                    ],
                  ),
                ),
              ],
            ),
          ),
          if (request.message != null) ...[
            const SizedBox(height: ArahSpace.md),
            Text('“${request.message!}”', style: context.type.body),
          ],
          if (request.proofEvidenceId != null) ...[
            const SizedBox(height: ArahSpace.sm),
            Align(
              alignment: Alignment.centerLeft,
              child: ArahButton(
                label: l10n.residencyRequestViewProof,
                symbol: 'description',
                kind: ArahButtonKind.ghost,
                size: ArahButtonSize.sm,
                onPressed: () => _showProof(context, ref),
              ),
            ),
          ],
          const SizedBox(height: ArahSpace.md),
          Row(
            children: [
              Expanded(
                child: ArahButton(
                  label: l10n.residencyRequestReject,
                  kind: ArahButtonKind.secondary,
                  expand: true,
                  onPressed: busy ? null : () => _decide(context, ref, approve: false),
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: ArahButton(
                  label: l10n.residencyRequestApprove,
                  symbol: 'how_to_reg',
                  expand: true,
                  loading: busy,
                  onPressed: busy ? null : () => _decide(context, ref, approve: true),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
