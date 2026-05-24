class DocumentSummary {
  DocumentSummary({
    required this.id,
    required this.description,
    required this.contentType,
    required this.sizeBytes,
    required this.hasPassword,
    required this.createdAt,
    this.fileName,
  });

  final int id;
  final String description;
  final String contentType;
  final String? fileName;
  final int sizeBytes;
  final bool hasPassword;
  final DateTime createdAt;

  factory DocumentSummary.fromJson(Map<String, dynamic> j) => DocumentSummary(
        id: (j['id'] as num).toInt(),
        description: j['description'] as String,
        contentType: j['contentType'] as String,
        fileName: j['fileName'] as String?,
        sizeBytes: (j['sizeBytes'] as num).toInt(),
        hasPassword: j['hasPassword'] as bool,
        createdAt: DateTime.parse(j['createdAt'] as String),
      );
}
