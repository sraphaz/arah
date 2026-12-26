import 'package:flutter/widgets.dart';

import '../../../../core/utils/relative_time.dart';
import '../../../../l10n/app_localizations.dart';

export '../../../../core/utils/relative_time.dart';

/// Leitura dos campos de um item do feed (mapa do BFF) usada pelo feed, pelo
/// detalhe do post e pelos salvos — um lugar só para o formato do item.
class FeedItemView {
  const FeedItemView(this.item);

  final Map<String, dynamic>? item;

  Map<String, dynamic>? get _post => item?['post'] as Map<String, dynamic>?;
  Map<String, dynamic>? get _author => item?['author'] as Map<String, dynamic>?;
  Map<String, dynamic>? get _metadata =>
      item?['metadata'] as Map<String, dynamic>?;

  String get postId => _post?['id']?.toString() ?? '';
  String? get title => _post?['title']?.toString();
  String get content => _post?['content']?.toString() ?? '';
  String? get type => _post?['type']?.toString();

  List<String> get tags => (_post?['tags'] as List?)?.map((t) => t.toString()).toList() ?? const [];

  /// Post de alerta publicado pela inteligência territorial (tem detalhe com fonte e linha do tempo).
  bool get isIntelligenceAlert => (type ?? '').toUpperCase() == 'ALERT' && tags.contains('inteligencia');

  /// Aviso oficial importado (INMET, INPE, Defesa Civil): o texto é longo e tem prazo.
  bool get isOfficialAlert =>
      (type ?? '').toUpperCase() == 'ALERT' &&
      tags.any(const {'inmet-avisos', 'inpe-queimadas', 'defesa-civil'}.contains);

  DateTime? get createdAt =>
      DateTime.tryParse(_post?['createdAtUtc']?.toString() ?? '');

  List<String> get mediaUrls {
    final media = item?['media'] as List?;
    if (media == null) return const [];
    return media
        .whereType<Map<String, dynamic>>()
        .map((entry) => entry['url']?.toString())
        .whereType<String>()
        .where((url) => url.isNotEmpty)
        .toList();
  }

  bool get canDelete => _metadata?['canDelete'] == true;

  bool get isPinned =>
      _metadata?['isHighlighted'] == true ||
      _metadata?['isPinned'] == true ||
      item?['isHighlighted'] == true ||
      _post?['isHighlighted'] == true;

  String? _authorField(List<String> keys) {
    for (final key in keys) {
      final value = _author?[key]?.toString().trim();
      if (value != null && value.isNotEmpty) return value;
    }
    return null;
  }

  String? get authorId => _authorField(const ['id', 'userId']);
  String? get authorName => _authorField(const ['displayName', 'name']);
  String? get authorHandle => _authorField(const ['handle', 'username']);
  String? get authorRole => _authorField(const ['membership', 'role']);
  String? get authorAvatarUrl => _authorField(const ['avatarUrl', 'avatar']);

  /// Cor do avatar de iniciais (`author.avatarColor`, hex `#RRGGBB`).
  Color? get authorAvatarColor {
    final raw = _author?['avatarColor']?.toString().trim() ?? '';
    final hex = raw.startsWith('#') ? raw.substring(1) : raw;
    final value = hex.length == 6 ? int.tryParse(hex, radix: 16) : null;
    return value == null ? null : Color(0xFF000000 | value);
  }

  String get visibility => normalizeVisibility(_post?['visibility']?.toString());

  bool get isResidentsOnly => visibility == 'residents_only';

  String? visibilityLabel(BuildContext context) => isResidentsOnly
      ? AppLocalizations.of(context)!.residentsOnly.toLowerCase()
      : null;

  String timeLabel(BuildContext context) =>
      relativeTimeLabel(context, createdAt);

  static String normalizeVisibility(String? value) {
    if (value == null) return '';
    final normalized = value
        .replaceAllMapped(
            RegExp(r'([a-z0-9])([A-Z])'), (match) => '${match[1]}_${match[2]}')
        .replaceAll('-', '_')
        .toLowerCase();
    if (normalized == 'residentsonly') return 'residents_only';
    return normalized;
  }
}

