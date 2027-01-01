/// Por que um horário não entra na semana.
enum WeeklySlotProblem { noDay, endsBeforeStart, overlap, tooMany }

/// Um horário que se repete toda semana numa oferta de serviço, na hora local do território.
class WeeklySlot {
  const WeeklySlot({required this.weekday, required this.from, required this.to});

  /// Quantos horários cabem numa semana (o mesmo limite da API).
  static const maxPerWeek = 14;

  static const _days = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];

  /// 1 (segunda) a 7 (domingo), como em [DateTime.weekday].
  final int weekday;

  /// Minutos desde a meia-noite.
  final int from;
  final int to;

  bool _overlaps(WeeklySlot other) => weekday == other.weekday && from < other.to && other.from < to;

  /// A semana com o mesmo horário em cada dia de [weekdays], de segunda a domingo; ou por que não dá.
  static (List<WeeklySlot>, WeeklySlotProblem?) add(
    List<WeeklySlot> week, {
    required Set<int> weekdays,
    required int from,
    required int to,
  }) {
    if (weekdays.isEmpty) return (week, WeeklySlotProblem.noDay);
    if (from >= to) return (week, WeeklySlotProblem.endsBeforeStart);
    final added = [for (final day in weekdays) WeeklySlot(weekday: day, from: from, to: to)];
    if (added.any((slot) => week.any(slot._overlaps))) return (week, WeeklySlotProblem.overlap);
    if (week.length + added.length > maxPerWeek) return (week, WeeklySlotProblem.tooMany);
    final all = [...week, ...added]
      ..sort((a, b) => a.weekday == b.weekday ? a.from.compareTo(b.from) : a.weekday.compareTo(b.weekday));
    return (all, null);
  }

  static List<WeeklySlot> listFrom(Object? json) =>
      json is List ? json.map(_fromJson).whereType<WeeklySlot>().toList() : const [];

  static WeeklySlot? _fromJson(Object? json) {
    if (json is! Map) return null;
    final weekday = _days.indexOf(json['day']?.toString() ?? '') + 1;
    final from = _minutes(json['from']);
    final to = _minutes(json['to']);
    if (weekday == 0 || from == null || to == null) return null;
    return WeeklySlot(weekday: weekday, from: from, to: to);
  }

  Map<String, String> toJson() => {'day': _days[weekday - 1], 'from': _time(from), 'to': _time(to)};

  static int? _minutes(Object? text) {
    final match = RegExp(r'^(\d{2}):(\d{2})$').firstMatch(text?.toString() ?? '');
    return match == null ? null : int.parse(match[1]!) * 60 + int.parse(match[2]!);
  }

  static String _time(int minutes) =>
      '${'${minutes ~/ 60}'.padLeft(2, '0')}:${'${minutes % 60}'.padLeft(2, '0')}';

  @override
  bool operator ==(Object other) =>
      other is WeeklySlot && other.weekday == weekday && other.from == from && other.to == to;

  @override
  int get hashCode => Object.hash(weekday, from, to);
}
