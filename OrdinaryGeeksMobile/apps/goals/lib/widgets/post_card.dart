import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../models/goal_models.dart';

/// A single post/update with its photos and a comment affordance.
class PostCard extends StatelessWidget {
  const PostCard({super.key, required this.update, required this.onTap, this.showGoal = true});

  final GoalUpdate update;
  final VoidCallback onTap;
  final bool showGoal;

  @override
  Widget build(BuildContext context) {
    final fmt = DateFormat.yMMMd().add_jm();
    return Card(
      margin: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
      child: InkWell(
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Expanded(
                    child: Text(
                      '${update.authorDisplayName ?? 'Someone'} · ${fmt.format(update.createdAt.toLocal())}',
                      style: Theme.of(context).textTheme.bodySmall,
                    ),
                  ),
                  if (showGoal && update.goalTitle != null)
                    Chip(label: Text(update.goalTitle!), visualDensity: VisualDensity.compact),
                ],
              ),
              const SizedBox(height: 6),
              Text(update.body),
              if (update.photos.isNotEmpty) ...[
                const SizedBox(height: 8),
                SizedBox(
                  height: 160,
                  child: ListView.separated(
                    scrollDirection: Axis.horizontal,
                    itemCount: update.photos.length,
                    separatorBuilder: (_, _) => const SizedBox(width: 8),
                    itemBuilder: (_, i) => ClipRRect(
                      borderRadius: BorderRadius.circular(8),
                      child: Image.network(update.photos[i].url, width: 200, fit: BoxFit.cover),
                    ),
                  ),
                ),
              ],
              const SizedBox(height: 6),
              Text(
                update.commentCount > 0 ? '${update.commentCount} comments' : 'Comment',
                style: TextStyle(color: Theme.of(context).colorScheme.primary),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
