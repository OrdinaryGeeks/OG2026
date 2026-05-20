import 'dart:io';
import 'dart:typed_data';
import 'dart:ui' as ui;
import 'package:flutter/material.dart';
import '../models/models.dart';

class ColorSamplerScreen extends StatefulWidget {
  final String imagePath;
  const ColorSamplerScreen({super.key, required this.imagePath});

  @override
  State<ColorSamplerScreen> createState() => _ColorSamplerScreenState();
}

class _ColorSamplerScreenState extends State<ColorSamplerScreen> {
  ui.Image? _uiImage;
  ByteData? _byteData;
  final TransformationController _transformCtrl = TransformationController();
  Color? _pickedColor;
  Offset? _pickedPos;
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _loadImage();
  }

  Future<void> _loadImage() async {
    final bytes = await File(widget.imagePath).readAsBytes();
    final codec = await ui.instantiateImageCodec(bytes);
    final frame = await codec.getNextFrame();
    final image = frame.image;
    final data = await image.toByteData(format: ui.ImageByteFormat.rawRgba);
    setState(() {
      _uiImage = image;
      _byteData = data;
      _loading = false;
    });
  }

  Color _getPixelColor(Offset localPos, Size displaySize) {
    if (_uiImage == null || _byteData == null) return Colors.transparent;

    final imgW = _uiImage!.width;
    final imgH = _uiImage!.height;

    // Convert display coordinates to image coordinates
    final scaleX = imgW / displaySize.width;
    final scaleY = imgH / displaySize.height;
    final scale = scaleX > scaleY ? scaleX : scaleY;

    final renderW = imgW / scale;
    final renderH = imgH / scale;
    final offsetX = (displaySize.width - renderW) / 2;
    final offsetY = (displaySize.height - renderH) / 2;

    final imgX = ((localPos.dx - offsetX) * scale).round().clamp(0, imgW - 1);
    final imgY = ((localPos.dy - offsetY) * scale).round().clamp(0, imgH - 1);

    final pixelIndex = (imgY * imgW + imgX) * 4;
    if (pixelIndex < 0 || pixelIndex + 3 >= _byteData!.lengthInBytes) {
      return Colors.transparent;
    }

    final r = _byteData!.getUint8(pixelIndex);
    final g = _byteData!.getUint8(pixelIndex + 1);
    final b = _byteData!.getUint8(pixelIndex + 2);

    return Color.fromARGB(255, r, g, b);
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Sample Color'),
        actions: [
          if (_pickedColor != null)
            TextButton(
              onPressed: () {
                Navigator.pop(
                  context,
                  ColorTag(
                    r: _pickedColor!.red,
                    g: _pickedColor!.green,
                    b: _pickedColor!.blue,
                  ),
                );
              },
              child: const Text('Confirm',
                  style: TextStyle(color: Colors.white)),
            ),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : SafeArea(
              child: Column(
              children: [
                // Instructions
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                  color: const Color(0xFF2D2926).withOpacity(0.05),
                  child: Row(
                    children: [
                      const Icon(Icons.touch_app, size: 18),
                      const SizedBox(width: 8),
                      const Expanded(
                        child: Text(
                          'Pinch to zoom, drag to scroll, tap a pixel to pick its color',
                          style: TextStyle(fontSize: 12),
                        ),
                      ),
                    ],
                  ),
                ),
                // Image with interactive viewer
                Expanded(
                  child: LayoutBuilder(
                    builder: (ctx, constraints) {
                      return GestureDetector(
                        onTapDown: (details) {
                          final matrix = _transformCtrl.value;
                          final inverse = Matrix4.copy(matrix)..invert();
                          final localPos =
                              MatrixUtils.transformPoint(
                                  inverse, details.localPosition);

                          final color = _getPixelColor(
                            localPos,
                            Size(constraints.maxWidth, constraints.maxHeight),
                          );
                          setState(() {
                            _pickedColor = color;
                            _pickedPos = details.localPosition;
                          });
                        },
                        child: InteractiveViewer(
                          transformationController: _transformCtrl,
                          minScale: 1.0,
                          maxScale: 10.0,
                          child: Image.file(
                            File(widget.imagePath),
                            fit: BoxFit.contain,
                            width: constraints.maxWidth,
                            height: constraints.maxHeight,
                          ),
                        ),
                      );
                    },
                  ),
                ),
                // Picked color preview
                if (_pickedColor != null)
                  Container(
                    padding: const EdgeInsets.fromLTRB(16, 16, 16, 20),
                    decoration: BoxDecoration(
                      color: Colors.white,
                      boxShadow: [
                        BoxShadow(
                          color: Colors.black.withOpacity(0.1),
                          blurRadius: 8,
                          offset: const Offset(0, -2),
                        ),
                      ],
                    ),
                    child: Row(
                      children: [
                        Container(
                          width: 48,
                          height: 48,
                          decoration: BoxDecoration(
                            color: _pickedColor,
                            borderRadius: BorderRadius.circular(12),
                            border: Border.all(color: Colors.black26),
                          ),
                        ),
                        const SizedBox(width: 16),
                        Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            const Text('Selected Color',
                                style:
                                    TextStyle(fontWeight: FontWeight.w600)),
                            Text(
                              'R: ${_pickedColor!.red}  G: ${_pickedColor!.green}  B: ${_pickedColor!.blue}',
                              style: TextStyle(
                                  fontSize: 13, color: Colors.grey.shade600),
                            ),
                          ],
                        ),
                        const Spacer(),
                        ElevatedButton(
                          onPressed: () {
                            Navigator.pop(
                              context,
                              ColorTag(
                                r: _pickedColor!.red,
                                g: _pickedColor!.green,
                                b: _pickedColor!.blue,
                              ),
                            );
                          },
                          style: ElevatedButton.styleFrom(
                            backgroundColor: const Color(0xFFD4A373),
                          ),
                          child: const Text('Use Color'),
                        ),
                      ],
                    ),
                  ),
              ],
            ),
          ),
    );
  }

  @override
  void dispose() {
    _transformCtrl.dispose();
    super.dispose();
  }
}
