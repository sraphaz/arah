/// Pedidos do mês que foram pagos e a soma dos produtos.
class StoreMonth {
  const StoreMonth({required this.sales, this.soldAmount, this.currency});

  final int sales;

  /// Null quando houve vendas em mais de uma moeda: a API não as soma.
  final double? soldAmount;
  final String? currency;

  factory StoreMonth.fromJson(Map<String, dynamic> json) => StoreMonth(
        sales: _int(json['sales']),
        soldAmount: (json['soldAmount'] as num?)?.toDouble(),
        currency: json['currency'] as String?,
      );
}

/// Estadias que começam no mês, noites ocupadas dentro dele e o valor combinado nas que começam.
class StayMonth {
  const StayMonth({required this.stays, required this.nights, required this.agreedCents});

  final int stays;
  final int nights;
  final int agreedCents;

  factory StayMonth.fromJson(Map<String, dynamic> json) => StayMonth(
        stays: _int(json['stays']),
        nights: _int(json['nights']),
        agreedCents: _int(json['agreedCents']),
      );
}

/// Um valor deste mês e o do mês passado inteiro.
typedef MonthPair<T> = ({T current, T previous});

/// Os meus números no território (MP-20). [store] é null sem loja; [stays], para quem não hospeda.
class OwnerNumbers {
  const OwnerNumbers({this.store, this.stays, this.waitingReply = 0});

  final MonthPair<StoreMonth>? store;
  final MonthPair<StayMonth>? stays;

  /// Pedidos de estadia que ainda esperam a minha resposta.
  final int waitingReply;

  factory OwnerNumbers.fromJson(Map<String, dynamic> json) => OwnerNumbers(
        store: _pair(json['store'], StoreMonth.fromJson),
        stays: _pair(json['stays'], StayMonth.fromJson),
        waitingReply: switch (json['stays']) {
          final Map<String, dynamic> stays => _int(stays['waitingReply']),
          _ => 0,
        },
      );
}

MonthPair<T>? _pair<T>(Object? json, T Function(Map<String, dynamic>) read) => switch (json) {
      {'current': final Map<String, dynamic> current, 'previous': final Map<String, dynamic> previous} => (
          current: read(current),
          previous: read(previous),
        ),
      _ => null,
    };

int _int(Object? value) => (value as num?)?.toInt() ?? 0;
