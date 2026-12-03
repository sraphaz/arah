import 'package:flutter/material.dart';

import 'arah_button.dart';

enum HandoffButtonKind { primary, secondary, ghost, dark }

enum HandoffButtonSize { sm, md, lg }

/// Nome antigo do [ArahButton] usado pelo onboarding. Mesmo desenho; código
/// novo usa [ArahButton].
class HandoffButton extends StatelessWidget {
  const HandoffButton({
    super.key,
    required this.label,
    this.onPressed,
    this.icon,
    this.iconEnd,
    this.kind = HandoffButtonKind.primary,
    this.size = HandoffButtonSize.md,
    this.full = false,
  });

  final String label;
  final VoidCallback? onPressed;
  final String? icon;
  final String? iconEnd;
  final HandoffButtonKind kind;
  final HandoffButtonSize size;
  final bool full;

  @override
  Widget build(BuildContext context) => ArahButton(
        label: label,
        onPressed: onPressed,
        symbol: icon,
        symbolEnd: iconEnd,
        kind: ArahButtonKind.values[kind.index],
        size: ArahButtonSize.values[size.index],
        expand: full,
      );
}
