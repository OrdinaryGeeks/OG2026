import 'dart:async';

import 'package:flutter/material.dart';

import '../models/mind.dart';
import '../services/mind_service.dart';
import 'crosswords_screen.dart';

/// Mental Challenges landing + the four play modes in one file.

class MindScreen extends StatefulWidget {
  const MindScreen({super.key});

  @override
  State<MindScreen> createState() => _MindScreenState();
}

class _MindScreenState extends State<MindScreen> {
  List<MindWordList> _lists = [];
  MindStats? _stats;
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
      final results = await Future.wait([
        MindService.instance.wordLists(),
        MindService.instance.stats(),
      ]);
      if (!mounted) return;
      setState(() {
        _lists = results[0] as List<MindWordList>;
        _stats = results[1] as MindStats;
        _loading = false;
      });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Mental Challenges')),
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
                : ListView(
                    padding: const EdgeInsets.all(16),
                    children: [
                      Text(
                        'Word search, word scramble, brain teasers. A few minutes of play '
                        'whenever you need a mental warm-up.',
                        style: Theme.of(context).textTheme.bodyMedium,
                      ),
                      const SizedBox(height: 16),
                      if (_stats != null) _StatsBar(stats: _stats!),
                      const SizedBox(height: 16),
                      Card(
                        child: ListTile(
                          leading: const Icon(Icons.lightbulb_outline,
                              color: Colors.amber),
                          title: const Text('Brain Teasers'),
                          subtitle: const Text('Riddles, logic, lateral thinking.'),
                          trailing: const Icon(Icons.chevron_right),
                          onTap: () async {
                            await Navigator.push(
                                context,
                                MaterialPageRoute(
                                    builder: (_) =>
                                        const BrainTeasersScreen()));
                            _load();
                          },
                        ),
                      ),
                      Card(
                        child: ListTile(
                          leading: const Icon(Icons.grid_on,
                              color: Colors.indigo),
                          title: const Text('Crosswords'),
                          subtitle: const Text(
                              'Themed crosswords authored for this app.'),
                          trailing: const Icon(Icons.chevron_right),
                          onTap: () async {
                            await Navigator.push(
                                context,
                                MaterialPageRoute(
                                    builder: (_) =>
                                        const CrosswordsScreen()));
                            _load();
                          },
                        ),
                      ),
                      const SizedBox(height: 16),
                      Text('Word lists',
                          style: Theme.of(context)
                              .textTheme
                              .titleMedium
                              ?.copyWith(fontWeight: FontWeight.w600)),
                      const SizedBox(height: 4),
                      Text('Each list powers both a word-search and a scramble.',
                          style: Theme.of(context).textTheme.bodySmall),
                      const SizedBox(height: 8),
                      ..._lists.map((l) => _WordListCard(
                            list: l,
                            onAfterPlay: _load,
                          )),
                    ],
                  ),
      ),
    );
  }
}

class _StatsBar extends StatelessWidget {
  const _StatsBar({required this.stats});
  final MindStats stats;
  @override
  Widget build(BuildContext context) {
    final total = stats.wordSearchesCompleted +
        stats.wordScramblesCompleted +
        stats.brainTeasersAttempted;
    if (total == 0) return const SizedBox.shrink();
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Wrap(
          spacing: 12,
          runSpacing: 8,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                const Icon(Icons.local_fire_department, color: Colors.orange),
                const SizedBox(width: 4),
                Text('${stats.currentStreakDays}',
                    style: const TextStyle(
                        fontSize: 20, fontWeight: FontWeight.bold)),
                const SizedBox(width: 4),
                const Text('day streak'),
              ],
            ),
            Chip(label: Text('${stats.wordSearchesCompleted} searches')),
            Chip(label: Text('${stats.wordScramblesCompleted} scrambles')),
            Chip(label: Text(
                '${stats.brainTeasersGotIt}/${stats.brainTeasersAttempted} teasers')),
          ],
        ),
      ),
    );
  }
}

class _WordListCard extends StatelessWidget {
  const _WordListCard({required this.list, required this.onAfterPlay});
  final MindWordList list;
  final VoidCallback onAfterPlay;
  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(list.name,
                style: const TextStyle(
                    fontSize: 16, fontWeight: FontWeight.w600)),
            const SizedBox(height: 2),
            Text(list.description,
                style: Theme.of(context).textTheme.bodySmall),
            const SizedBox(height: 6),
            Wrap(
              spacing: 6,
              children: [
                Chip(label: Text(list.category), visualDensity: VisualDensity.compact),
                Chip(
                    label: Text('${list.wordCount} words'),
                    visualDensity: VisualDensity.compact),
              ],
            ),
            const SizedBox(height: 8),
            Row(
              children: [
                Expanded(
                  child: OutlinedButton.icon(
                    icon: const Icon(Icons.search),
                    label: const Text('Search'),
                    onPressed: () async {
                      await Navigator.push(
                          context,
                          MaterialPageRoute(
                              builder: (_) =>
                                  WordSearchScreen(wordListId: list.id)));
                      onAfterPlay();
                    },
                  ),
                ),
                const SizedBox(width: 8),
                Expanded(
                  child: OutlinedButton.icon(
                    icon: const Icon(Icons.shuffle),
                    label: const Text('Scramble'),
                    onPressed: () async {
                      await Navigator.push(
                          context,
                          MaterialPageRoute(
                              builder: (_) =>
                                  WordScrambleScreen(wordListId: list.id)));
                      onAfterPlay();
                    },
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

// ── Word Search screen ──────────────────────────────────────────────────────

class WordSearchScreen extends StatefulWidget {
  const WordSearchScreen({super.key, required this.wordListId});
  final String wordListId;

  @override
  State<WordSearchScreen> createState() => _WordSearchScreenState();
}

class _WordSearchScreenState extends State<WordSearchScreen> {
  WordSearchPuzzle? _puzzle;
  bool _loading = true;
  String? _error;
  final Set<String> _found = <String>{};
  final Set<String> _foundCells = <String>{};
  ({int row, int col})? _start;
  ({int row, int col})? _hover;
  DateTime _startedAt = DateTime.now();

  Future<void> _newPuzzle() async {
    setState(() {
      _loading = true;
      _error = null;
      _found.clear();
      _foundCells.clear();
      _start = null;
      _hover = null;
    });
    try {
      final p =
          await MindService.instance.newWordSearch(widget.wordListId);
      if (!mounted) return;
      setState(() {
        _puzzle = p;
        _loading = false;
        _startedAt = DateTime.now();
      });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  @override
  void initState() {
    super.initState();
    _newPuzzle();
  }

  List<({int row, int col})> _lineBetween(
      ({int row, int col}) a, ({int row, int col}) b) {
    final dr = b.row - a.row;
    final dc = b.col - a.col;
    final adr = dr.abs(), adc = dc.abs();
    if (!(adr == 0 || adc == 0 || adr == adc)) return [];
    final steps = adr > adc ? adr : adc;
    if (steps == 0) return [a];
    final stepR = dr.sign, stepC = dc.sign;
    return List.generate(steps + 1,
        (i) => (row: a.row + i * stepR, col: a.col + i * stepC));
  }

  void _onCellTap(int r, int c) {
    if (_puzzle == null) return;
    if (_start == null) {
      setState(() {
        _start = (row: r, col: c);
        _hover = _start;
      });
      return;
    }
    final cells = _lineBetween(_start!, (row: r, col: c));
    if (cells.length > 1) {
      final letters =
          cells.map((p) => _puzzle!.grid[p.row][p.col]).join();
      final reversed = letters.split('').reversed.join();
      String? match;
      for (final w in _puzzle!.words) {
        if (w == letters || w == reversed) {
          match = w;
          break;
        }
      }
      if (match != null && !_found.contains(match)) {
        setState(() {
          _found.add(match!);
          for (final p in cells) {
            _foundCells.add('${p.row},${p.col}');
          }
        });
        if (_found.length == _puzzle!.words.length) {
          final elapsed =
              DateTime.now().difference(_startedAt).inMilliseconds;
          MindService.instance
              .completeWordSearch(widget.wordListId, durationMs: elapsed)
              .catchError((_) {});
        }
      }
    }
    setState(() {
      _start = null;
      _hover = null;
    });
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
    final selectedCells = (_start != null && _hover != null)
        ? _lineBetween(_start!, _hover!).map((c) => '${c.row},${c.col}').toSet()
        : <String>{};
    final done = _found.length == p.words.length;

    return Scaffold(
      appBar: AppBar(
        title: Text(p.listName, overflow: TextOverflow.ellipsis),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            tooltip: 'New puzzle',
            onPressed: _newPuzzle,
          ),
        ],
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(12),
        child: Column(
          children: [
            if (done)
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: Colors.green.shade100,
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.celebration, color: Colors.green),
                    const SizedBox(width: 8),
                    Expanded(
                        child: Text(
                            'You found all ${p.words.length} words.')),
                    TextButton(
                        onPressed: _newPuzzle,
                        child: const Text('Again')),
                  ],
                ),
              ),
            const SizedBox(height: 8),
            LayoutBuilder(builder: (ctx, constraints) {
              final maxWidth = constraints.maxWidth;
              final cell = (maxWidth / p.size).clamp(18.0, 36.0);
              return Container(
                padding: const EdgeInsets.all(4),
                decoration: BoxDecoration(
                  color: Theme.of(context).colorScheme.surface,
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(color: Theme.of(context).dividerColor),
                ),
                child: Column(
                  children: List.generate(p.size, (r) {
                    return Row(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: List.generate(p.size, (c) {
                        final key = '$r,$c';
                        final isFound = _foundCells.contains(key);
                        final isSelected = selectedCells.contains(key);
                        return GestureDetector(
                          onTap: () => _onCellTap(r, c),
                          child: Container(
                            width: cell,
                            height: cell,
                            margin: const EdgeInsets.all(0.5),
                            decoration: BoxDecoration(
                              color: isFound
                                  ? Colors.green.shade300
                                  : isSelected
                                      ? Theme.of(context).colorScheme.primary
                                      : Theme.of(context)
                                          .colorScheme
                                          .surfaceContainerHighest,
                              borderRadius: BorderRadius.circular(3),
                            ),
                            alignment: Alignment.center,
                            child: Text(
                              p.grid[r][c],
                              style: TextStyle(
                                fontFamily: 'monospace',
                                fontSize: cell * 0.5,
                                fontWeight: FontWeight.w700,
                                color: isFound || isSelected
                                    ? Theme.of(context)
                                        .colorScheme
                                        .onPrimary
                                    : Theme.of(context)
                                        .colorScheme
                                        .onSurface,
                              ),
                            ),
                          ),
                        );
                      }),
                    );
                  }),
                ),
              );
            }),
            const SizedBox(height: 8),
            Text(
              'Tap the first letter of a word, then tap its last letter. Words run in 8 directions.',
              style: Theme.of(context).textTheme.bodySmall,
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: 12),
            Card(
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      'Words (${_found.length}/${p.words.length})',
                      style: const TextStyle(fontWeight: FontWeight.w600),
                    ),
                    const SizedBox(height: 6),
                    Wrap(
                      spacing: 6,
                      runSpacing: 6,
                      children: p.words
                          .map((w) => Chip(
                                label: Text(
                                  w,
                                  style: TextStyle(
                                    decoration: _found.contains(w)
                                        ? TextDecoration.lineThrough
                                        : null,
                                  ),
                                ),
                                backgroundColor: _found.contains(w)
                                    ? Colors.green.shade100
                                    : null,
                                visualDensity: VisualDensity.compact,
                              ))
                          .toList(),
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

// ── Word Scramble screen ────────────────────────────────────────────────────

class WordScrambleScreen extends StatefulWidget {
  const WordScrambleScreen({super.key, required this.wordListId});
  final String wordListId;

  @override
  State<WordScrambleScreen> createState() => _WordScrambleScreenState();
}

class _WordScrambleScreenState extends State<WordScrambleScreen> {
  WordScramblePuzzle? _puzzle;
  bool _loading = true;
  String? _error;
  List<TextEditingController> _ctrls = [];
  ScrambleResult? _result;
  bool _checking = false;
  DateTime _startedAt = DateTime.now();

  Future<void> _newPuzzle() async {
    setState(() { _loading = true; _error = null; _result = null; });
    try {
      final p =
          await MindService.instance.newWordScramble(widget.wordListId);
      for (final c in _ctrls) {
        c.dispose();
      }
      if (!mounted) return;
      setState(() {
        _puzzle = p;
        _ctrls = List.generate(p.words.length, (_) => TextEditingController());
        _loading = false;
        _startedAt = DateTime.now();
      });
    } catch (e) {
      if (mounted) setState(() { _error = e.toString(); _loading = false; });
    }
  }

  @override
  void initState() {
    super.initState();
    _newPuzzle();
  }

  @override
  void dispose() {
    for (final c in _ctrls) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _check() async {
    if (_puzzle == null) return;
    setState(() => _checking = true);
    try {
      final answers = _ctrls.map((c) => c.text.trim()).toList();
      final result = await MindService.instance.checkScramble(
        widget.wordListId,
        answers,
        durationMs: DateTime.now().difference(_startedAt).inMilliseconds,
      );
      if (mounted) setState(() => _result = result);
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.toString())),
        );
      }
    } finally {
      if (mounted) setState(() => _checking = false);
    }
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
    final correctSet = (_result?.correctAnswers ?? const <String>[])
        .map((s) => s.toUpperCase())
        .toSet();

    return Scaffold(
      appBar: AppBar(
        title: Text(p.listName, overflow: TextOverflow.ellipsis),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            tooltip: 'New puzzle',
            onPressed: _newPuzzle,
          ),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          if (_result != null) ...[
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: _result!.correct == _result!.total
                    ? Colors.green.shade100
                    : Colors.blue.shade50,
                borderRadius: BorderRadius.circular(8),
              ),
              child: Text(
                'You got ${_result!.correct} of ${_result!.total} right.'
                '${_result!.correct == _result!.total ? ' Excellent.' : ''}',
                style: const TextStyle(fontWeight: FontWeight.w600),
              ),
            ),
            const SizedBox(height: 12),
          ],
          ...List.generate(p.words.length, (i) {
            final w = p.words[i];
            final guess = _ctrls[i].text.trim().toUpperCase();
            final isCorrect = _result != null &&
                correctSet.contains(guess) &&
                guess.length == w.length;
            return Padding(
              padding: const EdgeInsets.symmetric(vertical: 6),
              child: Row(
                children: [
                  Container(
                    width: 120,
                    padding: const EdgeInsets.symmetric(
                        horizontal: 8, vertical: 8),
                    decoration: BoxDecoration(
                      color: Theme.of(context).colorScheme.surfaceContainerHighest,
                      borderRadius: BorderRadius.circular(6),
                    ),
                    child: Text(
                      w.scrambled,
                      style: const TextStyle(
                          fontFamily: 'monospace',
                          fontSize: 18,
                          fontWeight: FontWeight.w700,
                          letterSpacing: 2),
                    ),
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: TextField(
                      controller: _ctrls[i],
                      onChanged: (_) {
                        if (_result != null) setState(() {});
                      },
                      textCapitalization: TextCapitalization.characters,
                      maxLength: w.length + 2,
                      decoration: InputDecoration(
                        isDense: true,
                        border: const OutlineInputBorder(),
                        hintText: '${w.length} letters',
                        errorText: _result != null && !isCorrect ? '—' : null,
                        suffixIcon: _result != null && isCorrect
                            ? const Icon(Icons.check, color: Colors.green)
                            : null,
                        counterText: '',
                      ),
                    ),
                  ),
                ],
              ),
            );
          }),
          const SizedBox(height: 8),
          FilledButton(
            onPressed: _checking ? null : _check,
            child: Text(_checking ? 'Checking…' : 'Check answers'),
          ),
        ],
      ),
    );
  }
}

// ── Brain Teasers screen ────────────────────────────────────────────────────

class BrainTeasersScreen extends StatefulWidget {
  const BrainTeasersScreen({super.key});

  @override
  State<BrainTeasersScreen> createState() => _BrainTeasersScreenState();
}

class _BrainTeasersScreenState extends State<BrainTeasersScreen> {
  List<BrainTeaserSummary> _list = [];
  int _idx = 0;
  BrainTeaserDetail? _current;
  String? _category;
  bool _loading = true;
  bool _showHint = false;
  bool _showAnswer = false;
  bool _logged = false;
  DateTime _startedAt = DateTime.now();

  @override
  void initState() {
    super.initState();
    _reload();
  }

  Future<void> _reload() async {
    setState(() => _loading = true);
    try {
      final rows = await MindService.instance.brainTeasers(category: _category);
      if (!mounted) return;
      setState(() {
        _list = rows;
        _idx = 0;
      });
      if (rows.isNotEmpty) {
        await _loadAt(rows[0].id);
      } else {
        setState(() => _current = null);
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _loadAt(String id) async {
    setState(() {
      _showHint = false;
      _showAnswer = false;
      _logged = false;
      _startedAt = DateTime.now();
    });
    final t = await MindService.instance.brainTeaser(id);
    if (mounted) setState(() => _current = t);
  }

  Future<void> _revealHint() async {
    if (_current == null) return;
    final t = await MindService.instance.brainTeaser(_current!.id, hint: true);
    if (mounted) setState(() { _current = t; _showHint = true; });
  }

  Future<void> _revealAnswer() async {
    if (_current == null) return;
    final t = await MindService.instance
        .brainTeaser(_current!.id, hint: _showHint, answer: true);
    if (mounted) setState(() { _current = t; _showAnswer = true; });
  }

  Future<void> _log(bool gotIt) async {
    if (_current == null || _logged) return;
    setState(() => _logged = true);
    try {
      await MindService.instance.logTeaserAttempt(
        _current!.id,
        revealedAnswer: _showAnswer,
        gotIt: gotIt,
        durationMs: DateTime.now().difference(_startedAt).inMilliseconds,
      );
    } catch (_) {/* non-fatal */}
  }

  Future<void> _go(int delta) async {
    if (_list.isEmpty) return;
    final next = (_idx + delta + _list.length) % _list.length;
    setState(() => _idx = next);
    await _loadAt(_list[next].id);
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Brain Teasers'),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            tooltip: 'Reshuffle',
            onPressed: _reload,
          ),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _list.isEmpty
              ? const Center(child: Text('No teasers match that filter.'))
              : Column(
                  children: [
                    Padding(
                      padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
                      child: Row(
                        children: [
                          Expanded(
                            child: DropdownButtonFormField<String?>(
                              initialValue: _category,
                              decoration: const InputDecoration(
                                labelText: 'Category',
                                isDense: true,
                                border: OutlineInputBorder(),
                              ),
                              items: const [
                                DropdownMenuItem(value: null, child: Text('All')),
                                DropdownMenuItem(value: 'logic', child: Text('Logic')),
                                DropdownMenuItem(value: 'lateral', child: Text('Lateral')),
                                DropdownMenuItem(value: 'riddle', child: Text('Riddle')),
                                DropdownMenuItem(value: 'math', child: Text('Math')),
                                DropdownMenuItem(value: 'trivia', child: Text('Trivia')),
                              ],
                              onChanged: (v) {
                                setState(() => _category = v);
                                _reload();
                              },
                            ),
                          ),
                          const SizedBox(width: 8),
                          Text('${_idx + 1}/${_list.length}'),
                        ],
                      ),
                    ),
                    Expanded(
                      child: _current == null
                          ? const Center(child: CircularProgressIndicator())
                          : SingleChildScrollView(
                              padding: const EdgeInsets.all(16),
                              child: Card(
                                child: Padding(
                                  padding: const EdgeInsets.all(16),
                                  child: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Wrap(
                                        spacing: 6,
                                        children: [
                                          Chip(
                                              label: Text(_current!.category),
                                              visualDensity:
                                                  VisualDensity.compact),
                                          Chip(
                                              label: Text('Difficulty ' +
                                                  '★' *
                                                      _current!.difficulty +
                                                  '☆' *
                                                      (5 - _current!.difficulty)),
                                              visualDensity:
                                                  VisualDensity.compact),
                                        ],
                                      ),
                                      const SizedBox(height: 12),
                                      Text(_current!.question,
                                          style: const TextStyle(
                                              fontSize: 16, height: 1.5)),
                                      if (_showHint && _current!.hint != null) ...[
                                        const SizedBox(height: 12),
                                        Container(
                                          width: double.infinity,
                                          padding: const EdgeInsets.all(10),
                                          decoration: BoxDecoration(
                                            color: Colors.blue.shade50,
                                            borderRadius:
                                                BorderRadius.circular(6),
                                          ),
                                          child: RichText(
                                              text: TextSpan(
                                            style: DefaultTextStyle.of(context)
                                                .style,
                                            children: [
                                              const TextSpan(
                                                  text: 'Hint. ',
                                                  style: TextStyle(
                                                      fontWeight:
                                                          FontWeight.w700)),
                                              TextSpan(text: _current!.hint!),
                                            ],
                                          )),
                                        ),
                                      ],
                                      if (_showAnswer &&
                                          _current!.answer != null) ...[
                                        const SizedBox(height: 12),
                                        Container(
                                          width: double.infinity,
                                          padding: const EdgeInsets.all(10),
                                          decoration: BoxDecoration(
                                            color: Colors.green.shade50,
                                            borderRadius:
                                                BorderRadius.circular(6),
                                          ),
                                          child: RichText(
                                              text: TextSpan(
                                            style: DefaultTextStyle.of(context)
                                                .style,
                                            children: [
                                              const TextSpan(
                                                  text: 'Answer. ',
                                                  style: TextStyle(
                                                      fontWeight:
                                                          FontWeight.w700)),
                                              TextSpan(
                                                  text: _current!.answer!),
                                            ],
                                          )),
                                        ),
                                      ],
                                      const SizedBox(height: 12),
                                      Wrap(
                                        spacing: 8,
                                        runSpacing: 8,
                                        children: [
                                          if (!_showHint &&
                                              _list[_idx].hasHint)
                                            OutlinedButton(
                                                onPressed: _revealHint,
                                                child: const Text('Show hint')),
                                          if (!_showAnswer)
                                            OutlinedButton(
                                                onPressed: _revealAnswer,
                                                child:
                                                    const Text('Reveal answer')),
                                          if (_showAnswer && !_logged) ...[
                                            FilledButton.icon(
                                              icon: const Icon(
                                                  Icons.sentiment_satisfied_alt),
                                              label: const Text('Got it'),
                                              onPressed: () => _log(true),
                                            ),
                                            OutlinedButton.icon(
                                              icon: const Icon(
                                                  Icons.sentiment_dissatisfied),
                                              label: const Text('Stumped me'),
                                              onPressed: () => _log(false),
                                            ),
                                          ],
                                          if (_logged)
                                            const Chip(
                                                label: Text('Logged'),
                                                backgroundColor:
                                                    Color(0xFFC8E6C9)),
                                        ],
                                      ),
                                    ],
                                  ),
                                ),
                              ),
                            ),
                    ),
                    SafeArea(
                      top: false,
                      child: Padding(
                        padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
                        child: Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            TextButton.icon(
                              icon: const Icon(Icons.navigate_before),
                              label: const Text('Previous'),
                              onPressed: () => _go(-1),
                            ),
                            TextButton.icon(
                              icon: const Icon(Icons.navigate_next),
                              label: const Text('Next'),
                              onPressed: () => _go(1),
                            ),
                          ],
                        ),
                      ),
                    ),
                  ],
                ),
    );
  }
}
