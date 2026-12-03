import 'package:flutter/material.dart';

import 'design_system.dart';

/// Galeria do design system (rota `/design-system`, só com
/// `--dart-define=DS_GALLERY=true` ou em debug). Mostra cada token e
/// componente uma vez, para conferir o visual sem navegar pelo app e para as
/// capturas de auditoria.
class DesignSystemGalleryScreen extends StatefulWidget {
  const DesignSystemGalleryScreen({super.key});

  static const bool enabled = bool.fromEnvironment(
    'DS_GALLERY',
    defaultValue: bool.fromEnvironment('dart.vm.product') == false,
  );

  @override
  State<DesignSystemGalleryScreen> createState() =>
      _DesignSystemGalleryScreenState();
}

class _DesignSystemGalleryScreenState extends State<DesignSystemGalleryScreen> {
  int _chip = 0;
  bool _switch = true;
  final _composer = TextEditingController();

  @override
  void dispose() {
    _composer.dispose();
    super.dispose();
  }

  static const _swatches = <(String, Color)>[
    ('bg', ArahColors.bg),
    ('surface', ArahColors.surface),
    ('card', ArahColors.card),
    ('cardHi', ArahColors.cardHi),
    ('fg', ArahColors.fg),
    ('fg2', ArahColors.fg2),
    ('fg3', ArahColors.fg3),
    ('canopy', ArahColors.canopy),
    ('canopySolid', ArahColors.canopySolid),
    ('alert', ArahColors.alert),
    ('event', ArahColors.event),
    ('water', ArahColors.water),
  ];

  @override
  Widget build(BuildContext context) {
    final type = <(String, TextStyle)>[
      ('displayXl', context.type.displayXl),
      ('displayLg', context.type.displayLg),
      ('displayMd', context.type.displayMd),
      ('displaySm', context.type.displaySm),
      ('bodyLg', context.type.bodyLg),
      ('body', context.type.body),
      ('bodySm', context.type.bodySm),
      ('label', context.type.label),
      ('caption', context.type.caption),
    ];

    return ArahPage(
      title: 'Design system',
      subtitle: const Text('Tokens e componentes do app, num lugar só.'),
      actions: [
        ArahIconButton(symbol: 'notifications', onPressed: () {}, badge: true),
      ],
      body: ListView(
        padding: const EdgeInsets.fromLTRB(
            ArahSpace.page, ArahSpace.xs, ArahSpace.page, 96),
        children: [
          const ArahSectionHeader(eyebrow: 'Tokens', title: 'Cores'),
          Wrap(
            spacing: ArahSpace.sm,
            runSpacing: ArahSpace.sm,
            children: [
              for (final (name, color) in _swatches)
                SizedBox(
                  width: 74,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Container(
                        height: 40,
                        decoration: BoxDecoration(
                          color: color,
                          borderRadius:
                              BorderRadius.circular(ArahRadius.icon),
                          border: Border.all(color: ArahColors.line),
                        ),
                      ),
                      const SizedBox(height: ArahSpace.xs),
                      Text(name, style: context.type.caption),
                    ],
                  ),
                ),
            ],
          ),
          const SizedBox(height: ArahSpace.xl),
          const ArahSectionHeader(eyebrow: 'Tokens', title: 'Tipografia'),
          for (final (name, style) in type)
            Padding(
              padding: const EdgeInsets.only(bottom: ArahSpace.sm),
              child: Text('$name · Território vivo', style: style),
            ),
          const ArahEyebrow('eyebrow · Acontecendo agora'),
          const SizedBox(height: ArahSpace.xl),
          const ArahSectionHeader(eyebrow: 'Componentes', title: 'Botões'),
          Wrap(
            spacing: ArahSpace.sm,
            runSpacing: ArahSpace.sm,
            children: [
              ArahButton(label: 'Participar', symbol: 'event_available', onPressed: () {}),
              ArahButton(label: 'Ver no mapa', kind: ArahButtonKind.secondary, onPressed: () {}),
              ArahButton(label: 'Cancelar', kind: ArahButtonKind.ghost, onPressed: () {}),
              ArahButton(label: 'Filtros', kind: ArahButtonKind.dark, symbol: 'tune', onPressed: () {}),
              ArahButton(label: 'Pequeno', size: ArahButtonSize.sm, onPressed: () {}),
              const ArahButton(label: 'Desativado', onPressed: null),
            ],
          ),
          const SizedBox(height: ArahSpace.lg),
          Row(children: [
            FilledButton(onPressed: () {}, child: const Text('FilledButton')),
            const SizedBox(width: ArahSpace.sm),
            OutlinedButton(onPressed: () {}, child: const Text('Outlined')),
          ]),
          const SizedBox(height: ArahSpace.xl),
          const ArahSectionHeader(eyebrow: 'Componentes', title: 'Chips'),
          Wrap(
            spacing: ArahSpace.sm,
            children: [
              for (final (i, label) in const ['Tudo', 'Avisos', 'Vizinhança'].indexed)
                ArahChip(
                  label: label,
                  active: _chip == i,
                  onTap: () => setState(() => _chip = i),
                ),
              const ArahChip(label: 'Urgente', active: true, tone: ArahTone.alert, symbol: 'warning'),
            ],
          ),
          const SizedBox(height: ArahSpace.xl),
          const ArahSectionHeader(eyebrow: 'Componentes', title: 'Cards'),
          for (final tone in ArahCardTone.values)
            Padding(
              padding: const EdgeInsets.only(bottom: ArahSpace.sm),
              child: ArahCard(
                tone: tone,
                child: Text('ArahCard · ${tone.name}', style: context.type.body),
              ),
            ),
          const SizedBox(height: ArahSpace.lg),
          const ArahSectionHeader(eyebrow: 'Componentes', title: 'Linhas de lista'),
          const ArahListItem(
            leading: ArahIconTile(symbol: 'warning', tone: ArahTone.alert),
            title: 'Novo alerta no seu território',
            subtitle: 'Conselho de Moradores publicou um aviso sobre o mutirão de sábado.',
            meta: 'há 2h',
            unread: true,
          ),
          const SizedBox(height: ArahSpace.sm),
          const ArahListItem(
            leading: ArahIconTile(symbol: 'group', tone: ArahTone.canopy),
            title: 'Bruno Caiçara entrou em Camburi',
            subtitle: 'Agora faz parte do seu território.',
            meta: 'ontem',
            tone: ArahCardTone.outline,
          ),
          const SizedBox(height: ArahSpace.sm),
          ArahListItem(
            leading: const ArahIconTile(symbol: 'how_to_vote', tone: ArahTone.event),
            title: 'Votação: horário da feira',
            subtitle: 'Aberta até sexta',
            trailing: const ArahChevron(),
            onTap: () {},
          ),
          const SizedBox(height: ArahSpace.xl),
          const ArahSectionHeader(eyebrow: 'Componentes', title: 'Atalhos e serviços'),
          const ArahSectionLabel('Ferramentas de Camburi', symbol: 'apps'),
          const SizedBox(height: 11),
          ArahGrid(children: [
            ArahToolTile(symbol: 'map', label: 'Mapa', onTap: () {}),
            ArahToolTile(
                symbol: 'how_to_vote',
                label: 'Eleições',
                tone: ArahTone.alert,
                badge: 'Novo',
                onTap: () {}),
            ArahServiceTile(
                symbol: 'storefront',
                label: 'Mercado',
                live: true,
                statusLabel: 'No ar',
                onTap: () {}),
            ArahServiceTile(
                symbol: 'cottage',
                label: 'Hospedagem',
                live: false,
                statusLabel: 'Em breve',
                phase: 'F18',
                onTap: () {}),
          ]),
          const SizedBox(height: ArahSpace.lg),
          const Row(children: [
            Expanded(child: ArahStatCard(value: '23', label: 'Posts')),
            SizedBox(width: 10),
            Expanded(child: ArahStatCard(value: '2', label: 'Territórios')),
            SizedBox(width: 10),
            Expanded(child: ArahStatCard(value: '2024', label: 'Desde')),
          ]),
          const SizedBox(height: ArahSpace.lg),
          const Row(children: [
            ArahAvatar(name: 'Ana Ribeiro', size: 56, resident: true),
            SizedBox(width: ArahSpace.md),
            ArahBadge('Novo'),
            SizedBox(width: ArahSpace.sm),
            ArahBadge('Em breve', tone: ArahTone.alert),
          ]),
          const SizedBox(height: ArahSpace.xl),
          const ArahSectionHeader(eyebrow: 'Componentes', title: 'Formulário'),
          const ArahNotice(
            symbol: 'eco',
            child: ArahContextLine(text: 'Publicando em ', highlight: 'Camburi'),
          ),
          const SizedBox(height: ArahSpace.lg),
          Row(children: [
            Expanded(child: ArahMediaButton(symbol: 'image', label: 'Foto', onTap: () {})),
            const SizedBox(width: 9),
            Expanded(child: ArahMediaButton(symbol: 'photo_camera', label: 'Câmera', onTap: () {})),
          ]),
          const SizedBox(height: ArahSpace.lg),
          ArahSegmented<int>(
            value: _chip,
            onChanged: (v) => setState(() => _chip = v),
            options: const [
              (0, 'Geral', 'chat_bubble', ArahTone.canopy),
              (1, 'Alerta', 'warning', ArahTone.alert),
            ],
          ),
          const SizedBox(height: ArahSpace.lg),
          const ArahField(
            label: 'Nome do produto',
            hint: 'Como os vizinhos vão encontrar.',
            child: TextField(decoration: InputDecoration(hintText: 'Ex.: Doce de banana caseiro')),
          ),
          SwitchListTile(
            contentPadding: EdgeInsets.zero,
            value: _switch,
            onChanged: (v) => setState(() => _switch = v),
            title: const Text('Avisos do território'),
            subtitle: const Text('Alertas e lembretes de eventos'),
          ),
          const SizedBox(height: ArahSpace.xl),
          const ArahSectionHeader(eyebrow: 'Componentes', title: 'Conversa'),
          const ArahCommentRow(
            name: 'Dona Lúcia',
            time: '2h',
            body: 'Vou levar mudas de pitanga para o mutirão!',
            avatarColor: ArahColors.avatar2,
          ),
          const SizedBox(height: ArahSpace.lg),
          const ArahMessageBubble(text: 'Oi! O mutirão é sábado?', mine: false, time: '09:12'),
          const ArahMessageBubble(text: 'Sim, às 8h na praça.', mine: true, time: '09:14'),
          const SizedBox(height: ArahSpace.sm),
          ArahComposer(
            controller: _composer,
            hint: 'Escreva um comentário',
            sendLabel: 'Enviar',
            onSend: () {},
          ),
          const SizedBox(height: ArahSpace.lg),
          ArahSettingsGroup(
            title: 'Conta',
            children: [
              ArahSettingsRow(symbol: 'landscape', label: 'Meu território', detail: 'Camburi', onTap: () {}),
              ArahSettingsRow(symbol: 'bookmark', label: 'Salvos', onTap: () {}),
            ],
          ),
          const SizedBox(height: ArahSpace.xl),
          const ArahSectionHeader(eyebrow: 'Componentes', title: 'Votação'),
          ArahPollOption(label: 'Feira aos sábados', selected: true, onTap: () {}),
          const SizedBox(height: ArahSpace.sm),
          ArahPollOption(label: 'Feira aos domingos', onTap: () {}),
          const SizedBox(height: ArahSpace.sm),
          const ArahPollOption(label: 'Coletivo Maré', fraction: 0.61, winner: true),
          const SizedBox(height: ArahSpace.sm),
          const ArahPollOption(label: 'Assoc. de Pescadores', fraction: 0.39),
          const SizedBox(height: ArahSpace.xl),
          const ArahSectionHeader(eyebrow: 'Componentes', title: 'Estados'),
          const ArahCard(
            tone: ArahCardTone.outline,
            child: ArahEmptyState(
              symbol: 'event',
              title: 'Nenhum evento por aqui',
              description: 'Quando alguém criar, ele aparece nesta lista.',
            ),
          ),
          const SizedBox(height: ArahSpace.sm),
          ArahCard(
            tone: ArahCardTone.outline,
            child: ArahErrorState(message: 'Não deu para carregar.', onRetry: () {}),
          ),
          const SizedBox(height: ArahSpace.lg),
          const Row(children: [
            ArahRoleBadge(role: 'RESIDENT'),
            SizedBox(width: ArahSpace.sm),
            ArahRoleBadge(role: 'VISITOR'),
          ]),
        ],
      ),
    );
  }
}
