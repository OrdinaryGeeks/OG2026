import 'package:flutter/material.dart';
import 'package:intl/intl.dart';

import '../models/diary_entry.dart';
import '../models/group.dart';
import '../models/progress_photo.dart';
import '../services/diary_service.dart';
import '../services/groups_service.dart';
import '../services/progress_photos_service.dart';

/// User's own diary timeline. Each entry can be expanded to view stats +
/// chosen progress photos. Tap the `+` to author a new entry, or pick a
/// group above the list to read entries other members shared.
class DiaryScreen extends StatefulWidget {
  const DiaryScreen({super.key});

  @override
  State<DiaryScreen> createState() => _DiaryScreenState();
}

class _DiaryScreenState extends State<DiaryScreen> {
  bool _busy = false;
  String? _error;

  /// Selected group context: null = my own diary, non-null = group feed.
  AccountabilityGroup? _viewingGroup;
  List<AccountabilityGroup> _myGroups = const [];
  List<DiaryEntry> _entries = const [];

  @override
  void initState() {
    super.initState();
    _loadAll();
  }

  Future<void> _loadAll() async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final groups = await GroupsService.instance.list(mine: true);
      final entries = _viewingGroup == null
          ? await DiaryService.instance.listMine()
          : await DiaryService.instance.listForGroup(_viewingGroup!.id);
      if (!mounted) return;
      setState(() {
        _myGroups = groups;
        _entries = entries;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _refreshEntries() async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final entries = _viewingGroup == null
          ? await DiaryService.instance.listMine()
          : await DiaryService.instance.listForGroup(_viewingGroup!.id);
      if (!mounted) return;
      setState(() => _entries = entries);
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _newEntry() async {
    final changed = await Navigator.push<bool>(
      context,
      MaterialPageRoute(
        builder: (_) => DiaryEntryEditScreen(initial: null, myGroups: _myGroups),
      ),
    );
    if (changed == true) await _refreshEntries();
  }

  Future<void> _openEntry(DiaryEntry entry) async {
    // Group views are read-only; only let owners edit their own entries.
    final mineOnly = _viewingGroup == null;
    final changed = await Navigator.push<bool>(
      context,
      MaterialPageRoute(
        builder: (_) => mineOnly
            ? DiaryEntryEditScreen(initial: entry, myGroups: _myGroups)
            : _DiaryEntryReadScreen(entry: entry),
      ),
    );
    if (changed == true) await _refreshEntries();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Diary'),
        actions: [
          if (_viewingGroup == null)
            IconButton(
              icon: const Icon(Icons.add),
              tooltip: 'New entry',
              onPressed: _newEntry,
            ),
        ],
      ),
      body: Column(
        children: [
          _ScopeBar(
            viewingGroup: _viewingGroup,
            myGroups: _myGroups,
            onChanged: (g) {
              setState(() => _viewingGroup = g);
              _refreshEntries();
            },
          ),
          if (_error != null)
            Container(
              width: double.infinity,
              padding: const EdgeInsets.all(12),
              color: Theme.of(context).colorScheme.errorContainer,
              child: Text(_error!,
                  style: TextStyle(
                      color: Theme.of(context).colorScheme.onErrorContainer)),
            ),
          Expanded(
            child: _busy
                ? const Center(child: CircularProgressIndicator())
                : _entries.isEmpty
                    ? Center(
                        child: Padding(
                          padding: const EdgeInsets.all(24),
                          child: Text(
                            _viewingGroup == null
                                ? 'No diary entries yet. Tap + to write your first.'
                                : 'No entries shared to this group yet.',
                            textAlign: TextAlign.center,
                          ),
                        ),
                      )
                    : RefreshIndicator(
                        onRefresh: _refreshEntries,
                        child: ListView.builder(
                          padding: const EdgeInsets.all(8),
                          itemCount: _entries.length,
                          itemBuilder: (_, i) {
                            final e = _entries[i];
                            return _EntryCard(
                              entry: e,
                              groupName: _myGroups
                                  .where((g) => g.id == e.sharedToGroupId)
                                  .map((g) => g.name)
                                  .cast<String?>()
                                  .firstWhere((_) => true, orElse: () => null),
                              onTap: () => _openEntry(e),
                            );
                          },
                        ),
                      ),
          ),
        ],
      ),
    );
  }
}

class _ScopeBar extends StatelessWidget {
  const _ScopeBar({
    required this.viewingGroup,
    required this.myGroups,
    required this.onChanged,
  });
  final AccountabilityGroup? viewingGroup;
  final List<AccountabilityGroup> myGroups;
  final ValueChanged<AccountabilityGroup?> onChanged;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
      child: SingleChildScrollView(
        scrollDirection: Axis.horizontal,
        child: Row(
          children: [
            ChoiceChip(
              label: const Text('My diary'),
              selected: viewingGroup == null,
              onSelected: (_) => onChanged(null),
            ),
            const SizedBox(width: 8),
            for (final g in myGroups) ...[
              ChoiceChip(
                label: Text(g.name),
                selected: viewingGroup?.id == g.id,
                onSelected: (_) => onChanged(g),
              ),
              const SizedBox(width: 8),
            ],
          ],
        ),
      ),
    );
  }
}

class _EntryCard extends StatelessWidget {
  const _EntryCard({
    required this.entry,
    required this.groupName,
    required this.onTap,
  });
  final DiaryEntry entry;
  final String? groupName;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: InkWell(
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          entry.title ?? DateFormat.yMMMMd().format(entry.entryDate),
                          style: Theme.of(context).textTheme.titleMedium,
                        ),
                        if (entry.title != null)
                          Text(
                            DateFormat.yMMMMd().format(entry.entryDate),
                            style: Theme.of(context).textTheme.bodySmall,
                          ),
                        if (entry.authorDisplayName != null)
                          Padding(
                            padding: const EdgeInsets.only(top: 2),
                            child: Text(
                              'by ${entry.authorDisplayName}',
                              style: Theme.of(context).textTheme.bodySmall,
                            ),
                          ),
                      ],
                    ),
                  ),
                  if (groupName != null)
                    Chip(
                      label: Text('→ $groupName',
                          style: const TextStyle(fontSize: 11)),
                      visualDensity: VisualDensity.compact,
                    ),
                ],
              ),
              const SizedBox(height: 8),
              _StatsRow(entry: entry),
              if (entry.body != null && entry.body!.isNotEmpty) ...[
                const SizedBox(height: 8),
                Text(entry.body!,
                    maxLines: 3, overflow: TextOverflow.ellipsis),
              ],
              if (entry.photos.isNotEmpty) ...[
                const SizedBox(height: 8),
                SizedBox(
                  height: 90,
                  child: ListView.separated(
                    scrollDirection: Axis.horizontal,
                    itemCount: entry.photos.length,
                    separatorBuilder: (_, __) => const SizedBox(width: 6),
                    itemBuilder: (_, i) => _PhotoThumb(photo: entry.photos[i]),
                  ),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class _StatsRow extends StatelessWidget {
  const _StatsRow({required this.entry});
  final DiaryEntry entry;

  @override
  Widget build(BuildContext context) {
    final chips = <Widget>[];
    void add(String label, String? value) {
      if (value == null) return;
      chips.add(Chip(
        label: Text('$label: $value', style: const TextStyle(fontSize: 12)),
        visualDensity: VisualDensity.compact,
      ));
    }
    add('Bodyweight', entry.bodyweightLbs == null
        ? null
        : '${entry.bodyweightLbs!.toStringAsFixed(1)} lbs');
    add('Body fat', entry.bodyFatPct == null
        ? null
        : '${entry.bodyFatPct!.toStringAsFixed(1)}%');
    add('Calories in', entry.caloriesIn?.toString());
    add('Calories out', entry.caloriesOut?.toString());
    add('Workouts', entry.workoutsCompleted?.toString());
    if (chips.isEmpty) return const SizedBox.shrink();
    return Wrap(spacing: 6, runSpacing: 4, children: chips);
  }
}

class _PhotoThumb extends StatelessWidget {
  const _PhotoThumb({required this.photo});
  final ProgressPhoto photo;

  @override
  Widget build(BuildContext context) {
    return ClipRRect(
      borderRadius: BorderRadius.circular(6),
      child: Image.network(
        photo.viewUrl,
        width: 70, height: 90, fit: BoxFit.cover,
        errorBuilder: (_, __, ___) => Container(
          width: 70, height: 90, color: Colors.grey.shade300,
          child: const Icon(Icons.broken_image, size: 18),
        ),
      ),
    );
  }
}

class _DiaryEntryReadScreen extends StatelessWidget {
  const _DiaryEntryReadScreen({required this.entry});
  final DiaryEntry entry;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(entry.title ?? DateFormat.yMMMd().format(entry.entryDate)),
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Text(DateFormat.yMMMMd().format(entry.entryDate),
              style: Theme.of(context).textTheme.titleSmall),
          if (entry.authorDisplayName != null)
            Padding(
              padding: const EdgeInsets.only(top: 4),
              child: Text('by ${entry.authorDisplayName}',
                  style: Theme.of(context).textTheme.bodySmall),
            ),
          const SizedBox(height: 12),
          _StatsRow(entry: entry),
          if (entry.body != null && entry.body!.isNotEmpty) ...[
            const SizedBox(height: 16),
            Text(entry.body!),
          ],
          if (entry.photos.isNotEmpty) ...[
            const SizedBox(height: 16),
            for (final p in entry.photos)
              Padding(
                padding: const EdgeInsets.only(bottom: 12),
                child: AspectRatio(
                  aspectRatio: 3 / 4,
                  child: ClipRRect(
                    borderRadius: BorderRadius.circular(8),
                    child: Image.network(p.viewUrl, fit: BoxFit.cover),
                  ),
                ),
              ),
          ],
        ],
      ),
    );
  }
}

class DiaryEntryEditScreen extends StatefulWidget {
  const DiaryEntryEditScreen({
    super.key,
    required this.initial,
    required this.myGroups,
  });
  final DiaryEntry? initial;
  final List<AccountabilityGroup> myGroups;

  @override
  State<DiaryEntryEditScreen> createState() => _DiaryEntryEditScreenState();
}

class _DiaryEntryEditScreenState extends State<DiaryEntryEditScreen> {
  late DateTime _entryDate =
      widget.initial?.entryDate ?? DateTime.now();
  late final TextEditingController _title =
      TextEditingController(text: widget.initial?.title ?? '');
  late final TextEditingController _body =
      TextEditingController(text: widget.initial?.body ?? '');
  late final TextEditingController _bodyweight = TextEditingController(
      text: widget.initial?.bodyweightLbs?.toStringAsFixed(1) ?? '');
  late final TextEditingController _bodyFat = TextEditingController(
      text: widget.initial?.bodyFatPct?.toStringAsFixed(1) ?? '');
  late final TextEditingController _caloriesIn = TextEditingController(
      text: widget.initial?.caloriesIn?.toString() ?? '');
  late final TextEditingController _caloriesOut = TextEditingController(
      text: widget.initial?.caloriesOut?.toString() ?? '');
  late final TextEditingController _workouts = TextEditingController(
      text: widget.initial?.workoutsCompleted?.toString() ?? '');

  late Set<int> _selectedPhotoIds = {
    ...?widget.initial?.photos.map((p) => p.progressPhotoId),
  };
  late String? _sharedGroupId;

  bool _loadingPhotos = true;
  List<ProgressPhoto> _allPhotos = const [];
  bool _saving = false;
  bool _deleting = false;

  @override
  void initState() {
    super.initState();
    _sharedGroupId = widget.initial?.sharedToGroupId;
    _loadPhotos();
  }

  @override
  void dispose() {
    _title.dispose();
    _body.dispose();
    _bodyweight.dispose();
    _bodyFat.dispose();
    _caloriesIn.dispose();
    _caloriesOut.dispose();
    _workouts.dispose();
    super.dispose();
  }

  Future<void> _loadPhotos() async {
    try {
      final rows = await ProgressPhotosService.instance.list();
      if (!mounted) return;
      setState(() {
        _allPhotos = rows;
        _loadingPhotos = false;
      });
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
      setState(() => _loadingPhotos = false);
    }
  }

  Future<void> _pickDate() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _entryDate,
      firstDate: DateTime(2020),
      lastDate: DateTime(2100),
    );
    if (picked != null) setState(() => _entryDate = picked);
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      double? parseD(TextEditingController c) =>
          c.text.trim().isEmpty ? null : double.tryParse(c.text.trim());
      int? parseI(TextEditingController c) =>
          c.text.trim().isEmpty ? null : int.tryParse(c.text.trim());

      if (widget.initial == null) {
        await DiaryService.instance.create(
          entryDate: _entryDate,
          title: _title.text.trim().isEmpty ? null : _title.text.trim(),
          body: _body.text.trim().isEmpty ? null : _body.text.trim(),
          bodyweightLbs: parseD(_bodyweight),
          bodyFatPct: parseD(_bodyFat),
          caloriesIn: parseI(_caloriesIn),
          caloriesOut: parseI(_caloriesOut),
          workoutsCompleted: parseI(_workouts),
          progressPhotoIds: _selectedPhotoIds.toList(),
          sharedToGroupId: _sharedGroupId,
        );
      } else {
        await DiaryService.instance.update(
          widget.initial!.diaryEntryId,
          entryDate: _entryDate,
          title: _title.text.trim().isEmpty ? '' : _title.text.trim(),
          body: _body.text.trim().isEmpty ? '' : _body.text.trim(),
          bodyweightLbs: parseD(_bodyweight),
          bodyFatPct: parseD(_bodyFat),
          caloriesIn: parseI(_caloriesIn),
          caloriesOut: parseI(_caloriesOut),
          workoutsCompleted: parseI(_workouts),
          progressPhotoIds: _selectedPhotoIds.toList(),
          sharedToGroupId: _sharedGroupId,
          unshare: _sharedGroupId == null && widget.initial!.sharedToGroupId != null,
        );
      }
      if (!mounted) return;
      Navigator.pop(context, true);
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Future<void> _delete() async {
    if (widget.initial == null) return;
    final ok = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Delete diary entry?'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
          TextButton(onPressed: () => Navigator.pop(context, true), child: const Text('Delete')),
        ],
      ),
    );
    if (ok != true) return;
    setState(() => _deleting = true);
    try {
      await DiaryService.instance.delete(widget.initial!.diaryEntryId);
      if (!mounted) return;
      Navigator.pop(context, true);
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
    } finally {
      if (mounted) setState(() => _deleting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(widget.initial == null ? 'New Diary Entry' : 'Edit Diary Entry'),
        actions: [
          if (widget.initial != null)
            IconButton(
              icon: const Icon(Icons.delete_outline),
              onPressed: _deleting ? null : _delete,
              tooltip: 'Delete',
            ),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          ListTile(
            contentPadding: EdgeInsets.zero,
            title: const Text('Entry date'),
            subtitle: Text(DateFormat.yMMMMd().format(_entryDate)),
            trailing: const Icon(Icons.calendar_today, size: 18),
            onTap: _pickDate,
          ),
          TextField(
            controller: _title,
            decoration: const InputDecoration(labelText: 'Title (optional)'),
          ),
          const SizedBox(height: 12),
          TextField(
            controller: _body,
            decoration: const InputDecoration(labelText: 'Body / notes'),
            maxLines: 5,
          ),
          const SizedBox(height: 16),
          _NumberField(label: 'Bodyweight (lbs)', controller: _bodyweight, decimal: true),
          _NumberField(label: 'Body fat %', controller: _bodyFat, decimal: true),
          _NumberField(label: 'Calories in', controller: _caloriesIn),
          _NumberField(label: 'Calories out', controller: _caloriesOut),
          _NumberField(label: 'Workouts completed', controller: _workouts),
          const SizedBox(height: 16),
          DropdownButtonFormField<String?>(
            value: _sharedGroupId,
            decoration: const InputDecoration(labelText: 'Share with group'),
            items: [
              const DropdownMenuItem<String?>(value: null, child: Text('(private)')),
              for (final g in widget.myGroups)
                DropdownMenuItem<String?>(value: g.id, child: Text(g.name)),
            ],
            onChanged: (v) => setState(() => _sharedGroupId = v),
          ),
          const SizedBox(height: 24),
          Text('Illustrate with photos',
              style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          if (_loadingPhotos)
            const Padding(
              padding: EdgeInsets.symmetric(vertical: 16),
              child: Center(child: CircularProgressIndicator()),
            )
          else if (_allPhotos.isEmpty)
            const Text(
              'No progress photos available. Upload some from the Progress Photos screen first.',
            )
          else
            Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                for (final p in _allPhotos)
                  GestureDetector(
                    onTap: () => setState(() {
                      if (_selectedPhotoIds.contains(p.progressPhotoId)) {
                        _selectedPhotoIds.remove(p.progressPhotoId);
                      } else {
                        _selectedPhotoIds.add(p.progressPhotoId);
                      }
                    }),
                    child: Stack(
                      children: [
                        Container(
                          width: 90, height: 110,
                          decoration: BoxDecoration(
                            borderRadius: BorderRadius.circular(6),
                            border: Border.all(
                              color: _selectedPhotoIds.contains(p.progressPhotoId)
                                  ? Theme.of(context).colorScheme.primary
                                  : Colors.transparent,
                              width: 3,
                            ),
                          ),
                          child: ClipRRect(
                            borderRadius: BorderRadius.circular(4),
                            child: Opacity(
                              opacity: _selectedPhotoIds.contains(p.progressPhotoId) ? 1 : 0.55,
                              child: Image.network(p.viewUrl, fit: BoxFit.cover),
                            ),
                          ),
                        ),
                        if (_selectedPhotoIds.contains(p.progressPhotoId))
                          const Positioned(
                            top: 4, right: 4,
                            child: Icon(Icons.check_circle, color: Colors.white, size: 22),
                          ),
                      ],
                    ),
                  ),
              ],
            ),
          const SizedBox(height: 24),
          FilledButton(
            onPressed: _saving ? null : _save,
            child: Text(_saving ? 'Saving…' : 'Save'),
          ),
        ],
      ),
    );
  }
}

class _NumberField extends StatelessWidget {
  const _NumberField({
    required this.label,
    required this.controller,
    this.decimal = false,
  });
  final String label;
  final TextEditingController controller;
  final bool decimal;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: TextField(
        controller: controller,
        keyboardType: TextInputType.numberWithOptions(decimal: decimal),
        decoration: InputDecoration(labelText: label),
      ),
    );
  }
}
