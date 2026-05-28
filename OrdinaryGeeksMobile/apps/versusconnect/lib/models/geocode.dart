class GeocodeMatch {
  GeocodeMatch({
    required this.displayName,
    required this.latitude,
    required this.longitude,
  });

  /// Free-form label suitable for showing in a picker — for OSM/Nominatim
  /// this is the comma-joined full address (e.g. "10 Downing St, …, UK").
  final String displayName;
  final double latitude;
  final double longitude;

  factory GeocodeMatch.fromJson(Map<String, dynamic> j) => GeocodeMatch(
        displayName: j['displayName'] as String,
        latitude: (j['latitude'] as num).toDouble(),
        longitude: (j['longitude'] as num).toDouble(),
      );
}
