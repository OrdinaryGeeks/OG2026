import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:table_calendar/table_calendar.dart';
import '../models/models.dart';
import '../providers/wardrobe_provider.dart';
import 'mirror_screen.dart';

class OutfitScreen extends StatefulWidget {
  const OutfitScreen({super.key});

  @override
  State<OutfitScreen> createState() => _OutfitScreenState();
}

class _OutfitScreenState extends State<OutfitScreen> {
  DateTime _focusedDay = DateTime.now();
  DateTime _selectedDay = DateTime.now();
  CalendarFormat _calendarFormat = CalendarFormat.month;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Outfits')),
      body: Consumer<WardrobeProvider>(
        builder: (ctx, wp, _) {
          final outfitsForDay = wp.outfitsForDate(_selectedDay);

          // Build event markers
          final events = <DateTime, List<SavedOutfit>>{};
          for (final o in wp.outfits) {
            final key = DateTime(o.date.year, o.date.month, o.date.day);
            events.putIfAbsent(key, () => []);
            events[key]!.add(o);
          }

          return Column(
            children: [
              TableCalendar(
                firstDay: DateTime(2020),
                lastDay: DateTime(2030),
                focusedDay: _focusedDay,
                calendarFormat: _calendarFormat,
                selectedDayPredicate: (day) => isSameDay(day, _selectedDay),
                onDaySelected: (selectedDay, focusedDay) {
                  setState(() {
                    _selectedDay = selectedDay;
                    _focusedDay = focusedDay;
                  });
                },
                onFormatChanged: (format) {
                  setState(() => _calendarFormat = format);
                },
                eventLoader: (day) {
                  final key = DateTime(day.year, day.month, day.day);
                  return events[key] ?? [];
                },
                calendarStyle: CalendarStyle(
                  selectedDecoration: const BoxDecoration(
                    color: Color(0xFFD4A373),
                    shape: BoxShape.circle,
                  ),
                  todayDecoration: BoxDecoration(
                    color: const Color(0xFFD4A373).withOpacity(0.4),
                    shape: BoxShape.circle,
                  ),
                  markerDecoration: const BoxDecoration(
                    color: Color(0xFF2D2926),
                    shape: BoxShape.circle,
                  ),
                  markerSize: 6,
                ),
                headerStyle: const HeaderStyle(
                  formatButtonVisible: true,
                  titleCentered: true,
                  formatButtonDecoration: BoxDecoration(
                    border: Border.fromBorderSide(
                        BorderSide(color: Color(0xFFD4A373))),
                    borderRadius: BorderRadius.all(Radius.circular(12)),
                  ),
                  formatButtonTextStyle: TextStyle(color: Color(0xFFD4A373)),
                ),
              ),
              const Divider(),
              Padding(
                padding:
                    const EdgeInsets.symmetric(horizontal: 16, vertical: 4),
                child: Row(
                  children: [
                    Text(
                      'Outfits for ${_selectedDay.month}/${_selectedDay.day}/${_selectedDay.year}',
                      style: const TextStyle(
                          fontWeight: FontWeight.w600, fontSize: 15),
                    ),
                  ],
                ),
              ),
              Expanded(
                child: outfitsForDay.isEmpty
                    ? Center(
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            Icon(Icons.event_busy,
                                size: 48, color: Colors.grey.shade400),
                            const SizedBox(height: 8),
                            Text('No outfits for this day',
                                style:
                                    TextStyle(color: Colors.grey.shade600)),
                            const SizedBox(height: 4),
                            Text(
                              'Use the Mirror to create and save outfits',
                              style: TextStyle(
                                  fontSize: 12, color: Colors.grey.shade500),
                            ),
                          ],
                        ),
                      )
                    : ListView.builder(
                        padding: const EdgeInsets.symmetric(horizontal: 12),
                        itemCount: outfitsForDay.length,
                        itemBuilder: (ctx, i) {
                          final outfit = outfitsForDay[i];
                          return Card(
                            child: ListTile(
                              leading: const CircleAvatar(
                                backgroundColor: Color(0xFFD4A373),
                                child: Icon(Icons.style,
                                    color: Colors.white),
                              ),
                              title: Text(outfit.name,
                                  style: const TextStyle(
                                      fontWeight: FontWeight.w600)),
                              subtitle: Text(
                                  '${outfit.slots.length} item(s)',
                                  style: const TextStyle(fontSize: 12)),
                              trailing: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  IconButton(
                                    icon: const Icon(Icons.open_in_new,
                                        size: 20),
                                    onPressed: () =>
                                        _openInMirror(outfit),
                                  ),
                                  IconButton(
                                    icon: const Icon(Icons.delete_outline,
                                        size: 20, color: Colors.red),
                                    onPressed: () =>
                                        _confirmDelete(outfit),
                                  ),
                                ],
                              ),
                              onTap: () => _openInMirror(outfit),
                            ),
                          );
                        },
                      ),
              ),
            ],
          );
        },
      ),
    );
  }

  void _openInMirror(SavedOutfit outfit) {
    Navigator.push(
      context,
      MaterialPageRoute(
        builder: (_) => Scaffold(
          body: MirrorScreen(loadedOutfit: outfit),
        ),
      ),
    );
  }

  void _confirmDelete(SavedOutfit outfit) {
    showDialog(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Delete Outfit?'),
        content: Text('Remove "${outfit.name}"?'),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(ctx),
              child: const Text('Cancel')),
          TextButton(
            onPressed: () {
              context.read<WardrobeProvider>().removeOutfit(outfit.id);
              Navigator.pop(ctx);
            },
            child:
                const Text('Delete', style: TextStyle(color: Colors.red)),
          ),
        ],
      ),
    );
  }
}
