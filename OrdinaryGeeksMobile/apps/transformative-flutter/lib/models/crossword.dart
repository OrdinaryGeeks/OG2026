/// DTOs for crosswords. Admin builder is web-only — Flutter only
/// supports browse + play.

class CrosswordPuzzleSummary {
  final String id;
  final String name;
  final String description;
  final String category;
  final int difficulty;
  final int gridSize;
  final int entryCount;
  final DateTime createdAt;
  final bool completed;
  final int? bestDurationMs;

  const CrosswordPuzzleSummary({
    required this.id,
    required this.name,
    required this.description,
    required this.category,
    required this.difficulty,
    required this.gridSize,
    required this.entryCount,
    required this.createdAt,
    required this.completed,
    required this.bestDurationMs,
  });

  factory CrosswordPuzzleSummary.fromJson(Map<String, dynamic> j) =>
      CrosswordPuzzleSummary(
        id: j['id'] as String,
        name: j['name'] as String,
        description: (j['description'] ?? '') as String,
        category: (j['category'] ?? 'general') as String,
        difficulty: (j['difficulty'] as num).toInt(),
        gridSize: (j['gridSize'] as num).toInt(),
        entryCount: (j['entryCount'] as num).toInt(),
        createdAt: DateTime.parse(j['createdAt'] as String),
        completed: (j['completed'] as bool?) ?? false,
        bestDurationMs: (j['bestDurationMs'] as num?)?.toInt(),
      );
}

class CrosswordClue {
  final int number;
  /// "across" | "down"
  final String direction;
  final String clue;
  final int length;
  final int startRow;
  final int startCol;

  const CrosswordClue({
    required this.number,
    required this.direction,
    required this.clue,
    required this.length,
    required this.startRow,
    required this.startCol,
  });

  factory CrosswordClue.fromJson(Map<String, dynamic> j) => CrosswordClue(
        number: (j['number'] as num).toInt(),
        direction: j['direction'] as String,
        clue: j['clue'] as String,
        length: (j['length'] as num).toInt(),
        startRow: (j['startRow'] as num).toInt(),
        startCol: (j['startCol'] as num).toInt(),
      );
}

class CrosswordCell {
  final int row;
  final int col;
  final int? number;
  const CrosswordCell(
      {required this.row, required this.col, required this.number});
  factory CrosswordCell.fromJson(Map<String, dynamic> j) => CrosswordCell(
        row: (j['row'] as num).toInt(),
        col: (j['col'] as num).toInt(),
        number: (j['number'] as num?)?.toInt(),
      );
}

class CrosswordPlay {
  final String id;
  final String name;
  final int gridSize;
  final List<CrosswordCell> cells;
  final List<CrosswordClue> clues;

  const CrosswordPlay({
    required this.id,
    required this.name,
    required this.gridSize,
    required this.cells,
    required this.clues,
  });

  factory CrosswordPlay.fromJson(Map<String, dynamic> j) => CrosswordPlay(
        id: j['id'] as String,
        name: j['name'] as String,
        gridSize: (j['gridSize'] as num).toInt(),
        cells: (j['cells'] as List<dynamic>)
            .map((e) => CrosswordCell.fromJson(e as Map<String, dynamic>))
            .toList(),
        clues: (j['clues'] as List<dynamic>)
            .map((e) => CrosswordClue.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class CrosswordDraft {
  final String puzzleId;
  final List<List<String>> cells;
  final int hintsUsed;
  /// "row,col" strings — cells the player asked the server to reveal.
  final List<String> revealedCells;
  final DateTime updatedAt;

  const CrosswordDraft({
    required this.puzzleId,
    required this.cells,
    required this.hintsUsed,
    required this.revealedCells,
    required this.updatedAt,
  });

  factory CrosswordDraft.fromJson(Map<String, dynamic> j) {
    final raw = j['cells'] as List<dynamic>;
    final cells = raw
        .map((row) =>
            (row as List<dynamic>).map((c) => c.toString()).toList())
        .toList();
    final revealed = (j['revealedCells'] as List<dynamic>?)
            ?.map((e) => e.toString())
            .toList() ??
        <String>[];
    return CrosswordDraft(
      puzzleId: j['puzzleId'] as String,
      cells: cells,
      hintsUsed: (j['hintsUsed'] as num?)?.toInt() ?? 0,
      revealedCells: revealed,
      updatedAt: DateTime.parse(j['updatedAt'] as String),
    );
  }
}

class RevealedCell {
  final int row;
  final int col;
  final String letter;
  const RevealedCell({required this.row, required this.col, required this.letter});
  factory RevealedCell.fromJson(Map<String, dynamic> j) => RevealedCell(
        row: (j['row'] as num).toInt(),
        col: (j['col'] as num).toInt(),
        letter: j['letter'] as String,
      );
}

class CrosswordHintWordResponse {
  /// Every cell in the revealed word — pre-filled + newly revealed.
  final List<RevealedCell> cells;
  /// Cells that were empty before this call (count == HintsUsed delta).
  final int newlyRevealedCount;
  final int hintsUsed;
  final int penaltyMsPerHint;

  const CrosswordHintWordResponse({
    required this.cells,
    required this.newlyRevealedCount,
    required this.hintsUsed,
    required this.penaltyMsPerHint,
  });

  factory CrosswordHintWordResponse.fromJson(Map<String, dynamic> j) =>
      CrosswordHintWordResponse(
        cells: (j['cells'] as List<dynamic>)
            .map((e) => RevealedCell.fromJson(e as Map<String, dynamic>))
            .toList(),
        newlyRevealedCount: (j['newlyRevealedCount'] as num).toInt(),
        hintsUsed: (j['hintsUsed'] as num).toInt(),
        penaltyMsPerHint: (j['penaltyMsPerHint'] as num).toInt(),
      );
}

class CrosswordCompletionResult {
  final bool solved;
  final int correctCells;
  final int totalCells;
  final int? bestDurationMs;
  final int hintsUsed;
  /// Total time penalty (hintsUsed × per-hint penalty in ms) folded into the recorded duration.
  final int penaltyMs;

  const CrosswordCompletionResult({
    required this.solved,
    required this.correctCells,
    required this.totalCells,
    required this.bestDurationMs,
    required this.hintsUsed,
    required this.penaltyMs,
  });

  factory CrosswordCompletionResult.fromJson(Map<String, dynamic> j) =>
      CrosswordCompletionResult(
        solved: j['solved'] as bool,
        correctCells: (j['correctCells'] as num).toInt(),
        totalCells: (j['totalCells'] as num).toInt(),
        bestDurationMs: (j['bestDurationMs'] as num?)?.toInt(),
        hintsUsed: (j['hintsUsed'] as num?)?.toInt() ?? 0,
        penaltyMs: (j['penaltyMs'] as num?)?.toInt() ?? 0,
      );
}

class CrosswordHintResponse {
  final int row;
  final int col;
  final String letter;
  final int hintsUsed;
  /// Per-hint time cost in ms (currently 30,000).
  final int penaltyMsPerHint;

  const CrosswordHintResponse({
    required this.row,
    required this.col,
    required this.letter,
    required this.hintsUsed,
    required this.penaltyMsPerHint,
  });

  factory CrosswordHintResponse.fromJson(Map<String, dynamic> j) =>
      CrosswordHintResponse(
        row: (j['row'] as num).toInt(),
        col: (j['col'] as num).toInt(),
        letter: j['letter'] as String,
        hintsUsed: (j['hintsUsed'] as num).toInt(),
        penaltyMsPerHint: (j['penaltyMsPerHint'] as num).toInt(),
      );
}
