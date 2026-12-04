class SubscriptionPlan {
  const SubscriptionPlan({
    required this.id,
    required this.name,
    required this.description,
    required this.priceAmount,
    required this.currency,
  });

  factory SubscriptionPlan.fromJson(Map<String, dynamic> json) {
    return SubscriptionPlan(
      id: json['id']?.toString() ?? '',
      name: json['name']?.toString() ?? 'Plano',
      description: json['description']?.toString() ?? '',
      priceAmount: (json['pricePerCycle'] as num?)?.toDouble() ?? 0,
      currency: 'BRL',
    );
  }

  final String id;
  final String name;
  final String description;
  final double priceAmount;
  final String currency;
}

class MySubscription {
  const MySubscription({
    required this.id,
    required this.planId,
    required this.status,
  });

  factory MySubscription.fromJson(Map<String, dynamic> json) {
    return MySubscription(
      id: json['id']?.toString() ?? '',
      planId: json['planId']?.toString() ?? '',
      status: json['status']?.toString() ?? '',
    );
  }

  final String id;
  final String planId;
  final String status;
}

/// Cupom de assinatura validado pela API (GET coupons/{code}).
class SubscriptionCoupon {
  const SubscriptionCoupon({
    required this.code,
    required this.name,
    required this.isPercentage,
    required this.value,
  });

  final String code;
  final String name;

  /// Percentual (0–100) quando verdadeiro; valor fixo na moeda do plano quando falso.
  final bool isPercentage;
  final double value;

  static SubscriptionCoupon? fromJson(Object? json) {
    if (json is! Map) return null;
    final code = json['code']?.toString().trim() ?? '';
    if (code.isEmpty) return null;
    return SubscriptionCoupon(
      code: code,
      name: json['name']?.toString().trim() ?? code,
      isPercentage:
          (json['discountType']?.toString().toLowerCase() ?? 'percentage') == 'percentage',
      value: (json['discountValue'] as num?)?.toDouble() ?? 0,
    );
  }

  /// Preço com o desconto, sem ficar negativo.
  double apply(double price) {
    final discounted = isPercentage ? price * (1 - value / 100) : price - value;
    if (discounted < 0) return 0;
    return (discounted * 100).roundToDouble() / 100;
  }
}
