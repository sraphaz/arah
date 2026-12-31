import 'package:flutter/material.dart';

import '../../l10n/app_localizations.dart';
import '../design_system.dart';
import '../network/api_exception.dart';
import '../providers/paged_list.dart';

/// O fim de uma lista em páginas: "Carregar mais" e, se a atualização falhou, o aviso de que a lista pode
/// estar desatualizada. Sem itens não mostra nada: a tela diz se está vazia ou se deu erro.
class PagedListFooter<T> extends StatelessWidget {
  const PagedListFooter({super.key, required this.list, required this.onRetry, required this.onLoadMore});

  final PagedListState<T> list;
  final VoidCallback onRetry;
  final VoidCallback onLoadMore;

  @override
  Widget build(BuildContext context) {
    if (list.items.isEmpty) return const SizedBox.shrink();
    final l10n = AppLocalizations.of(context)!;
    final refreshError = list.error;
    final message = refreshError != null
        ? (refreshError is ApiException ? refreshError.userMessage : l10n.errorLoad)
        : (list.loadMoreFailed ? l10n.demandLoadMoreFailed : null);
    return Column(
      children: [
        if (message != null) Text(message, style: context.type.caption, textAlign: TextAlign.center),
        if (refreshError != null || list.hasMore)
          ArahButton(
            label: message == null ? l10n.loadMore : l10n.tryAgain,
            kind: ArahButtonKind.ghost,
            size: ArahButtonSize.sm,
            onPressed: list.isLoading || list.isLoadingMore ? null : (refreshError != null ? onRetry : onLoadMore),
          ),
      ],
    );
  }
}
