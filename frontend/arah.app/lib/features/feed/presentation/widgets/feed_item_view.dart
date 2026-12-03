import 'package:flutter/widgets.dart';
import 'package:intl/intl.dart';

import '../../../../l10n/app_localizations.dart';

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

/// Hora relativa curta do UI kit: "5min", "3h", "2d" e, depois de uma semana,
/// dia/mês na ordem do idioma (5/1 em pt, 1/5 em en).
String relativeTimeLabel(BuildContext context, DateTime? createdAt) {
  if (createdAt == null) return '';
  final diff = DateTime.now().toUtc().difference(createdAt.toUtc());
  if (diff.inMinutes < 60) return '${diff.inMinutes.clamp(1, 59)}min';
  if (diff.inHours < 24) return '${diff.inHours}h';
  if (diff.inDays < 7) return '${diff.inDays}d';
  final locale = Localizations.localeOf(context).toLanguageTag();
  return DateFormat.Md(locale).format(createdAt.toLocal());
}
