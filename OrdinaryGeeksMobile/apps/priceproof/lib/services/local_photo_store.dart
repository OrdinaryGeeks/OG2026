import 'dart:io';
import 'package:path_provider/path_provider.dart';
import 'package:uuid/uuid.dart';

/// Photos are kept on-device by default. We store them in the app's
/// documents directory under a UUID, and only that UUID (LocalPhotoRef)
/// is sent to the server. If the user opts in to share a specific photo,
/// the file is uploaded separately and a public URL is returned.
class LocalPhotoStore {
  static const _uuid = Uuid();

  static Future<({String localRef, File file})> save(File source) async {
    final dir = await getApplicationDocumentsDirectory();
    final photosDir = Directory('${dir.path}/priceproof/photos');
    if (!await photosDir.exists()) await photosDir.create(recursive: true);

    final ref = _uuid.v4();
    final ext = source.path.split('.').last;
    final dest = File('${photosDir.path}/$ref.$ext');
    await source.copy(dest.path);
    return (localRef: ref, file: dest);
  }

  static Future<File?> resolve(String localRef) async {
    final dir = await getApplicationDocumentsDirectory();
    final photosDir = Directory('${dir.path}/priceproof/photos');
    if (!await photosDir.exists()) return null;
    final files = photosDir.listSync().whereType<File>();
    for (final f in files) {
      final name = f.path.split('/').last.split('.').first;
      if (name == localRef) return f;
    }
    return null;
  }
}
