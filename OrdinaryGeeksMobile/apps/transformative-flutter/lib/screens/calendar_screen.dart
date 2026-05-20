import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

import '../providers/app_provider.dart';

/// Self-contained month calendar. No external calendar dependency.
/// Days with logged exercises or meals get a colored dot. Tapping a day
/// jumps the home screen to that date and pops back.
class CalendarScreen extends StatefulWidget {
  const CalendarScreen({super.key});

  @override
  State<CalendarScreen> createState() => _CalendarScreenState();
}

class _CalendarScreenState extends State<CalendarScreen> {
  late DateTime _displayedMonth;
  Set<String> _activeDates = {};
  bool _loading = false;

  @override
  void initState() {
    super.initState();
    final today = DateTime.now();
    _displayedMonth = DateTime(today.year, today.month);
    _loadMonth();
  }

  Future<void> _loadMonth() async {
    setState(() => _loading = true);
    final provider = context.read<AppProvider>();
    final from = DateTime(_displayedMonth.year, _displayedMonth.month, 1);
    final to = DateTime(_displayedMonth.year, _displayedMonth.month + 1, 0);
    final dates = await provider.getActiveDatesInRange(from, to);
    if (mounted) {
      setState(() {
        _activeDates = dates;
        _loading = false;
      });
    }
  }

  void _shiftMonth(int delta) {
    setState(() {
      _displayedMonth =
          DateTime(_displayedMonth.year, _displayedMonth.month + delta);
    });
    _loadMonth();
  }

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Scaffold(
      appBar: AppBar(
        title: const Text('Calendar'),
        actions: [
          IconButton(
            icon: const Icon(Icons.today),
            tooltip: 'Today',
            onPressed: () {
              final today = DateTime.now();
              setState(() =>
                  _displayedMonth = DateTime(today.year, today.month));
              _loadMonth();
              _selectDay(today);
            },
          ),
        ],
      ),
      body: Column(
        children: [
          // Month header
          Padding(
            padding: const EdgeInsets.fromLTRB(8, 8, 8, 0),
            child: Row(
              children: [
                IconButton(
                  icon: const Icon(Icons.chevron_left),
                  onPressed: () => _shiftMonth(-1),
                ),
                Expanded(
                  child: GestureDetector(
                    onTap: _pickMonth,
                    child: Center(
                      child: Text(
                        DateFormat('MMMM yyyy').format(_displayedMonth),
                        style: Theme.of(context).textTheme.titleLarge?.copyWith(
                            fontWeight: FontWeight.bold),
                      ),
                    ),
                  ),
                ),
                IconButton(
                  icon: const Icon(Icons.chevron_right),
                  onPressed: () => _shiftMonth(1),
                ),
              ],
            ),
          ),
          if (_loading)
            const LinearProgressIndicator(minHeight: 2)
          else
            const SizedBox(height: 2),

          // Day-of-week header
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 4),
            child: Row(
              children: const ['S', 'M', 'T', 'W', 'T', 'F', 'S']
                  .map((d) => Expanded(
                          child: Center(
                        child: Text(d,
                            style: const TextStyle(
                                fontSize: 12,
                                fontWeight: FontWeight.bold)),
                      )))
                  .toList(),
            ),
          ),

          // Grid of days
          Expanded(
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 12),
              child: _MonthGrid(
                month: _displayedMonth,
                activeDates: _activeDates,
                onDayTap: _selectDay,
              ),
            ),
          ),

          // Legend
          Container(
            padding: const EdgeInsets.symmetric(vertical: 8, horizontal: 16),
            color: cs.surfaceContainerHighest.withOpacity(0.4),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                _Dot(color: cs.primary),
                const SizedBox(width: 4),
                const Text('Has logged data',
                    style: TextStyle(fontSize: 12)),
                const SizedBox(width: 24),
                _Dot(
                    color: cs.surfaceContainerHigh,
                    border: Border.all(color: cs.primary, width: 2)),
                const SizedBox(width: 4),
                const Text('Today',
                    style: TextStyle(fontSize: 12)),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Future<void> _pickMonth() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _displayedMonth,
      firstDate: DateTime(2020),
      lastDate: DateTime(2035),
    );
    if (picked != null) {
      setState(() => _displayedMonth = DateTime(picked.year, picked.month));
      _loadMonth();
    }
  }

  Future<void> _selectDay(DateTime day) async {
    final provider = context.read<AppProvider>();
    await provider.setSelectedDate(day);
    if (mounted) Navigator.pop(context);
  }
}

class _MonthGrid extends StatelessWidget {
  const _MonthGrid({
    required this.month,
    required this.activeDates,
    required this.onDayTap,
  });
  final DateTime month;
  final Set<String> activeDates;
  final ValueChanged<DateTime> onDayTap;

  @override
  Widget build(BuildContext context) {
    final firstOfMonth = DateTime(month.year, month.month, 1);
    final daysInMonth = DateTime(month.year, month.month + 1, 0).day;
    // weekday: 1=Mon..7=Sun in Dart. We want grid starting Sunday.
    final leadingBlanks = firstOfMonth.weekday % 7;

    final cells = <Widget>[];
    for (int i = 0; i < leadingBlanks; i++) {
      cells.add(const SizedBox.shrink());
    }
    for (int day = 1; day <= daysInMonth; day++) {
      final date = DateTime(month.year, month.month, day);
      final dateStr = AppProvider.fmtDate(date);
      cells.add(_DayCell(
        date: date,
        active: activeDates.contains(dateStr),
        onTap: () => onDayTap(date),
      ));
    }

    return GridView.count(
      crossAxisCount: 7,
      childAspectRatio: 1,
      physics: const BouncingScrollPhysics(),
      children: cells,
    );
  }
}

class _DayCell extends StatelessWidget {
  const _DayCell({
    required this.date,
    required this.active,
    required this.onTap,
  });
  final DateTime date;
  final bool active;
  final VoidCallback onTap;

  bool get _isToday {
    final n = DateTime.now();
    return date.year == n.year && date.month == n.month && date.day == n.day;
  }

  bool get _isSelected {
    // If you want, this could read from provider.selectedDate
    return false;
  }

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Padding(
      padding: const EdgeInsets.all(2),
      child: InkWell(
        borderRadius: BorderRadius.circular(8),
        onTap: onTap,
        child: Container(
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(8),
            color: active
                ? cs.primaryContainer.withOpacity(0.5)
                : cs.surfaceContainerHigh.withOpacity(0.3),
            border: _isToday
                ? Border.all(color: cs.primary, width: 2)
                : null,
          ),
          child: Stack(
            alignment: Alignment.center,
            children: [
              Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  Text(
                    '${date.day}',
                    style: TextStyle(
                      fontSize: 14,
                      fontWeight:
                          _isToday ? FontWeight.bold : FontWeight.w500,
                      color: active
                          ? cs.onPrimaryContainer
                          : cs.onSurface,
                    ),
                  ),
                  if (active)
                    Container(
                      margin: const EdgeInsets.only(top: 2),
                      width: 5,
                      height: 5,
                      decoration: BoxDecoration(
                        color: cs.primary,
                        shape: BoxShape.circle,
                      ),
                    ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _Dot extends StatelessWidget {
  const _Dot({required this.color, this.border});
  final Color color;
  final BoxBorder? border;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 14,
      height: 14,
      decoration: BoxDecoration(
        color: color,
        borderRadius: BorderRadius.circular(4),
        border: border,
      ),
    );
  }
}
