import 'dart:io';
import 'package:google_mlkit_text_recognition/google_mlkit_text_recognition.dart';

class PriceTagOcrResult {
  final double? price;
  final double? originalPrice;
  final String rawText;
  final List<String> candidates;
  PriceTagOcrResult({
    required this.rawText,
    required this.candidates,
    this.price,
    this.originalPrice,
  });
}

/// Runs ML Kit text recognition on a photo and extracts the best price
/// candidate. Heuristics:
///  - Pick the *largest* dollar-formatted number visible (price tags use
///    big numbers for the current price)
///  - If we see two distinct prices, the lower is the current and the
///    higher is treated as "original" (strikethrough).
class PriceTagOcr {
  static final _recognizer = TextRecognizer(script: TextRecognitionScript.latin);

  static Future<PriceTagOcrResult> analyze(File image) async {
    final input = InputImage.fromFile(image);
    final result = await _recognizer.processImage(input);

    final candidates = <String>[];
    final numbers = <_PriceCandidate>[];

    for (final block in result.blocks) {
      for (final line in block.lines) {
        final text = line.text.trim();
        if (text.isEmpty) continue;

        // Find dollar-formatted numbers like $12.99, 12.99, 1,299.99
        final matches = RegExp(r'\$?\s*([0-9]{1,4}(?:[.,][0-9]{2,3})?(?:\.[0-9]{2})?)')
            .allMatches(text);
        for (final m in matches) {
          final raw = m.group(1);
          if (raw == null) continue;
          final cleaned = raw.replaceAll(',', '');
          final v = double.tryParse(cleaned);
          if (v == null || v < 0.5 || v > 100000) continue; // sanity range
          // Use the visible glyph height as a proxy for "biggest number"
          final h = line.boundingBox.height;
          candidates.add('${m.group(0)} (h=${h.toStringAsFixed(0)})');
          numbers.add(_PriceCandidate(v, h, text));
        }
      }
    }

    if (numbers.isEmpty) {
      return PriceTagOcrResult(rawText: result.text, candidates: candidates);
    }

    // Sort by height descending (biggest text first)
    numbers.sort((a, b) => b.height.compareTo(a.height));
    final headline = numbers.first;

    // Look for a second distinct price (likely the strikethrough original)
    double? original;
    for (final n in numbers) {
      if (n.value != headline.value && n.value > headline.value && n.value < headline.value * 5) {
        original = n.value;
        break;
      }
    }

    return PriceTagOcrResult(
      rawText: result.text,
      candidates: candidates,
      price: headline.value,
      originalPrice: original,
    );
  }

  static void dispose() {
    _recognizer.close();
  }
}

class _PriceCandidate {
  final double value;
  final double height;
  final String lineText;
  _PriceCandidate(this.value, this.height, this.lineText);
}
