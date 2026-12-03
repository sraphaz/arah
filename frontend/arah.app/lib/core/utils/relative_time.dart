import 'package:flutter/widgets.dart';
import 'package:intl/intl.dart';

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
