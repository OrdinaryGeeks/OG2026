/// DTOs for the Mental Challenges section.

class MindWordList {
  final String id;
  final String slug;
  final String name;
  final String description;
  final String category;
  final int wordCount;

  const MindWordList({
    required this.id,
    required this.slug,
    required this.name,
    required this.description,
    required this.category,
    required this.wordCount,
  });

  factory MindWordList.fromJson(Map<String, dynamic> j) => MindWordList(
        id: j['id'] as String,
        slug: j['slug'] as String,
        name: j['name'] as String,
        description: (j['description'] ?? '') as String,
        category: (j['category'] ?? 'general') as String,
        wordCount: (j['wordCount'] as num).toInt(),
      );
}

class WordSearchPuzzle {
  final String id;
  final String wordListId;
  final String listName;
  final int size;
  final List<List<String>> grid;
  final List<String> words;

  const WordSearchPuzzle({
    required this.id,
    required this.wordListId,
    required this.listName,
    required this.size,
    required this.grid,
    required this.words,
  });

  factory WordSearchPuzzle.fromJson(Map<String, dynamic> j) {
    // Server sends grid as `char[][]` which JSON-serializes as an array
    // of arrays of single-character strings.
    final raw = j['grid'] as List<dynamic>;
    final grid = raw
        .map((row) =>
            (row as List<dynamic>).map((c) => c.toString()).toList())
        .toList();
    return WordSearchPuzzle(
      id: j['id'] as String,
      wordListId: j['wordListId'] as String,
      listName: j['listName'] as String,
      size: (j['size'] as num).toInt(),
      grid: grid,
      words: (j['words'] as List<dynamic>).map((e) => e as String).toList(),
    );
  }
}

class ScrambledWord {
  final String scrambled;
  final int length;
  const ScrambledWord({required this.scrambled, required this.length});
  factory ScrambledWord.fromJson(Map<String, dynamic> j) => ScrambledWord(
        scrambled: j['scrambled'] as String,
        length: (j['length'] as num).toInt(),
      );
}

class WordScramblePuzzle {
  final String id;
  final String wordListId;
  final String listName;
  final List<ScrambledWord> words;

  const WordScramblePuzzle({
    required this.id,
    required this.wordListId,
    required this.listName,
    required this.words,
  });

  factory WordScramblePuzzle.fromJson(Map<String, dynamic> j) =>
      WordScramblePuzzle(
        id: j['id'] as String,
        wordListId: j['wordListId'] as String,
        listName: j['listName'] as String,
        words: (j['words'] as List<dynamic>)
            .map((e) => ScrambledWord.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class ScrambleResult {
  final int correct;
  final int total;
  final List<String> correctAnswers;
  const ScrambleResult({
    required this.correct,
    required this.total,
    required this.correctAnswers,
  });
  factory ScrambleResult.fromJson(Map<String, dynamic> j) => ScrambleResult(
        correct: (j['correct'] as num).toInt(),
        total: (j['total'] as num).toInt(),
        correctAnswers: (j['correctAnswers'] as List<dynamic>)
            .map((e) => e as String)
            .toList(),
      );
}

class BrainTeaserSummary {
  final String id;
  final String category;
  final String question;
  final int difficulty;
  final bool hasHint;
  const BrainTeaserSummary({
    required this.id,
    required this.category,
    required this.question,
    required this.difficulty,
    required this.hasHint,
  });
  factory BrainTeaserSummary.fromJson(Map<String, dynamic> j) =>
      BrainTeaserSummary(
        id: j['id'] as String,
        category: j['category'] as String,
        question: j['question'] as String,
        difficulty: (j['difficulty'] as num).toInt(),
        hasHint: (j['hasHint'] as bool?) ?? false,
      );
}

class BrainTeaserDetail {
  final String id;
  final String category;
  final String question;
  final int difficulty;
  final String? hint;
  final String? answer;
  const BrainTeaserDetail({
    required this.id,
    required this.category,
    required this.question,
    required this.difficulty,
    required this.hint,
    required this.answer,
  });
  factory BrainTeaserDetail.fromJson(Map<String, dynamic> j) =>
      BrainTeaserDetail(
        id: j['id'] as String,
        category: j['category'] as String,
        question: j['question'] as String,
        difficulty: (j['difficulty'] as num).toInt(),
        hint: j['hint'] as String?,
        answer: j['answer'] as String?,
      );
}

class MindStats {
  final int wordSearchesCompleted;
  final int wordScramblesCompleted;
  final int brainTeasersAttempted;
  final int brainTeasersGotIt;
  final int currentStreakDays;
  final DateTime? lastPlayedAt;
  const MindStats({
    required this.wordSearchesCompleted,
    required this.wordScramblesCompleted,
    required this.brainTeasersAttempted,
    required this.brainTeasersGotIt,
    required this.currentStreakDays,
    required this.lastPlayedAt,
  });
  factory MindStats.fromJson(Map<String, dynamic> j) => MindStats(
        wordSearchesCompleted: (j['wordSearchesCompleted'] as num).toInt(),
        wordScramblesCompleted: (j['wordScramblesCompleted'] as num).toInt(),
        brainTeasersAttempted: (j['brainTeasersAttempted'] as num).toInt(),
        brainTeasersGotIt: (j['brainTeasersGotIt'] as num).toInt(),
        currentStreakDays: (j['currentStreakDays'] as num).toInt(),
        lastPlayedAt: j['lastPlayedAt'] == null
            ? null
            : DateTime.parse(j['lastPlayedAt'] as String),
      );
}
