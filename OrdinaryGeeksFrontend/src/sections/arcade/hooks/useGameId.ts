import { useQuery } from '@tanstack/react-query';
import { gamesApi } from '@arcade/api/endpoints';

/**
 * Resolve a game slug to its server-side Guid id.
 *
 * <p>Five Arcade pages (Leaderboards, Matchmaking, Campaigns, Quests, plus
 * any future per-game tool) hit endpoints keyed on the entity Guid even
 * though the dropdown UI binds to slugs. The pattern was duplicated:
 * <code>gamesApi.get(slug)</code> then a defensive cast to read
 * <code>data.data.id</code>. This hook owns that cast in one place and
 * exposes a stable React Query cache entry so the lookup is shared.</p>
 */
export function useGameId(slug: string | undefined | null) {
  const query = useQuery({
    queryKey: ['game', slug],
    queryFn: () => gamesApi.get(slug!),
    enabled: !!slug,
    staleTime: 60_000,
  });
  const realGameId = (query.data?.data as { id?: string } | undefined)?.id;
  return {
    realGameId,
    isLoading: query.isLoading,
    error: query.error as Error | null,
  };
}
