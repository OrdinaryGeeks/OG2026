import 'dart:io';
import 'package:flutter/material.dart';
import 'package:geolocator/geolocator.dart';
import 'package:image_picker/image_picker.dart';
import '../models/models.dart';
import '../services/api_client.dart';
import '../services/auth_service.dart';
import '../services/local_photo_store.dart';
import '../services/pending_submission_queue.dart';
import '../services/price_tag_ocr.dart';
import '../widgets/verdict_card.dart';
import 'barcode_scanner_screen.dart';

class SubmitPriceScreen extends StatefulWidget {
  final AuthService auth;
  final bool defaultOnline;
  const SubmitPriceScreen({super.key, required this.auth, this.defaultOnline = false});

  @override
  State<SubmitPriceScreen> createState() => _SubmitPriceScreenState();
}

class _SubmitPriceScreenState extends State<SubmitPriceScreen> {
  late final ApiClient _api = ApiClient(widget.auth);
  final _formKey = GlobalKey<FormState>();

  final _itemName = TextEditingController();
  final _brand = TextEditingController();
  final _retailerName = TextEditingController();
  final _url = TextEditingController();
  final _price = TextEditingController();
  final _originalPrice = TextEditingController();
  final _saleLabel = TextEditingController();

  late SourceType _sourceType = widget.defaultOnline ? SourceType.online : SourceType.physical;
  bool _isAdvertisedSale = false;
  bool _shareSubmissionPhotoPublicly = false;
  bool _busy = false;
  PriceEntryResponse? _result;

  File? _photoFile;
  String? _photoLocalRef;
  Position? _location;
  String? _scannedBarcode;

  @override
  void dispose() {
    for (final c in [_itemName, _brand, _retailerName, _url, _price, _originalPrice, _saleLabel]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _capturePhoto() async {
    final picker = ImagePicker();
    final picked = await picker.pickImage(source: ImageSource.camera, imageQuality: 80);
    if (picked == null) return;

    final saved = await LocalPhotoStore.save(File(picked.path));
    setState(() {
      _photoFile = saved.file;
      _photoLocalRef = saved.localRef;
    });

    // Try OCR in the background. If we extract a price and the field is empty,
    // pre-fill it. Show a snackbar either way so the user knows it happened.
    if (!mounted) return;
    final messenger = ScaffoldMessenger.of(context);
    messenger.showSnackBar(const SnackBar(
      content: Text('Reading price from photo…'),
      duration: Duration(seconds: 1),
    ));
    try {
      final ocr = await PriceTagOcr.analyze(saved.file);
      if (!mounted) return;
      if (ocr.price != null) {
        setState(() {
          if (_price.text.isEmpty) _price.text = ocr.price!.toStringAsFixed(2);
          if (ocr.originalPrice != null && _originalPrice.text.isEmpty) {
            _originalPrice.text = ocr.originalPrice!.toStringAsFixed(2);
            _isAdvertisedSale = true;
          }
        });
        messenger.showSnackBar(SnackBar(
          content: Text('Found price: \$${ocr.price!.toStringAsFixed(2)}'
              '${ocr.originalPrice != null ? " (was \$${ocr.originalPrice!.toStringAsFixed(2)})" : ""}'),
        ));
      }
    } catch (_) {
      // OCR is best-effort — user can still type the price
    }
  }

  Future<void> _scanBarcode() async {
    final code = await Navigator.push<String>(
      context,
      MaterialPageRoute(builder: (_) => const BarcodeScannerScreen()),
    );
    if (code == null || !mounted) return;

    // Look up the item by barcode
    try {
      final matches = await _api.searchItems(barcode: code);
      if (matches.isNotEmpty) {
        final m = matches.first;
        setState(() {
          _itemName.text = m.canonicalName;
          if (m.brand != null) _brand.text = m.brand!;
        });
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Matched: ${m.canonicalName}')),
          );
        }
      } else {
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Barcode $code — no match yet. Fill in the details to create it.')),
          );
        }
        _scannedBarcode = code;
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Lookup failed: $e')),
        );
      }
    }
  }

  Future<void> _captureLocation() async {
    if (_sourceType != SourceType.physical) return;
    try {
      final perm = await Geolocator.checkPermission();
      if (perm == LocationPermission.denied) {
        final r = await Geolocator.requestPermission();
        if (r == LocationPermission.denied || r == LocationPermission.deniedForever) return;
      }
      final pos = await Geolocator.getCurrentPosition();
      setState(() => _location = pos);
    } catch (_) {/* silent */}
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() { _busy = true; _result = null; });

    // Snapshot the form into a queue entry first. If the network/server
    // call below fails, the queue retains the submission so the user can
    // retry from the home screen's Upload button without re-filling the
    // form. On success we remove the queue entry.
    final observedAt = DateTime.now();
    final pending = PendingSubmission(
      id: '',
      itemName: _itemName.text.trim(),
      retailerName: _retailerName.text.trim(),
      brand: _brand.text.trim().isEmpty ? null : _brand.text.trim(),
      url: _sourceType == SourceType.online
          ? (_url.text.trim().isEmpty ? null : _url.text.trim())
          : null,
      sourceType: _sourceType,
      price: double.parse(_price.text),
      originalPrice: _originalPrice.text.isEmpty
          ? null
          : double.tryParse(_originalPrice.text),
      isAdvertisedSale: _isAdvertisedSale,
      saleLabel: _saleLabel.text.trim().isEmpty
          ? null
          : _saleLabel.text.trim(),
      scannedBarcode: _scannedBarcode,
      localPhotoRef: _photoLocalRef,
      sharePhotoPublicly: _shareSubmissionPhotoPublicly,
      latitude: _location?.latitude,
      longitude: _location?.longitude,
      observedAt: observedAt,
      queuedAt: DateTime.now(),
    );

    String? queueId;
    try {
      queueId = await PendingSubmissionQueue.instance.enqueue(pending);
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(
          content: Text('Could not save submission locally: $e'),
          backgroundColor: const Color(0xFFD9322F),
        ));
        setState(() => _busy = false);
      }
      return;
    }

    try {
      // 1. Find or create item by name
      ItemResponse item;
      final search = await _api.searchItems(q: pending.itemName);
      final existingMatch = search.firstWhere(
        (i) => i.canonicalName.toLowerCase() == pending.itemName.toLowerCase(),
        orElse: () => ItemResponse(itemId: 0, slug: '', canonicalName: ''),
      );
      if (existingMatch.itemId != 0) {
        item = existingMatch;
      } else {
        item = await _api.createItem(CreateItemRequest(
          canonicalName: pending.itemName,
          brand: pending.brand,
          barcode: pending.scannedBarcode,
        ));
      }

      // 2. Optionally upload the photo (only if user opted in)
      String? publicUrl;
      if (pending.sharePhotoPublicly && _photoFile != null) {
        publicUrl = await _api.uploadPhoto(item.itemId, _photoFile!);
      }

      // 3. Submit the price entry
      final source = SourceDto(
        retailerName: pending.retailerName,
        sourceType: pending.sourceType,
        url: pending.url,
        latitude: pending.latitude,
        longitude: pending.longitude,
      );

      final result = await _api.submitPrice(item.itemId, CreatePriceEntryRequest(
        price: pending.price,
        originalPrice: pending.originalPrice,
        isAdvertisedSale: pending.isAdvertisedSale,
        saleLabel: pending.saleLabel,
        observedAt: pending.observedAt,
        localPhotoRef: pending.localPhotoRef,
        photoUrl: publicUrl,
        photoIsPublic: publicUrl != null,
        source: source,
      ));

      // Made it to the server — drop the queue entry.
      await PendingSubmissionQueue.instance.remove(queueId);
      setState(() => _result = result);
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(
          content: Text('Saved offline — retry from the home screen. '
              '${e.toString().replaceFirst('Exception: ', '')}'),
          backgroundColor: const Color(0xFFD9322F),
        ));
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Submit a price')),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (_result != null) ...[
                VerdictCard(detection: _result!.detection!),
                const SizedBox(height: 16),
                FilledButton(
                  onPressed: () => Navigator.pop(context),
                  child: const Text('Done'),
                ),
                const SizedBox(height: 24),
                const Divider(),
                const SizedBox(height: 16),
              ],
              SegmentedButton<SourceType>(
                segments: const [
                  ButtonSegment(value: SourceType.physical, icon: Icon(Icons.storefront), label: Text('In store')),
                  ButtonSegment(value: SourceType.online, icon: Icon(Icons.language), label: Text('Online')),
                ],
                selected: {_sourceType},
                onSelectionChanged: (s) {
                  setState(() => _sourceType = s.first);
                  if (_sourceType == SourceType.physical) _captureLocation();
                },
              ),
              const SizedBox(height: 12),
              OutlinedButton.icon(
                onPressed: _scanBarcode,
                icon: const Icon(Icons.qr_code_scanner),
                label: const Text('Scan barcode'),
              ),
              const SizedBox(height: 16),
              _field(_itemName, 'What is the item?', hint: 'e.g. Sony WH-1000XM5 Headphones', required: true),
              _field(_brand, 'Brand (optional)'),
              _field(_retailerName, 'Retailer', hint: 'Best Buy, Amazon, Target…', required: true),
              if (_sourceType == SourceType.online)
                _field(_url, 'Product URL', hint: 'https://…', keyboardType: TextInputType.url),
              const SizedBox(height: 8),
              Row(children: [
                Expanded(child: _field(_price, 'Current price', prefix: '\$', keyboardType: const TextInputType.numberWithOptions(decimal: true), required: true)),
                const SizedBox(width: 12),
                Expanded(child: _field(_originalPrice, 'Was-price (if shown)', prefix: '\$', keyboardType: const TextInputType.numberWithOptions(decimal: true))),
              ]),
              SwitchListTile(
                title: const Text('Advertised as a sale'),
                subtitle: const Text('Tag, sticker, or label says it\'s a discount'),
                value: _isAdvertisedSale,
                onChanged: (v) => setState(() => _isAdvertisedSale = v),
                contentPadding: EdgeInsets.zero,
              ),
              if (_isAdvertisedSale)
                _field(_saleLabel, 'Sale label (optional)', hint: 'e.g. Black Friday Doorbuster'),

              const SizedBox(height: 16),
              const Text('Photo of the price tag', style: TextStyle(fontWeight: FontWeight.w600)),
              const SizedBox(height: 8),
              if (_photoFile != null)
                ClipRRect(
                  borderRadius: BorderRadius.circular(8),
                  child: Image.file(_photoFile!, height: 200, fit: BoxFit.cover, width: double.infinity),
                ),
              const SizedBox(height: 8),
              OutlinedButton.icon(
                onPressed: _capturePhoto,
                icon: const Icon(Icons.camera_alt),
                label: Text(_photoFile == null ? 'Take photo' : 'Replace photo'),
              ),
              if (_photoFile != null) ...[
                const SizedBox(height: 4),
                const Text(
                  'Photo is saved on your device only.',
                  style: TextStyle(fontSize: 12, color: Colors.black54),
                ),
                CheckboxListTile(
                  contentPadding: EdgeInsets.zero,
                  controlAffinity: ListTileControlAffinity.leading,
                  value: _shareSubmissionPhotoPublicly,
                  onChanged: (v) => setState(() => _shareSubmissionPhotoPublicly = v ?? false),
                  title: const Text('Share this photo as evidence'),
                  subtitle: const Text(
                    'Other users will see this photo on the public price history page. '
                    'Your account name is not shown.',
                    style: TextStyle(fontSize: 12),
                  ),
                ),
              ],

              const SizedBox(height: 24),
              FilledButton(
                onPressed: _busy ? null : _submit,
                style: FilledButton.styleFrom(padding: const EdgeInsets.symmetric(vertical: 16)),
                child: _busy
                    ? const SizedBox(width: 22, height: 22, child: CircularProgressIndicator(strokeWidth: 2.5, color: Colors.white))
                    : const Text('Verify this price', style: TextStyle(fontSize: 16)),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _field(TextEditingController c, String label,
      {String? hint, String? prefix, TextInputType? keyboardType, bool required = false}) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: TextFormField(
        controller: c,
        keyboardType: keyboardType,
        decoration: InputDecoration(
          labelText: label,
          hintText: hint,
          prefixText: prefix,
          border: const OutlineInputBorder(),
        ),
        validator: required
            ? (v) => (v == null || v.trim().isEmpty) ? 'Required' : null
            : null,
      ),
    );
  }
}
