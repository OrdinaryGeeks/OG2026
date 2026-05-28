/// Wire format mirrors the .NET API's camelCase JSON exactly (see
/// `OrdinaryGeeks.TLife.Dtos.ProgressPhotoResponse`).
///
/// `viewUrl` is a short-lived signed R2 URL — the server re-issues it on
/// every fetch with ~15 minute TTL, so the UI should never persist it.
class ProgressPhoto {
  final int progressPhotoId;
  final String objectKey;
  final String? pose;
  final double? bodyweightLbs;
  final String? notes;
  final int? width;
  final int? height;
  final int? sizeBytes;
  final String? contentType;
  final DateTime? capturedAt;
  final DateTime createdAt;
  final String viewUrl;
  final DateTime viewUrlExpiresAt;

  const ProgressPhoto({
    required this.progressPhotoId,
    required this.objectKey,
    required this.pose,
    required this.bodyweightLbs,
    required this.notes,
    required this.width,
    required this.height,
    required this.sizeBytes,
    required this.contentType,
    required this.capturedAt,
    required this.createdAt,
    required this.viewUrl,
    required this.viewUrlExpiresAt,
  });

  factory ProgressPhoto.fromJson(Map<String, dynamic> j) => ProgressPhoto(
        progressPhotoId: (j['progressPhotoId'] as num).toInt(),
        objectKey: j['objectKey'] as String,
        pose: j['pose'] as String?,
        bodyweightLbs: (j['bodyweightLbs'] as num?)?.toDouble(),
        notes: j['notes'] as String?,
        width: (j['width'] as num?)?.toInt(),
        height: (j['height'] as num?)?.toInt(),
        sizeBytes: (j['sizeBytes'] as num?)?.toInt(),
        contentType: j['contentType'] as String?,
        capturedAt: j['capturedAt'] == null
            ? null
            : DateTime.parse(j['capturedAt'] as String),
        createdAt: DateTime.parse(j['createdAt'] as String),
        viewUrl: j['viewUrl'] as String,
        viewUrlExpiresAt: DateTime.parse(j['viewUrlExpiresAt'] as String),
      );
}

class CreateUploadUrlResponse {
  final int progressPhotoId;
  final String objectKey;
  final String uploadUrl;
  final String uploadMethod;
  final DateTime expiresAt;

  const CreateUploadUrlResponse({
    required this.progressPhotoId,
    required this.objectKey,
    required this.uploadUrl,
    required this.uploadMethod,
    required this.expiresAt,
  });

  factory CreateUploadUrlResponse.fromJson(Map<String, dynamic> j) =>
      CreateUploadUrlResponse(
        progressPhotoId: (j['progressPhotoId'] as num).toInt(),
        objectKey: j['objectKey'] as String,
        uploadUrl: j['uploadUrl'] as String,
        uploadMethod: j['uploadMethod'] as String,
        expiresAt: DateTime.parse(j['expiresAt'] as String),
      );
}
