import 'package:flutter/widgets.dart';
import 'package:intl/intl.dart';

import '../../l10n/app_localizations.dart';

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

/// "agora", "há 20 min", "há 3 h", "ontem 18:00" ou a data: para linhas do tempo e listas.
String relativeAgoLabel(BuildContext context, DateTime? at, {DateTime? now}) {
  if (at == null) return '';
  final l10n = AppLocalizations.of(context)!;
  final current = (now ?? DateTime.now()).toLocal();
  final local = at.toLocal();
  final diff = current.difference(local);
  if (diff.inMinutes < 1) return l10n.timeJustNow;
  if (diff.inMinutes < 60) return l10n.timeAgoMinutes('${diff.inMinutes}');
  if (diff.inHours < 12) return l10n.timeAgoHours('${diff.inHours}');
  return dayTimeLabel(context, at, now: now);
}

/// "hoje 19:29", "amanhã 08:00", "ontem 18:00" ou "20/12 14:00": para validade e horários próximos.
String dayTimeLabel(BuildContext context, DateTime? at, {DateTime? now}) {
  if (at == null) return '';
  final l10n = AppLocalizations.of(context)!;
  final locale = Localizations.localeOf(context).toLanguageTag();
  final local = at.toLocal();
  final current = (now ?? DateTime.now()).toLocal();
  final time = DateFormat.Hm(locale).format(local);
  // Datas de calendário em UTC: em mudança de horário de verão, meia-noite a meia-noite pode ter 23 h
  // e a diferença em dias truncaria "amanhã" para "hoje".
  final day = DateTime.utc(local.year, local.month, local.day);
  final today = DateTime.utc(current.year, current.month, current.day);
  final days = day.difference(today).inDays;
  if (days == 0) return l10n.timeToday(time);
  if (days == 1) return l10n.timeTomorrow(time);
  if (days == -1) return l10n.timeYesterday(time);
  return '${DateFormat.Md(locale).format(local)} $time';
}
