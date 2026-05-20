import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../api_client.dart';
import '../api_models.dart';
import '../theme.dart';
import '../widgets.dart';

class ScheduleScreen extends StatefulWidget {
  final AtelierApi api;
  const ScheduleScreen({super.key, required this.api});

  @override
  State<ScheduleScreen> createState() => _ScheduleScreenState();
}

class _ScheduleScreenState extends State<ScheduleScreen> {
  List<Vendor>? _vendors;
  Vendor? _active;
  Future<_ScheduleData>? _scheduleFuture;
  String? _initError;
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _bootstrap();
  }

  Future<void> _bootstrap() async {
    setState(() {
      _loading = true;
      _initError = null;
    });
    try {
      final mine = await widget.api.myVendors();
      if (!mounted) return;
      if (mine.isEmpty) {
        setState(() {
          _initError = "No vendor is linked to this account yet. Ask an admin to set one up.";
          _loading = false;
        });
        return;
      }
      setState(() {
        _vendors = mine;
        _active = mine.first;
        _loading = false;
      });
      _refreshSchedule();
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _initError = e.toString();
        _loading = false;
      });
    }
  }

  void _refreshSchedule() {
    final active = _active;
    if (active == null) return;
    setState(() {
      _scheduleFuture = _fetch(active);
    });
  }

  Future<_ScheduleData> _fetch(Vendor v) async {
    final results = await Future.wait([
      widget.api.listSchedule(v.id),
      widget.api.listTimeOff(v.id),
    ]);
    return _ScheduleData(
      rules: results[0] as List<ScheduleRule>,
      timeOff: results[1] as List<TimeOff>,
    );
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) {
      return const Scaffold(body: LoadingView());
    }
    if (_initError != null) {
      return Scaffold(
        body: ErrorView(message: _initError!, onRetry: _bootstrap),
      );
    }
    final active = _active!;
    return RefreshIndicator(
      color: AppTheme.ink,
      onRefresh: () async => _refreshSchedule(),
      child: FutureBuilder<_ScheduleData>(
        future: _scheduleFuture,
        builder: (context, snap) {
          if (snap.connectionState == ConnectionState.waiting) {
            return ListView(children: const [LoadingView()]);
          }
          if (snap.hasError) {
            return ListView(children: [
              ErrorView(
                message: snap.error.toString(),
                onRetry: _refreshSchedule,
              ),
            ]);
          }
          final data = snap.data!;
          return _content(context, active, data);
        },
      ),
    );
  }

  Widget _content(BuildContext context, Vendor active, _ScheduleData data) {
    return ListView(
      padding: const EdgeInsets.fromLTRB(20, 16, 20, 40),
      children: [
        Text('YOUR HOURS',
            style: AppTheme.mono(size: 10, letterSpacing: 1.5)),
        const SizedBox(height: 10),
        RichText(
          text: TextSpan(
            style: AppTheme.serif(
              size: 42,
              weight: FontWeight.w300,
              letterSpacing: -1.2,
              height: 1.05,
            ),
            children: [
              const TextSpan(text: 'When you '),
              TextSpan(
                text: 'open.',
                style: AppTheme.serif(
                  size: 42,
                  style: FontStyle.italic,
                  color: AppTheme.inkSoft,
                  letterSpacing: -1.2,
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 10),
        if ((_vendors?.length ?? 0) > 1)
          _vendorSwitcher()
        else
          Text(active.name, style: AppTheme.mono(size: 12)),
        const SizedBox(height: 6),
        Text(
          active.bufferMinutes > 0
              ? 'Times in ${active.timeZoneId} · ${active.bufferMinutes}-min buffer between bookings'
              : 'Times in ${active.timeZoneId}',
          style: AppTheme.mono(size: 10),
        ),
        const SizedBox(height: 30),

        SectionHead(
          number: '01',
          title: 'Weekly hours',
          meta: '${data.rules.length} blocks',
        ),
        ..._buildWeek(data.rules),
        const SizedBox(height: 12),
        PrimaryButton(
          label: 'Add a block',
          onPressed: () => _addRule(context),
          trailing: Icons.add,
          expand: true,
        ),

        const SizedBox(height: 36),
        SectionHead(
          number: '02',
          title: 'Time off',
          meta: '${data.timeOff.length} upcoming',
        ),
        if (data.timeOff.isEmpty)
          Container(
            padding: const EdgeInsets.all(28),
            alignment: Alignment.center,
            decoration: BoxDecoration(
              color: Colors.white,
              border: Border.all(color: AppTheme.creamDeep),
            ),
            child: Text(
              'No time off scheduled.',
              style: AppTheme.serif(
                size: 16,
                style: FontStyle.italic,
                color: AppTheme.muted,
              ),
            ),
          )
        else
          ...data.timeOff.map((t) => _timeOffRow(t)),
        const SizedBox(height: 12),
        PrimaryButton(
          label: 'Block off time',
          onPressed: () => _addTimeOff(context),
          trailing: Icons.add,
          expand: true,
        ),
      ],
    );
  }

  Widget _vendorSwitcher() {
    final vendors = _vendors!;
    return Container(
      decoration: BoxDecoration(border: Border.all(color: AppTheme.creamDeep)),
      child: PopupMenuButton<Vendor>(
        initialValue: _active,
        onSelected: (v) {
          setState(() => _active = v);
          _refreshSchedule();
        },
        itemBuilder: (_) => vendors
            .map((v) => PopupMenuItem<Vendor>(
                  value: v,
                  child: Text(v.name, style: AppTheme.serif(size: 16)),
                ))
            .toList(),
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
          child: Row(
            children: [
              Expanded(
                child: Text(
                  _active!.name,
                  style: AppTheme.serif(size: 18, letterSpacing: -0.3),
                ),
              ),
              const Icon(Icons.unfold_more, size: 18, color: AppTheme.muted),
            ],
          ),
        ),
      ),
    );
  }

  List<Widget> _buildWeek(List<ScheduleRule> rules) {
    const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday',
                      'Thursday', 'Friday', 'Saturday'];
    final byDay = <int, List<ScheduleRule>>{};
    for (final r in rules) {
      byDay.putIfAbsent(r.dayOfWeek, () => []).add(r);
    }
    final result = <Widget>[];
    for (var i = 0; i < 7; i++) {
      final dayRules = (byDay[i] ?? [])
        ..sort((a, b) => a.startMinute.compareTo(b.startMinute));
      result.add(_DayRow(
        dayLabel: dayNames[i],
        rules: dayRules,
        onDelete: (r) => _deleteRule(r),
      ));
    }
    return result;
  }

  Widget _timeOffRow(TimeOff t) {
    final fmt = DateFormat('EEE, MMM d · HH:mm');
    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        border: const Border(
          left: BorderSide(width: 3, color: AppTheme.accent),
        ),
      ),
      child: Row(
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  t.reason ?? 'Time off',
                  style: AppTheme.serif(size: 18, letterSpacing: -0.3),
                ),
                const SizedBox(height: 4),
                Text(
                  '${fmt.format(t.startsAt.toLocal())}  →  ${fmt.format(t.endsAt.toLocal())}',
                  style: AppTheme.mono(size: 11),
                ),
              ],
            ),
          ),
          IconButton(
            icon: const Icon(Icons.close, size: 18, color: AppTheme.muted),
            onPressed: () => _deleteTimeOff(t),
          ),
        ],
      ),
    );
  }

  // ─── Actions ────────────────────────────────────────────
  Future<void> _addRule(BuildContext context) async {
    final active = _active;
    if (active == null) return;
    final created = await showModalBottomSheet<ScheduleRule>(
      context: context,
      isScrollControlled: true,
      backgroundColor: AppTheme.cream,
      builder: (_) => _AddRuleSheet(api: widget.api, vendorId: active.id),
    );
    if (created != null) _refreshSchedule();
  }

  Future<void> _deleteRule(ScheduleRule rule) async {
    final active = _active;
    if (active == null) return;
    try {
      await widget.api.deleteScheduleRule(active.id, rule.id);
      _refreshSchedule();
    } catch (e) {
      _showError(e.toString());
    }
  }

  Future<void> _addTimeOff(BuildContext context) async {
    final active = _active;
    if (active == null) return;
    final created = await showModalBottomSheet<TimeOff>(
      context: context,
      isScrollControlled: true,
      backgroundColor: AppTheme.cream,
      builder: (_) => _AddTimeOffSheet(api: widget.api, vendorId: active.id),
    );
    if (created != null) _refreshSchedule();
  }

  Future<void> _deleteTimeOff(TimeOff t) async {
    final active = _active;
    if (active == null) return;
    try {
      await widget.api.deleteTimeOff(active.id, t.id);
      _refreshSchedule();
    } catch (e) {
      _showError(e.toString());
    }
  }

  void _showError(String msg) {
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        backgroundColor: AppTheme.ink,
        content: Text(msg, style: AppTheme.sans(color: AppTheme.cream)),
      ),
    );
  }
}

class _ScheduleData {
  final List<ScheduleRule> rules;
  final List<TimeOff> timeOff;
  _ScheduleData({required this.rules, required this.timeOff});
}

// ──────────────────────────────────────────────────────────────
class _DayRow extends StatelessWidget {
  final String dayLabel;
  final List<ScheduleRule> rules;
  final void Function(ScheduleRule) onDelete;

  const _DayRow({
    required this.dayLabel,
    required this.rules,
    required this.onDelete,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 14),
      decoration: const BoxDecoration(
        border: Border(bottom: BorderSide(color: AppTheme.creamDeep)),
      ),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 88,
            child: Text(
              dayLabel,
              style: AppTheme.serif(size: 16, letterSpacing: -0.2),
            ),
          ),
          Expanded(
            child: rules.isEmpty
                ? Text(
                    'Closed',
                    style: AppTheme.sans(
                      size: 13,
                      color: AppTheme.muted,
                      letterSpacing: 0.3,
                    ),
                  )
                : Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: rules.map((r) {
                      return Padding(
                        padding: const EdgeInsets.only(bottom: 4),
                        child: Row(
                          children: [
                            Expanded(
                              child: Text(
                                '${r.formatRange()}   ·   ${r.slotMinutes} min slots',
                                style: AppTheme.mono(size: 12),
                              ),
                            ),
                            GestureDetector(
                              onTap: () => onDelete(r),
                              child: const Padding(
                                padding: EdgeInsets.all(4),
                                child: Icon(Icons.close,
                                    size: 14, color: AppTheme.muted),
                              ),
                            ),
                          ],
                        ),
                      );
                    }).toList(),
                  ),
          ),
        ],
      ),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class _AddRuleSheet extends StatefulWidget {
  final AtelierApi api;
  final String vendorId;
  const _AddRuleSheet({required this.api, required this.vendorId});

  @override
  State<_AddRuleSheet> createState() => _AddRuleSheetState();
}

class _AddRuleSheetState extends State<_AddRuleSheet> {
  int _day = 1; // Monday default
  TimeOfDay _start = const TimeOfDay(hour: 10, minute: 0);
  TimeOfDay _end = const TimeOfDay(hour: 18, minute: 0);
  int _slot = 30;
  bool _saving = false;

  Future<void> _save() async {
    final startMin = _start.hour * 60 + _start.minute;
    final endMin = _end.hour * 60 + _end.minute;
    if (endMin <= startMin) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          backgroundColor: AppTheme.ink,
          content: Text('End must be after start.',
              style: AppTheme.sans(color: AppTheme.cream)),
        ),
      );
      return;
    }
    setState(() => _saving = true);
    try {
      final rule = await widget.api.addScheduleRule(
        vendorId: widget.vendorId,
        dayOfWeek: _day,
        startMinute: startMin,
        endMinute: endMin,
        slotMinutes: _slot,
      );
      if (mounted) Navigator.of(context).pop(rule);
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          backgroundColor: AppTheme.ink,
          content:
              Text(e.toString(), style: AppTheme.sans(color: AppTheme.cream)),
        ),
      );
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.fromLTRB(
        24, 24, 24, MediaQuery.of(context).viewInsets.bottom + 24,
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            'NEW WEEKLY BLOCK',
            style: AppTheme.mono(size: 10, letterSpacing: 1.5),
          ),
          const SizedBox(height: 10),
          Text(
            'Add hours',
            style: AppTheme.serif(
              size: 32,
              weight: FontWeight.w300,
              letterSpacing: -1.0,
              height: 1.0,
            ),
          ),
          const SizedBox(height: 24),
          _label('Day of week'),
          _DaySelector(value: _day, onChanged: (v) => setState(() => _day = v)),
          const SizedBox(height: 18),
          Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    _label('Start'),
                    _TimePill(
                      time: _start,
                      onTap: () async {
                        final picked = await _pickTime(_start);
                        if (picked != null) setState(() => _start = picked);
                      },
                    ),
                  ],
                ),
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    _label('End'),
                    _TimePill(
                      time: _end,
                      onTap: () async {
                        final picked = await _pickTime(_end);
                        if (picked != null) setState(() => _end = picked);
                      },
                    ),
                  ],
                ),
              ),
            ],
          ),
          const SizedBox(height: 18),
          _label('Slot length'),
          Wrap(
            spacing: 8,
            children: [15, 30, 45, 60, 90, 120].map((mins) {
              final active = _slot == mins;
              return GestureDetector(
                onTap: () => setState(() => _slot = mins),
                child: Container(
                  padding: const EdgeInsets.symmetric(
                      horizontal: 14, vertical: 10),
                  decoration: BoxDecoration(
                    color: active ? AppTheme.ink : Colors.white,
                    border: Border.all(
                      color: active ? AppTheme.ink : AppTheme.creamDeep,
                    ),
                  ),
                  child: Text(
                    '$mins min',
                    style: AppTheme.mono(
                      size: 11,
                      color: active ? AppTheme.cream : AppTheme.ink,
                    ),
                  ),
                ),
              );
            }).toList(),
          ),
          const SizedBox(height: 24),
          PrimaryButton(
            label: _saving ? 'Saving…' : 'Save block',
            onPressed: _saving ? null : _save,
            expand: true,
          ),
        ],
      ),
    );
  }

  Future<TimeOfDay?> _pickTime(TimeOfDay initial) {
    return showTimePicker(
      context: context,
      initialTime: initial,
      builder: (ctx, child) => Theme(
        data: Theme.of(ctx).copyWith(
          colorScheme: const ColorScheme.light(
            primary: AppTheme.ink,
            onPrimary: AppTheme.cream,
            surface: AppTheme.cream,
            onSurface: AppTheme.ink,
          ),
        ),
        child: child!,
      ),
    );
  }

  Widget _label(String text) => Padding(
        padding: const EdgeInsets.only(bottom: 8),
        child: Text(
          text.toUpperCase(),
          style: AppTheme.mono(size: 10, letterSpacing: 1.4),
        ),
      );
}

class _DaySelector extends StatelessWidget {
  final int value;
  final ValueChanged<int> onChanged;
  const _DaySelector({required this.value, required this.onChanged});

  @override
  Widget build(BuildContext context) {
    const labels = ['S', 'M', 'T', 'W', 'T', 'F', 'S'];
    return Row(
      children: List.generate(7, (i) {
        final active = i == value;
        return Expanded(
          child: GestureDetector(
            onTap: () => onChanged(i),
            child: Container(
              margin: EdgeInsets.only(right: i < 6 ? 6 : 0),
              padding: const EdgeInsets.symmetric(vertical: 14),
              alignment: Alignment.center,
              decoration: BoxDecoration(
                color: active ? AppTheme.ink : Colors.white,
                border: Border.all(
                  color: active ? AppTheme.ink : AppTheme.creamDeep,
                ),
              ),
              child: Text(
                labels[i],
                style: AppTheme.serif(
                  size: 16,
                  color: active ? AppTheme.cream : AppTheme.ink,
                ),
              ),
            ),
          ),
        );
      }),
    );
  }
}

class _TimePill extends StatelessWidget {
  final TimeOfDay time;
  final VoidCallback onTap;
  const _TimePill({required this.time, required this.onTap});

  @override
  Widget build(BuildContext context) {
    final h = time.hour.toString().padLeft(2, '0');
    final m = time.minute.toString().padLeft(2, '0');
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 14),
        decoration: BoxDecoration(
          color: Colors.white,
          border: Border.all(color: AppTheme.ink),
        ),
        child: Text(
          '$h:$m',
          style: AppTheme.serif(size: 22, letterSpacing: -0.3),
        ),
      ),
    );
  }
}

// ──────────────────────────────────────────────────────────────
class _AddTimeOffSheet extends StatefulWidget {
  final AtelierApi api;
  final String vendorId;
  const _AddTimeOffSheet({required this.api, required this.vendorId});

  @override
  State<_AddTimeOffSheet> createState() => _AddTimeOffSheetState();
}

class _AddTimeOffSheetState extends State<_AddTimeOffSheet> {
  DateTime? _start;
  DateTime? _end;
  final _reason = TextEditingController();
  bool _saving = false;

  @override
  void dispose() {
    _reason.dispose();
    super.dispose();
  }

  Future<void> _pickStart() async {
    final picked = await _pickDateTime(_start ?? DateTime.now());
    if (picked != null) {
      setState(() {
        _start = picked;
        _end ??= picked.add(const Duration(hours: 2));
      });
    }
  }

  Future<void> _pickEnd() async {
    final picked = await _pickDateTime(_end ??
        (_start?.add(const Duration(hours: 2)) ?? DateTime.now()));
    if (picked != null) setState(() => _end = picked);
  }

  Future<DateTime?> _pickDateTime(DateTime initial) async {
    final d = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: DateTime.now().subtract(const Duration(days: 1)),
      lastDate: DateTime.now().add(const Duration(days: 365)),
      builder: (ctx, child) => Theme(
        data: Theme.of(ctx).copyWith(
          colorScheme: const ColorScheme.light(
            primary: AppTheme.ink,
            onPrimary: AppTheme.cream,
            surface: AppTheme.cream,
            onSurface: AppTheme.ink,
          ),
        ),
        child: child!,
      ),
    );
    if (d == null) return null;
    if (!mounted) return null;
    final t = await showTimePicker(
      context: context,
      initialTime: TimeOfDay.fromDateTime(initial),
      builder: (ctx, child) => Theme(
        data: Theme.of(ctx).copyWith(
          colorScheme: const ColorScheme.light(
            primary: AppTheme.ink,
            onPrimary: AppTheme.cream,
            surface: AppTheme.cream,
            onSurface: AppTheme.ink,
          ),
        ),
        child: child!,
      ),
    );
    if (t == null) return null;
    return DateTime(d.year, d.month, d.day, t.hour, t.minute);
  }

  Future<void> _save() async {
    if (_start == null || _end == null) return;
    if (!_end!.isAfter(_start!)) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          backgroundColor: AppTheme.ink,
          content: Text('End must be after start.',
              style: AppTheme.sans(color: AppTheme.cream)),
        ),
      );
      return;
    }
    setState(() => _saving = true);
    try {
      final created = await widget.api.addTimeOff(
        vendorId: widget.vendorId,
        startsAtUtc: _start!.toUtc(),
        endsAtUtc: _end!.toUtc(),
        reason: _reason.text.trim().isEmpty ? null : _reason.text.trim(),
      );
      if (mounted) Navigator.of(context).pop(created);
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          backgroundColor: AppTheme.ink,
          content:
              Text(e.toString(), style: AppTheme.sans(color: AppTheme.cream)),
        ),
      );
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat('EEE, MMM d · HH:mm');
    return Padding(
      padding: EdgeInsets.fromLTRB(
        24, 24, 24, MediaQuery.of(context).viewInsets.bottom + 24,
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('TIME OFF',
              style: AppTheme.mono(size: 10, letterSpacing: 1.5)),
          const SizedBox(height: 10),
          Text(
            'Block off a window',
            style: AppTheme.serif(
              size: 32,
              weight: FontWeight.w300,
              letterSpacing: -1.0,
              height: 1.0,
            ),
          ),
          const SizedBox(height: 24),
          _label('Starts'),
          _pickerPill(
            label: _start == null ? 'Pick a date and time' : fmt.format(_start!),
            onTap: _pickStart,
          ),
          const SizedBox(height: 18),
          _label('Ends'),
          _pickerPill(
            label: _end == null ? 'Pick a date and time' : fmt.format(_end!),
            onTap: _pickEnd,
          ),
          const SizedBox(height: 18),
          _label('Reason (optional)'),
          Container(
            decoration: BoxDecoration(
              color: Colors.white,
              border: Border.all(color: AppTheme.ink),
            ),
            padding: const EdgeInsets.symmetric(horizontal: 14),
            child: TextField(
              controller: _reason,
              style: AppTheme.sans(size: 14),
              decoration: InputDecoration(
                border: InputBorder.none,
                hintText: 'Vacation, training, lunch…',
                hintStyle: AppTheme.sans(size: 14, color: AppTheme.muted),
                contentPadding: const EdgeInsets.symmetric(vertical: 16),
              ),
            ),
          ),
          const SizedBox(height: 24),
          PrimaryButton(
            label: _saving ? 'Saving…' : 'Save time off',
            onPressed:
                _saving || _start == null || _end == null ? null : _save,
            expand: true,
          ),
        ],
      ),
    );
  }

  Widget _label(String text) => Padding(
        padding: const EdgeInsets.only(bottom: 8),
        child: Text(
          text.toUpperCase(),
          style: AppTheme.mono(size: 10, letterSpacing: 1.4),
        ),
      );

  Widget _pickerPill({required String label, required VoidCallback onTap}) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 16),
        decoration: BoxDecoration(
          color: Colors.white,
          border: Border.all(color: AppTheme.ink),
        ),
        child: Row(
          children: [
            Expanded(
              child: Text(
                label,
                style: AppTheme.serif(size: 18, letterSpacing: -0.2),
              ),
            ),
            const Icon(Icons.calendar_today_outlined,
                size: 16, color: AppTheme.muted),
          ],
        ),
      ),
    );
  }
}
