import 'package:flutter/material.dart';

import 'arah_empty_state.dart';
import 'arah_tone.dart';

/// Estado de erro padronizado: o mesmo desenho do vazio, em tom de alerta, com
/// "Tentar de novo".
class ArahErrorState extends StatelessWidget {
  const ArahErrorState({
    super.key,
    required this.message,
    this.onRetry,
    this.retryLabel,
  });

  final String message;
  final VoidCallback? onRetry;
  final String? retryLabel;

  @override
  Widget build(BuildContext context) => ArahEmptyState(
        symbol: 'warning',
        tone: ArahTone.alert,
        title: message,
        actionLabel: onRetry == null ? null : (retryLabel ?? 'Tentar de novo'),
        onAction: onRetry,
      );
}
