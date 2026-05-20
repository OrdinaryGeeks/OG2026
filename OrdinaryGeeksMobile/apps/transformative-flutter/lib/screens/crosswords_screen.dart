import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../models/crossword.dart';
import '../services/crossword_service.dart';

/// Crossword list + play screens. Admin builder is web-only.
///
/// Resume-in-progress: the play screen autosaves the in-progress grid
/// to <c>/api/tlife/crosswords/{id}/draft</c> on a debounce. Returning
/// to a puzzle restores wherever the user left off; solving it (or
/// clicking Clear) wipes the draft.
const _kAutosaveDebounce = Duration(milliseconds: 1500);

class CrosswordsScreen extends StatefulWidget {
  const CrosswordsScreen({super.key});

  @override
  State<CrosswordsScreen> createState() => _CrosswordsScreenState();
}

class _CrosswordsScreenState extends State<CrosswordsScreen> {
  List<CrosswordPuzzleSummary> _list = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() { _loading = true; _error = null; });
    try {
      final rows = await CrosswordService.instance.list();
      if (mounted) setState(() { _list = rows; _loading = false; });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Crosswords')),
      body: RefreshIndicator(
        onRefresh: _load,
        child: _loading
            ? const Center(child: CircularProgressIndicator())
            : _error != null
                ? Center(
                    child: Padding(
                      padding: const EdgeInsets.all(24),
                      child: Text(_error!, textAlign: TextAlign.center),
                    ),
                  )
                : _list.isEmpty
                    ? const Center(
                        child: Padding(
                          padding: EdgeInsets.all(24),
                          child: Text('No crosswords published yet.'),
                        ),
                      )
                    : ListView.builder(
                        padding: const EdgeInsets.all(12),
                        itemCount: _list.length,
                        itemBuilder: (_, i) => _PuzzleCard(
                          puzzle: _list[i],
                          onAfterPlay: _load,
                        ),
                      ),
      ),
    );
  }
}

class _PuzzleCard extends StatelessWidget {
  const _PuzzleCard({required this.puzzle, required this.onAfterPlay});
  final CrosswordPuzzleSummary puzzle;
  final VoidCallback onAfterPlay;

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: ListTile(
        leading: CircleAvatar(
          backgroundColor: Theme.of(context).colorScheme.primaryContainer,
          child: Icon(
            Icons.grid_on,
            color: Theme.of(context).colorScheme.onPrimaryContainer,
          ),
        ),
        title: Row(
          children: [
            Expanded(
              child: Text(puzzle.name,
                  style: const TextStyle(fontWeight: FontWeight.w600)),
            ),
            if (puzzle.completed)
              const Icon(Icons.check_circle, color: Colors.green, size: 18),
          ],
        ),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (puzzle.description.isNotEmpty)
              Text(puzzle.description,
                  maxLines: 2, overflow: TextOverflow.ellipsis),
            const SizedBox(height: 4),
            Wrap(
              spacing: 6,
              children: [
                Chip(label: Text(puzzle.category), visualDensity: VisualDensity.compact),
                Chip(
                    label: Text('★' * puzzle.difficulty +
                        '☆' * (5 - puzzle.difficulty)),
                    visualDensity: VisualDensity.compact),
                Chip(
                    label: Text('${puzzle.entryCount} clues'),
                    visualDensity: VisualDensity.compact),
              ],
            ),
            if (puzzle.bestDurationMs != null)
              Padding(
                padding: const EdgeInsets.only(top: 4),
                child: Text(
                  'Your best: ${_formatMs(puzzle.bestDurationMs!)}',
                  style: Theme.of(context).textTheme.bodySmall,
                ),
              ),
          ],
        ),
        trailing: const Icon(Icons.chevron_right),
        onTap: () async {
          await Navigator.push(context,
              MaterialPageRoute(
                  builder: (_) => CrosswordPlayScreen(puzzleId: puzzle.id)));
          onAfterPlay();
        },
      ),
    );
  }

  static String _formatMs(int ms) {
    final total = (ms / 1000).round();
    final m = total ~/ 60;
    final s = total % 60;
    return '$m:${s.toString().padLeft(2, '0')}';
  }
}

// ── Play screen ─────────────────────────────────────────────────────────────

class CrosswordPlayScreen extends StatefulWidget {
  const CrosswordPlayScreen({super.key, required this.puzzleId});
  final String puzzleId;

  @override
  State<CrosswordPlayScreen> createState() => _CrosswordPlayScreenState();
}

class _CrosswordPlayScreenState extends State<CrosswordPlayScreen> {
  CrosswordPlay? _puzzle;
  List<List<String>> _cells = [];
  ({int row, int col, String direction})? _active;
  bool _loading = true;
  String? _error;
  bool _solved = false;
  ({int correct, int total, int hintsUsed, int penaltyMs})? _correctness;
  DateTime _startedAt = DateTime.now();
  DateTime? _resumedAt;
  bool _savingDraft = false;
  Timer? _saveTimer;
  bool _dirty = false;
  int _hintsUsed = 0;
  bool _hinting = false;
  /// "row,col" keys — cells the server has revealed for this puzzle.
  Set<String> _revealedCells = <String>{};
  // Suppresses the autosave the initial state-restore would otherwise trigger.
  bool _hydrating = true;
  final _focusNode = FocusNode();

  // Computed maps for fast lookup.
  Set<String> _letterCells = {};
  Map<String, int> _numberByCell = {};
  Map<String, int> _acrossByCell = {};
  Map<String, int> _downByCell = {};

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void dispose() {
    _saveTimer?.cancel();
    if (_dirty) {
      // Best-effort: flush one last save on the way out so a navigation
      // back doesn't lose the most recent keystrokes.
      CrosswordService.instance
          .saveDraft(widget.puzzleId, _cells)
          .catchError((_) {});
    }
    _focusNode.dispose();
    super.dispose();
  }

  void _scheduleAutosave() {
    if (_hydrating) return;
    _dirty = true;
    _saveTimer?.cancel();
    _saveTimer = Timer(_kAutosaveDebounce, () async {
      if (!mounted) return;
      setState(() => _savingDraft = true);
      try {
        await CrosswordService.instance
            .saveDraft(widget.puzzleId, _cells);
        _dirty = false;
      } catch (_) {
        // Next keystroke will re-arm.
      } finally {
        if (mounted) setState(() => _savingDraft = false);
      }
    });
  }

  Future<void> _load() async {
    try {
      final results = await Future.wait([
        CrosswordService.instance.play(widget.puzzleId),
        CrosswordService.instance.getDraft(widget.puzzleId),
      ]);
      if (!mounted) return;
      final p = results[0] as CrosswordPlay;
      final draft = results[1] as CrosswordDraft?;

      _letterCells = p.cells.map((c) => '${c.row},${c.col}').toSet();
      _numberByCell = { for (final c in p.cells) if (c.number != null) '${c.row},${c.col}': c.number! };
      _acrossByCell = {};
      _downByCell = {};
      for (final clue in p.clues) {
        final dr = clue.direction == 'across' ? 0 : 1;
        final dc = clue.direction == 'across' ? 1 : 0;
        for (var i = 0; i < clue.length; i++) {
          final key = '${clue.startRow + i * dr},${clue.startCol + i * dc}';
          if (clue.direction == 'across') {
            _acrossByCell[key] = clue.number;
          } else {
            _downByCell[key] = clue.number;
          }
        }
      }

      // Empty grid first, then overlay draft letters defensively (puzzle
      // grid size could differ from the draft if the admin edited the
      // puzzle since the user last played).
      final cells = List.generate(p.gridSize,
          (_) => List.filled(p.gridSize, ''));
      if (draft != null) {
        for (var r = 0; r < p.gridSize && r < draft.cells.length; r++) {
          final row = draft.cells[r];
          for (var c = 0; c < p.gridSize && c < row.length; c++) {
            cells[r][c] = row[c];
          }
        }
      }

      setState(() {
        _puzzle = p;
        _cells = cells;
        _resumedAt = draft?.updatedAt;
        _hintsUsed = draft?.hintsUsed ?? 0;
        _revealedCells = (draft?.revealedCells ?? <String>[]).toSet();
        _loading = false;
        _startedAt = DateTime.now();
      });
      // Defer hydrating=false to the next microtask so the setState above
      // doesn't kick off an immediate autosave.
      Future.microtask(() { if (mounted) _hydrating = false; });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  bool _isLetter(int r, int c) => _letterCells.contains('$r,$c');

  void _selectCell(int row, int col) {
    if (!_isLetter(row, col)) return;
    if (_active != null && _active!.row == row && _active!.col == col) {
      // Toggle direction if both apply at this cell.
      final otherDir =
          _active!.direction == 'across' ? 'down' : 'across';
      final map = otherDir == 'across' ? _acrossByCell : _downByCell;
      if (map.containsKey('$row,$col')) {
        setState(() => _active = (row: row, col: col, direction: otherDir));
      }
    } else {
      final dir = _acrossByCell.containsKey('$row,$col') ? 'across' : 'down';
      setState(() => _active = (row: row, col: col, direction: dir));
    }
    _focusNode.requestFocus();
  }

  void _setLetterAt(int row, int col, String letter) {
    setState(() {
      _cells[row][col] = letter.toUpperCase().isEmpty
          ? ''
          : letter.toUpperCase().substring(0, 1);
    });
    _scheduleAutosave();
  }

  void _advance() {
    if (_active == null || _puzzle == null) return;
    final dr = _active!.direction == 'across' ? 0 : 1;
    final dc = _active!.direction == 'across' ? 1 : 0;
    var r = _active!.row + dr;
    var c = _active!.col + dc;
    while (r < _puzzle!.gridSize &&
        c < _puzzle!.gridSize &&
        _isLetter(r, c)) {
      if (_cells[r][c].isEmpty) {
        setState(() => _active =
            (row: r, col: c, direction: _active!.direction));
        return;
      }
      r += dr;
      c += dc;
    }
  }

  void _backspaceFrom() {
    if (_active == null) return;
    final dr = _active!.direction == 'across' ? 0 : -1;
    final dc = _active!.direction == 'across' ? -1 : 0;
    final r = _active!.row + dr;
    final c = _active!.col + dc;
    if (r >= 0 && c >= 0 && _isLetter(r, c)) {
      _setLetterAt(r, c, '');
      setState(() =>
          _active = (row: r, col: c, direction: _active!.direction));
    }
  }

  KeyEventResult _handleKey(FocusNode node, KeyEvent event) {
    if (event is! KeyDownEvent && event is! KeyRepeatEvent) {
      return KeyEventResult.ignored;
    }
    if (_active == null) return KeyEventResult.ignored;
    final logical = event.logicalKey;
    final char = event.character;
    if (char != null && char.length == 1 && RegExp(r'[a-zA-Z]').hasMatch(char)) {
      _setLetterAt(_active!.row, _active!.col, char);
      _advance();
      return KeyEventResult.handled;
    }
    if (logical == LogicalKeyboardKey.backspace) {
      if (_cells[_active!.row][_active!.col].isNotEmpty) {
        _setLetterAt(_active!.row, _active!.col, '');
      } else {
        _backspaceFrom();
      }
      return KeyEventResult.handled;
    }
    return KeyEventResult.ignored;
  }

  Future<void> _check() async {
    try {
      // Cancel any pending autosave — the complete endpoint clears the
      // server-side draft itself if the puzzle is solved.
      _saveTimer?.cancel();
      final r = await CrosswordService.instance.complete(
        widget.puzzleId,
        _cells,
        durationMs: DateTime.now().difference(_startedAt).inMilliseconds,
      );
      if (!mounted) return;
      setState(() {
        _solved = r.solved;
        _correctness = (
          correct: r.correctCells,
          total: r.totalCells,
          hintsUsed: r.hintsUsed,
          penaltyMs: r.penaltyMs,
        );
        if (r.solved) {
          _resumedAt = null;
          _dirty = false;
        }
      });
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.toString())),
        );
      }
    }
  }

  Future<void> _clear() async {
    if (_puzzle == null) return;
    _saveTimer?.cancel();
    setState(() {
      _cells = List.generate(_puzzle!.gridSize,
          (_) => List.filled(_puzzle!.gridSize, ''));
      _solved = false;
      _correctness = null;
      _resumedAt = null;
      _hintsUsed = 0;
      _revealedCells = <String>{};
      _startedAt = DateTime.now();
      _dirty = false;
    });
    try {
      await CrosswordService.instance.clearDraft(widget.puzzleId);
    } catch (_) {/* non-fatal */}
  }

  Future<void> _requestHint() async {
    if (_puzzle == null || _active == null || _hinting || _solved) return;
    if (!_isLetter(_active!.row, _active!.col)) return;
    setState(() => _hinting = true);
    try {
      final r = await CrosswordService.instance
          .requestHint(widget.puzzleId, _active!.row, _active!.col);
      if (!mounted) return;
      setState(() {
        _cells[r.row][r.col] = r.letter;
        _hintsUsed = r.hintsUsed;
        _revealedCells.add('${r.row},${r.col}');
      });
      // Server-side draft already incremented HintsUsed and persisted the
      // letter; autosave from the next keystroke writes cells only and
      // won't clobber the counter.
      _advance();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.toString())),
        );
      }
    } finally {
      if (mounted) setState(() => _hinting = false);
    }
  }

  Future<void> _requestHintWord() async {
    if (_puzzle == null || _active == null || _hinting || _solved) return;
    final clue = _activeClue();
    if (clue == null) return;
    setState(() => _hinting = true);
    try {
      final r = await CrosswordService.instance.requestHintWord(
          widget.puzzleId, clue.number, clue.direction);
      if (!mounted) return;
      setState(() {
        for (final cell in r.cells) {
          _cells[cell.row][cell.col] = cell.letter;
          _revealedCells.add('${cell.row},${cell.col}');
        }
        _hintsUsed = r.hintsUsed;
      });
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.toString())),
        );
      }
    } finally {
      if (mounted) setState(() => _hinting = false);
    }
  }

  CrosswordClue? _activeClue() {
    if (_active == null || _puzzle == null) return null;
    final map =
        _active!.direction == 'across' ? _acrossByCell : _downByCell;
    final number = map['${_active!.row},${_active!.col}'];
    if (number == null) return null;
    return _puzzle!.clues.firstWhere(
        (c) => c.number == number && c.direction == _active!.direction,
        orElse: () => _puzzle!.clues.first);
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }
    if (_error != null || _puzzle == null) {
      return Scaffold(
          appBar: AppBar(),
          body: Center(child: Text(_error ?? 'Puzzle not available.')));
    }
    final p = _puzzle!;
    final clue = _activeClue();

    return Scaffold(
      appBar: AppBar(
        title: Text(p.name, overflow: TextOverflow.ellipsis),
        actions: [
          IconButton(
            icon: _hinting
                ? const SizedBox(
                    width: 18, height: 18,
                    child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                : const Icon(Icons.lightbulb_outline),
            tooltip: _active == null
                ? 'Tap a cell first'
                : 'Reveal the selected letter (+30s)',
            onPressed: (_active == null || _hinting || _solved)
                ? null
                : _requestHint,
          ),
          IconButton(
            icon: const Icon(Icons.auto_fix_high),
            tooltip: _active == null
                ? 'Tap a cell first'
                : 'Reveal the active word (+30s per empty letter)',
            onPressed: (_active == null || _hinting || _solved)
                ? null
                : _requestHintWord,
          ),
          IconButton(
            icon: const Icon(Icons.restart_alt),
            tooltip: 'Clear',
            onPressed: _clear,
          ),
          TextButton(
            onPressed: _check,
            child: const Text('Check',
                style: TextStyle(color: Colors.white,
                    fontWeight: FontWeight.w600)),
          ),
        ],
      ),
      body: Focus(
        focusNode: _focusNode,
        autofocus: true,
        onKeyEvent: _handleKey,
        child: Column(
          children: [
            if (_solved)
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(10),
                color: Colors.green.shade100,
                child: Row(
                  children: [
                    const Icon(Icons.celebration, color: Colors.green),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        _correctness != null && _correctness!.hintsUsed > 0
                            ? 'You solved it. Time includes a ${(_correctness!.penaltyMs / 1000).round()}s hint penalty.'
                            : 'You solved it. Nice work.',
                      ),
                    ),
                  ],
                ),
              )
            else if (_correctness != null)
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(10),
                color: Colors.blue.shade50,
                child: Text(
                  '${_correctness!.correct} of ${_correctness!.total} cells correct.',
                ),
              ),
            if (clue != null)
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(10),
                color: Theme.of(context).colorScheme.surfaceContainerHighest,
                child: Text(
                  '${clue.number} ${clue.direction.toUpperCase()}. ${clue.clue} (${clue.length})',
                  style: const TextStyle(fontWeight: FontWeight.w600),
                ),
              ),
            if ((_resumedAt != null && !_solved) ||
                (_hintsUsed > 0 && !_solved) ||
                _savingDraft)
              Padding(
                padding: const EdgeInsets.fromLTRB(12, 4, 12, 0),
                child: Row(
                  children: [
                    if (_resumedAt != null && !_solved)
                      Expanded(
                        child: Text(
                          'Resumed from ${_resumedAt!.toLocal()}',
                          style: Theme.of(context).textTheme.bodySmall,
                          overflow: TextOverflow.ellipsis,
                        ),
                      )
                    else
                      const Spacer(),
                    if (_hintsUsed > 0 && !_solved)
                      Padding(
                        padding: const EdgeInsets.only(right: 8),
                        child: Text(
                          '$_hintsUsed hint${_hintsUsed == 1 ? '' : 's'} '
                          '(+${_hintsUsed * 30}s)',
                          style: Theme.of(context)
                              .textTheme
                              .bodySmall
                              ?.copyWith(color: Colors.orange.shade800),
                        ),
                      ),
                    if (_savingDraft)
                      Text('Saving…',
                          style: Theme.of(context).textTheme.bodySmall),
                  ],
                ),
              ),
            Expanded(
              child: SingleChildScrollView(
                padding: const EdgeInsets.all(8),
                child: Column(
                  children: [
                    LayoutBuilder(builder: (ctx, constraints) {
                      final cellSize = (constraints.maxWidth / p.gridSize)
                          .clamp(16.0, 36.0);
                      return _GridView(
                        puzzle: p,
                        cells: _cells,
                        active: _active,
                        cellSize: cellSize,
                        letterCells: _letterCells,
                        numberByCell: _numberByCell,
                        acrossByCell: _acrossByCell,
                        downByCell: _downByCell,
                        revealedCells: _revealedCells,
                        onCellTap: _selectCell,
                      );
                    }),
                    const SizedBox(height: 16),
                    _ClueList(
                      title: 'Across',
                      clues: p.clues.where((c) => c.direction == 'across').toList(),
                      active: _active,
                      onPick: (c) => setState(() => _active =
                          (row: c.startRow, col: c.startCol, direction: 'across')),
                    ),
                    const SizedBox(height: 8),
                    _ClueList(
                      title: 'Down',
                      clues: p.clues.where((c) => c.direction == 'down').toList(),
                      active: _active,
                      onPick: (c) => setState(() => _active =
                          (row: c.startRow, col: c.startCol, direction: 'down')),
                    ),
                  ],
                ),
              ),
            ),
            // On-screen letter input for mobile (no hardware keyboard).
            _Keyboard(
              onLetter: (letter) {
                if (_active == null) return;
                _setLetterAt(_active!.row, _active!.col, letter);
                _advance();
              },
              onBackspace: () {
                if (_active == null) return;
                if (_cells[_active!.row][_active!.col].isNotEmpty) {
                  _setLetterAt(_active!.row, _active!.col, '');
                } else {
                  _backspaceFrom();
                }
              },
            ),
          ],
        ),
      ),
    );
  }
}

class _GridView extends StatelessWidget {
  const _GridView({
    required this.puzzle,
    required this.cells,
    required this.active,
    required this.cellSize,
    required this.letterCells,
    required this.numberByCell,
    required this.acrossByCell,
    required this.downByCell,
    required this.revealedCells,
    required this.onCellTap,
  });
  final CrosswordPlay puzzle;
  final List<List<String>> cells;
  final ({int row, int col, String direction})? active;
  final double cellSize;
  final Set<String> letterCells;
  final Map<String, int> numberByCell;
  final Map<String, int> acrossByCell;
  final Map<String, int> downByCell;
  /// Keys ("row,col") for cells the player has had revealed by the server.
  final Set<String> revealedCells;
  final void Function(int row, int col) onCellTap;

  @override
  Widget build(BuildContext context) {
    // Compute the highlighted active-word cells.
    final activeCells = <String>{};
    if (active != null) {
      final dr = active!.direction == 'across' ? 0 : 1;
      final dc = active!.direction == 'across' ? 1 : 0;
      int r = active!.row, c = active!.col;
      while (r - dr >= 0 &&
          c - dc >= 0 &&
          letterCells.contains('${r - dr},${c - dc}')) {
        r -= dr;
        c -= dc;
      }
      while (r >= 0 &&
          c >= 0 &&
          r < puzzle.gridSize &&
          c < puzzle.gridSize &&
          letterCells.contains('$r,$c')) {
        activeCells.add('$r,$c');
        r += dr;
        c += dc;
      }
    }

    return Container(
      decoration: BoxDecoration(
        border: Border.all(width: 2),
      ),
      child: Column(
        children: List.generate(puzzle.gridSize, (r) {
          return Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: List.generate(puzzle.gridSize, (c) {
              final key = '$r,$c';
              final isLetter = letterCells.contains(key);
              final isActive =
                  active != null && active!.row == r && active!.col == c;
              final isActiveWord = activeCells.contains(key);
              final number = numberByCell[key];
              return GestureDetector(
                onTap: () => onCellTap(r, c),
                child: Container(
                  width: cellSize,
                  height: cellSize,
                  decoration: BoxDecoration(
                    color: !isLetter
                        ? Colors.black
                        : isActive
                            ? Colors.amber.shade200
                            : isActiveWord
                                ? Theme.of(context).colorScheme.primaryContainer
                                : Colors.white,
                    border: Border(
                      right: BorderSide(
                          color: Colors.grey.shade400,
                          width: c < puzzle.gridSize - 1 ? 0.5 : 0),
                      bottom: BorderSide(
                          color: Colors.grey.shade400,
                          width: r < puzzle.gridSize - 1 ? 0.5 : 0),
                    ),
                  ),
                  child: Stack(
                    children: [
                      if (number != null && isLetter)
                        Positioned(
                          top: 1,
                          left: 2,
                          child: Text('$number',
                              style: TextStyle(
                                  fontSize: cellSize * 0.28,
                                  fontWeight: FontWeight.w700)),
                        ),
                      if (isLetter)
                        Center(
                          child: Text(
                            cells[r][c],
                            style: TextStyle(
                              fontFamily: 'monospace',
                              fontWeight: FontWeight.w700,
                              fontSize: cellSize * 0.55,
                              fontStyle: revealedCells.contains(key)
                                  ? FontStyle.italic
                                  : FontStyle.normal,
                              color: revealedCells.contains(key)
                                  ? Colors.blue.shade700
                                  : Colors.black87,
                            ),
                          ),
                        ),
                    ],
                  ),
                ),
              );
            }),
          );
        }),
      ),
    );
  }
}

class _ClueList extends StatelessWidget {
  const _ClueList({
    required this.title,
    required this.clues,
    required this.active,
    required this.onPick,
  });
  final String title;
  final List<CrosswordClue> clues;
  final ({int row, int col, String direction})? active;
  final void Function(CrosswordClue) onPick;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(title,
                style: const TextStyle(
                    fontSize: 14, fontWeight: FontWeight.w600)),
            const SizedBox(height: 6),
            ...clues.map((c) {
              final isActive = active != null &&
                  active!.direction == c.direction &&
                  ((c.direction == 'across' &&
                          active!.row == c.startRow &&
                          active!.col >= c.startCol &&
                          active!.col < c.startCol + c.length) ||
                      (c.direction == 'down' &&
                          active!.col == c.startCol &&
                          active!.row >= c.startRow &&
                          active!.row < c.startRow + c.length));
              return InkWell(
                onTap: () => onPick(c),
                child: Container(
                  padding: const EdgeInsets.symmetric(
                      vertical: 4, horizontal: 6),
                  color: isActive ? Colors.amber.shade100 : null,
                  child: RichText(
                    text: TextSpan(
                      style: DefaultTextStyle.of(context).style,
                      children: [
                        TextSpan(
                            text: '${c.number}. ',
                            style: const TextStyle(
                                fontWeight: FontWeight.w700)),
                        TextSpan(text: c.clue),
                        TextSpan(
                          text: '  (${c.length})',
                          style: TextStyle(color: Colors.grey.shade600),
                        ),
                      ],
                    ),
                  ),
                ),
              );
            }),
          ],
        ),
      ),
    );
  }
}

class _Keyboard extends StatelessWidget {
  const _Keyboard({required this.onLetter, required this.onBackspace});
  final void Function(String) onLetter;
  final VoidCallback onBackspace;

  @override
  Widget build(BuildContext context) {
    const rows = [
      'QWERTYUIOP',
      'ASDFGHJKL',
      'ZXCVBNM',
    ];
    return SafeArea(
      top: false,
      child: Container(
        color: Theme.of(context).colorScheme.surfaceContainerHigh,
        padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 6),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            for (var i = 0; i < rows.length; i++)
              Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  for (final ch in rows[i].split(''))
                    Expanded(
                      child: _Key(label: ch, onTap: () => onLetter(ch)),
                    ),
                  if (i == rows.length - 1)
                    Expanded(
                      flex: 2,
                      child: _Key(
                        icon: Icons.backspace_outlined,
                        onTap: onBackspace,
                      ),
                    ),
                ],
              ),
          ],
        ),
      ),
    );
  }
}

class _Key extends StatelessWidget {
  const _Key({this.label, this.icon, required this.onTap});
  final String? label;
  final IconData? icon;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.all(2),
      child: Material(
        color: Theme.of(context).colorScheme.surface,
        borderRadius: BorderRadius.circular(6),
        child: InkWell(
          onTap: onTap,
          borderRadius: BorderRadius.circular(6),
          child: Container(
            height: 38,
            alignment: Alignment.center,
            child: icon != null
                ? Icon(icon, size: 18)
                : Text(label!,
                    style: const TextStyle(
                        fontWeight: FontWeight.w600, fontSize: 15)),
          ),
        ),
      ),
    );
  }
}
