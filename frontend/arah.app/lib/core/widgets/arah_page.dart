import 'package:flutter/material.dart';

import '../theme/app_design_tokens.dart';
import 'arah_app_bar.dart';
import 'arah_scaffold.dart';

/// Molde das telas fora das abas: fundo do app, cabeçalho de voltar, linha de
/// contexto opcional ("Acontecendo em Camburi") e o conteúdo.
///
/// Uma tela nova = `ArahPage` + componentes + dados. Espaçamentos, cores e
/// tipografia vêm daqui e dos componentes, não da tela.
class ArahPage extends StatelessWidget {
  const ArahPage({
    super.key,
    required this.title,
    required this.body,
    this.subtitle,
    this.actions,
    this.bottom,
    this.floatingActionButton,
    this.showBack = true,
  });

  final String title;
  final Widget body;

  /// Linha curta sob o cabeçalho, em texto secundário. Aceita um [Text.rich]
  /// para destacar um nome (como o território, em verde).
  final Widget? subtitle;
  final List<Widget>? actions;
  final PreferredSizeWidget? bottom;
  final Widget? floatingActionButton;
  final bool showBack;

  @override
  Widget build(BuildContext context) {
    final line = subtitle;
    return ArahScaffold(
      appBar: ArahAppBar(
        title: Text(title),
        actions: actions,
        bottom: bottom,
        showBack: showBack,
      ),
      floatingActionButton: floatingActionButton,
      body: line == null
          ? body
          : Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Padding(
                  padding: const EdgeInsets.fromLTRB(
                      ArahSpace.page, 0, ArahSpace.page, ArahSpace.md),
                  child: DefaultTextStyle(
                    style: context.type.bodySm,
                    child: line,
                  ),
                ),
                Expanded(child: body),
              ],
            ),
    );
  }
}

/// Lista padrão de uma [ArahPage]: margem lateral da página, 8px entre os
/// itens, espaço no fim para o botão flutuante e puxar para atualizar.
class ArahPageList extends StatelessWidget {
  const ArahPageList({
    super.key,
    required this.children,
    this.onRefresh,
    this.gap = ArahSpace.sm,
  });

  final List<Widget> children;
  final Future<void> Function()? onRefresh;
  final double gap;

  @override
  Widget build(BuildContext context) {
    final list = ListView.separated(
      physics: const AlwaysScrollableScrollPhysics(),
      padding: const EdgeInsets.fromLTRB(
          ArahSpace.page, ArahSpace.xs, ArahSpace.page, 96),
      itemCount: children.length,
      separatorBuilder: (_, __) => SizedBox(height: gap),
      itemBuilder: (_, i) => children[i],
    );
    return onRefresh == null
        ? list
        : RefreshIndicator(onRefresh: onRefresh!, child: list);
  }
}

/// Um único bloco (vazio, erro) que ainda deixa puxar para atualizar.
class ArahPageMessage extends StatelessWidget {
  const ArahPageMessage({super.key, required this.child, this.onRefresh});

  final Widget child;
  final Future<void> Function()? onRefresh;

  @override
  Widget build(BuildContext context) {
    final view = LayoutBuilder(
      builder: (context, constraints) => SingleChildScrollView(
        physics: const AlwaysScrollableScrollPhysics(),
        child: ConstrainedBox(
          constraints: BoxConstraints(minHeight: constraints.maxHeight),
          child: Align(alignment: const Alignment(0, -0.35), child: child),
        ),
      ),
    );
    return onRefresh == null
        ? view
        : RefreshIndicator(onRefresh: onRefresh!, child: view);
  }
}
