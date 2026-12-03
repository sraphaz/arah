import 'package:flutter/material.dart';

import 'app_design_tokens.dart';
import 'handoff_paint.dart';
import 'arah_motion.dart';
import '../config/constants.dart';

/// Tema Arah: identidade premium (ADR-021) — Sora display + Geist corpo, floresta.
class AppTheme {
  AppTheme._();

  /// Escala do UI kit ([ArahType]) nos papéis do Material. Telas que usam
  /// `Theme.of(context).textTheme` recebem Sora/Geist com as mesmas medidas.
  static TextTheme _textTheme(Brightness brightness) {
    final isDark = brightness == Brightness.dark;
    final fg = isDark ? ArahColors.fg : AppDesignTokens.onSurfaceLight;
    final fg2 = isDark ? ArahColors.fg2 : AppDesignTokens.onSurfaceMutedLight;
    final fg3 = isDark ? ArahColors.fg3 : AppDesignTokens.onSurfaceMutedLight;
    // Sem o eixo `wght` fixo e com a distribuição de entrelinha padrão: telas
    // fazem `copyWith(fontWeight: ...)` sobre estes estilos, e as telas do
    // alinhamento pixel a pixel foram medidas com esse comportamento.
    TextStyle m(TextStyle style) => style.copyWith(
          fontVariations: const [],
          leadingDistribution: TextLeadingDistribution.proportional,
        );
    final t = TextTheme(
      displayLarge: ArahType.displayXl.copyWith(color: fg, fontSize: 40),
      displayMedium: ArahType.displayXl.copyWith(color: fg, fontSize: 34),
      displaySmall: ArahType.displayXl.copyWith(color: fg),
      headlineLarge: ArahType.displayXl.copyWith(color: fg, fontSize: 26),
      headlineMedium: ArahType.displayLg.copyWith(color: fg, fontSize: 24),
      headlineSmall: ArahType.displayLg.copyWith(color: fg),
      titleLarge: ArahType.displayMd.copyWith(color: fg, fontSize: 18),
      titleMedium: ArahType.displayMd.copyWith(color: fg, fontSize: 15.5),
      titleSmall: ArahType.displaySm.copyWith(color: fg),
      bodyLarge: ArahType.bodyLg.copyWith(color: fg),
      bodyMedium: ArahType.body.copyWith(color: fg2),
      bodySmall: ArahType.bodySm.copyWith(color: fg2, fontSize: 12.5),
      labelLarge: ArahType.button.copyWith(color: fg, fontSize: 14),
      labelMedium: ArahType.label.copyWith(color: fg2),
      labelSmall: ArahType.caption.copyWith(color: fg3),
    );
    return t.copyWith(
      displayLarge: m(t.displayLarge!),
      displayMedium: m(t.displayMedium!),
      displaySmall: m(t.displaySmall!),
      headlineLarge: m(t.headlineLarge!),
      headlineMedium: m(t.headlineMedium!),
      headlineSmall: m(t.headlineSmall!),
      titleLarge: m(t.titleLarge!),
      titleMedium: m(t.titleMedium!),
      titleSmall: m(t.titleSmall!),
      bodyLarge: m(t.bodyLarge!),
      bodyMedium: m(t.bodyMedium!),
      bodySmall: m(t.bodySmall!),
      labelLarge: m(t.labelLarge!),
      labelMedium: m(t.labelMedium!),
      labelSmall: m(t.labelSmall!),
    );
  }

  static ThemeData _baseTheme(Brightness brightness) {
    final isDark = brightness == Brightness.dark;
    final colors = isDark ? AppColors.dark : AppColors.light;
    final textTheme = _textTheme(brightness);
    final line = isDark ? ArahColors.line : colors.outline;
    final lineHi = isDark ? ArahColors.lineHi : colors.outline;

    return ThemeData(
      useMaterial3: true,
      brightness: brightness,
      fontFamily: AppDesignTokens.fontFamilyBody,
      textTheme: textTheme,
      pageTransitionsTheme: PageTransitionsTheme(
        builders: {
          for (final platform in TargetPlatform.values)
            platform: const ArahFadePageTransitionsBuilder(),
        },
      ),
      colorScheme: ColorScheme(
        brightness: brightness,
        primary: colors.primary,
        onPrimary: AppDesignTokens.textOnAccent,
        secondary: colors.link,
        onSecondary: AppDesignTokens.textOnAccent,
        tertiary: colors.primary,
        surface: colors.surface,
        onSurface: colors.onSurface,
        surfaceContainerHighest: colors.surfaceContainer,
        onSurfaceVariant: colors.onSurfaceVariant,
        outline: colors.outline,
        error: colors.error,
        onError: AppDesignTokens.textOnAccent,
      ),
      extensions: [colors],
      appBarTheme: AppBarTheme(
        centerTitle: false,
        elevation: 0,
        scrolledUnderElevation: 0,
        backgroundColor: Colors.transparent,
        foregroundColor: colors.onSurface,
        surfaceTintColor: Colors.transparent,
        titleTextStyle: textTheme.headlineSmall,
      ),
      scaffoldBackgroundColor: colors.surface,
      navigationBarTheme: NavigationBarThemeData(
        elevation: 0,
        height: 72,
        backgroundColor: colors.surfaceElevated.withValues(alpha: 0.95),
        indicatorColor: colors.accentSubtle,
        labelTextStyle: WidgetStateProperty.resolveWith((states) {
          final selected = states.contains(WidgetState.selected);
          return textTheme.labelSmall?.copyWith(
            fontWeight: selected ? FontWeight.w600 : FontWeight.w500,
            color: selected ? colors.primary : colors.onSurfaceSubtle,
          );
        }),
        iconTheme: WidgetStateProperty.resolveWith((states) {
          final selected = states.contains(WidgetState.selected);
          return IconThemeData(
            color: selected ? colors.primary : colors.onSurfaceSubtle,
            size: AppConstants.iconSizeMd,
          );
        }),
      ),
      bottomNavigationBarTheme: BottomNavigationBarThemeData(
        type: BottomNavigationBarType.fixed,
        selectedItemColor: colors.primary,
        unselectedItemColor: colors.onSurfaceSubtle,
        backgroundColor: colors.surfaceElevated,
      ),
      // `Card` do UI kit sem degradê (o Material não pinta degradê): fundo
      // `T.cardFlat`, borda fina e raio 20. Para o card completo, ArahCard.
      cardTheme: CardThemeData(
        color: isDark ? ArahColors.card : colors.surfaceContainer,
        elevation: 0,
        margin: EdgeInsets.zero,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(ArahRadius.card),
          side: BorderSide(color: line),
        ),
      ),
      listTileTheme: ListTileThemeData(
        contentPadding: const EdgeInsets.symmetric(horizontal: ArahSpace.page),
        iconColor: colors.primary,
        titleTextStyle: textTheme.titleSmall,
        subtitleTextStyle: textTheme.bodySmall,
        leadingAndTrailingTextStyle: textTheme.labelSmall,
        minVerticalPadding: 10,
      ),
      dividerTheme: DividerThemeData(color: line, thickness: 1, space: 1),
      snackBarTheme: SnackBarThemeData(
        behavior: SnackBarBehavior.floating,
        backgroundColor: isDark ? ArahColors.cardHi : colors.surfaceContainer,
        contentTextStyle: textTheme.bodyMedium?.copyWith(color: colors.onSurface),
        insetPadding: AppDesignTokens.snackBarInsets,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(ArahRadius.tile),
          side: BorderSide(color: lineHi),
        ),
      ),
      iconButtonTheme: IconButtonThemeData(
        style: IconButton.styleFrom(
          minimumSize: const Size(ArahSpace.touch, ArahSpace.touch),
          tapTargetSize: MaterialTapTargetSize.shrinkWrap,
          foregroundColor: colors.onSurface,
        ),
      ),
      // `Btn kind="primary"`. O Material não pinta degradê: usamos o meio do
      // `T.greenGrad`. Para o degradê com brilho, ArahButton.
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          minimumSize: const Size(64, ArahSpace.touch),
          padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 18),
          backgroundColor: isDark ? _greenMid : colors.primary,
          foregroundColor: ArahColors.onAccent,
          disabledBackgroundColor: line,
          disabledForegroundColor: colors.onSurfaceSubtle,
          textStyle: ArahType.button,
          elevation: 0,
          shape: _buttonShape,
        ),
      ),
      elevatedButtonTheme: ElevatedButtonThemeData(
        style: ElevatedButton.styleFrom(
          minimumSize: const Size(64, ArahSpace.touch),
          padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 18),
          backgroundColor: isDark ? _greenMid : colors.primary,
          foregroundColor: ArahColors.onAccent,
          textStyle: ArahType.button,
          elevation: 0,
          shape: _buttonShape,
        ),
      ),
      // `Btn kind="secondary"`.
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          minimumSize: const Size(64, ArahSpace.touch),
          padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 18),
          foregroundColor: colors.onSurface,
          side: BorderSide(color: lineHi),
          textStyle: ArahType.button,
          shape: _buttonShape,
        ),
      ),
      // `Btn kind="ghost"`.
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          minimumSize: const Size(48, ArahSpace.touch),
          padding: const EdgeInsets.symmetric(horizontal: 14),
          foregroundColor: colors.primary,
          textStyle: ArahType.button.copyWith(fontSize: 14),
          shape: _buttonShape,
        ),
      ),
      // `jInput`: fundo cardFlat, borda fina, raio 14, Geist 15.
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: isDark ? ArahColors.card : colors.surfaceContainer,
        border: _inputBorder(line),
        enabledBorder: _inputBorder(line),
        focusedBorder: _inputBorder(colors.primary),
        errorBorder: _inputBorder(colors.error),
        focusedErrorBorder: _inputBorder(colors.error),
        disabledBorder: _inputBorder(line),
        contentPadding:
            const EdgeInsets.symmetric(vertical: 14, horizontal: 16),
        labelStyle: textTheme.bodyMedium,
        floatingLabelStyle: ArahType.label.copyWith(color: colors.primary),
        hintStyle: ArahType.bodyLg.copyWith(color: colors.onSurfaceSubtle),
        helperStyle: textTheme.labelSmall,
        errorStyle: ArahType.caption.copyWith(color: colors.error),
        prefixIconColor: colors.onSurfaceVariant,
        suffixIconColor: colors.onSurfaceVariant,
      ),
      textSelectionTheme: TextSelectionThemeData(
        cursorColor: colors.primary,
        selectionColor: colors.accentSubtle,
        selectionHandleColor: colors.primary,
      ),
      // `Chip`: pílula transparente com borda fina; ativo = fundo "dim".
      chipTheme: ChipThemeData(
        backgroundColor: Colors.transparent,
        selectedColor: isDark ? ArahColors.canopyDim : colors.accentSubtle,
        disabledColor: Colors.transparent,
        checkmarkColor: colors.primary,
        labelStyle: ArahType.chip.copyWith(color: colors.onSurfaceVariant),
        secondaryLabelStyle: ArahType.chip.copyWith(color: colors.primary),
        padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
        side: WidgetStateBorderSide.resolveWith(
          (states) => BorderSide(
            color: states.contains(WidgetState.selected)
                ? Colors.transparent
                : line,
          ),
        ),
        shape: const StadiumBorder(),
        showCheckmark: false,
      ),
      segmentedButtonTheme: SegmentedButtonThemeData(
        style: ButtonStyle(
          textStyle: WidgetStatePropertyAll(ArahType.chip),
          side: WidgetStatePropertyAll(BorderSide(color: line)),
          backgroundColor: WidgetStateProperty.resolveWith(
            (states) => states.contains(WidgetState.selected)
                ? (isDark ? ArahColors.canopyDim : colors.accentSubtle)
                : Colors.transparent,
          ),
          foregroundColor: WidgetStateProperty.resolveWith(
            (states) => states.contains(WidgetState.selected)
                ? colors.primary
                : colors.onSurfaceVariant,
          ),
        ),
      ),
      tabBarTheme: TabBarThemeData(
        labelColor: colors.primary,
        unselectedLabelColor: colors.onSurfaceVariant,
        labelStyle: ArahType.chip.withWeight(FontWeight.w600),
        unselectedLabelStyle: ArahType.chip,
        indicatorColor: colors.primary,
        indicatorSize: TabBarIndicatorSize.label,
        dividerColor: line,
        overlayColor: const WidgetStatePropertyAll(Colors.transparent),
      ),
      floatingActionButtonTheme: FloatingActionButtonThemeData(
        backgroundColor: isDark ? _greenMid : colors.primary,
        foregroundColor: ArahColors.onAccent,
        elevation: 0,
        highlightElevation: 0,
        extendedTextStyle: ArahType.button,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(ArahRadius.tile),
        ),
      ),
      switchTheme: SwitchThemeData(
        thumbColor: WidgetStateProperty.resolveWith(
          (states) => states.contains(WidgetState.selected)
              ? ArahColors.onAccent
              : colors.onSurfaceVariant,
        ),
        trackColor: WidgetStateProperty.resolveWith(
          (states) => states.contains(WidgetState.selected)
              ? colors.primary
              : (isDark ? ArahColors.card : colors.surfaceContainer),
        ),
        trackOutlineColor: WidgetStatePropertyAll(line),
      ),
      checkboxTheme: CheckboxThemeData(
        fillColor: WidgetStateProperty.resolveWith(
          (states) => states.contains(WidgetState.selected)
              ? colors.primary
              : Colors.transparent,
        ),
        checkColor: const WidgetStatePropertyAll(ArahColors.onAccent),
        side: BorderSide(color: lineHi, width: 1.5),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(5)),
      ),
      radioTheme: RadioThemeData(
        fillColor: WidgetStateProperty.resolveWith(
          (states) => states.contains(WidgetState.selected)
              ? colors.primary
              : colors.onSurfaceSubtle,
        ),
      ),
      progressIndicatorTheme: ProgressIndicatorThemeData(
        color: colors.primary,
        linearTrackColor: line,
        circularTrackColor: line,
      ),
      dialogTheme: DialogThemeData(
        backgroundColor: isDark ? ArahColors.cardHi : colors.glassBackground,
        surfaceTintColor: Colors.transparent,
        titleTextStyle: textTheme.titleLarge,
        contentTextStyle: textTheme.bodyMedium,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(ArahRadius.sheet),
          side: BorderSide(color: lineHi),
        ),
      ),
      bottomSheetTheme: BottomSheetThemeData(
        backgroundColor: isDark ? ArahColors.surface : colors.glassBackground,
        surfaceTintColor: Colors.transparent,
        showDragHandle: false,
        shape: RoundedRectangleBorder(
          borderRadius: const BorderRadius.vertical(
            top: Radius.circular(ArahRadius.sheet),
          ),
          side: BorderSide(color: line),
        ),
      ),
      popupMenuTheme: PopupMenuThemeData(
        color: isDark ? ArahColors.cardHi : colors.surfaceContainer,
        surfaceTintColor: Colors.transparent,
        textStyle: textTheme.bodyLarge,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(ArahRadius.button),
          side: BorderSide(color: line),
        ),
      ),
      dropdownMenuTheme: DropdownMenuThemeData(
        textStyle: textTheme.bodyLarge,
        menuStyle: MenuStyle(
          backgroundColor: WidgetStatePropertyAll(
              isDark ? ArahColors.cardHi : colors.surfaceContainer),
          shape: WidgetStatePropertyAll(
            RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(ArahRadius.button),
              side: BorderSide(color: line),
            ),
          ),
        ),
      ),
      tooltipTheme: TooltipThemeData(
        decoration: BoxDecoration(
          color: isDark ? ArahColors.cardHi : colors.onSurface,
          borderRadius: BorderRadius.circular(ArahRadius.xs),
          border: Border.all(color: lineHi),
        ),
        textStyle: ArahType.caption.copyWith(color: ArahColors.fg),
      ),
    );
  }

  /// Meio do `T.greenGrad` (#93D29C → #6FB98C), para widgets do Material que
  /// não pintam degradê.
  static const Color _greenMid = Color(0xFF81C594);

  static const OutlinedBorder _buttonShape = RoundedRectangleBorder(
    borderRadius: BorderRadius.all(Radius.circular(ArahRadius.button)),
  );

  static OutlineInputBorder _inputBorder(Color color) => OutlineInputBorder(
        borderRadius: BorderRadius.circular(ArahRadius.input),
        borderSide: BorderSide(color: color),
      );

  static ThemeData get light => _baseTheme(Brightness.light);

  static ThemeData get dark => _baseTheme(Brightness.dark);
}
