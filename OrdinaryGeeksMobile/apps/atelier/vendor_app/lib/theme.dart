import 'package:flutter/material.dart';
import 'package:google_fonts/google_fonts.dart';

class AppTheme {
  static const cream = Color(0xFFF5F0E6);
  static const creamDeep = Color(0xFFEDE6D5);
  static const ink = Color(0xFF1A1A1A);
  static const inkSoft = Color(0xFF3A3A3A);
  static const muted = Color(0xFF8A8275);
  static const accent = Color(0xFFC89968);
  static const pendingBg = Color(0xFFF4EAD8);
  static const pendingText = Color(0xFF7A5A1A);
  static const declinedBg = Color(0xFFE8D8D4);
  static const declinedText = Color(0xFF7A2A1A);

  static TextStyle serif({
    double size = 16,
    FontWeight weight = FontWeight.w400,
    FontStyle style = FontStyle.normal,
    Color color = ink,
    double letterSpacing = 0,
    double? height,
  }) =>
      GoogleFonts.fraunces(
        fontSize: size,
        fontWeight: weight,
        fontStyle: style,
        color: color,
        letterSpacing: letterSpacing,
        height: height,
      );

  static TextStyle sans({
    double size = 14,
    FontWeight weight = FontWeight.w400,
    Color color = ink,
    double letterSpacing = 0,
    double? height,
  }) =>
      GoogleFonts.dmSans(
        fontSize: size,
        fontWeight: weight,
        color: color,
        letterSpacing: letterSpacing,
        height: height,
      );

  static TextStyle mono({
    double size = 11,
    FontWeight weight = FontWeight.w400,
    Color color = muted,
    double letterSpacing = 1.2,
  }) =>
      GoogleFonts.jetBrainsMono(
        fontSize: size,
        fontWeight: weight,
        color: color,
        letterSpacing: letterSpacing,
      );

  static ThemeData theme() {
    return ThemeData(
      useMaterial3: true,
      scaffoldBackgroundColor: cream,
      colorScheme: const ColorScheme.light(
        primary: ink,
        secondary: accent,
        surface: cream,
        onPrimary: cream,
        onSurface: ink,
      ),
      textTheme: GoogleFonts.dmSansTextTheme().apply(
        bodyColor: ink,
        displayColor: ink,
      ),
      appBarTheme: const AppBarTheme(
        backgroundColor: cream,
        elevation: 0,
        scrolledUnderElevation: 0,
        surfaceTintColor: Colors.transparent,
        iconTheme: IconThemeData(color: ink),
      ),
      splashFactory: InkRipple.splashFactory,
    );
  }

  static IconData iconFromKey(String key) => switch (key) {
        'scissors' => Icons.content_cut,
        'spa' => Icons.spa_outlined,
        'sparkles' => Icons.auto_awesome_outlined,
        _ => Icons.storefront_outlined,
      };

  static Color colorFromHex(String hex) {
    final clean = hex.replaceFirst('#', '');
    return Color(int.parse('FF$clean', radix: 16));
  }
}
