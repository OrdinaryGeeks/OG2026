import { useMemo } from 'react';
import { useQueries } from '@tanstack/react-query';
import { dataFilesApi } from '@arcade/api/endpoints';
import type { Envelope } from '@arcade/types/api';

/**
 * Loads `BuildingDefinition` envelopes referenced by a list of buildingIds and
 * exposes their footprint dimensions. Used by the visual placement editor to
 * draw each placement's outline at the correct world-space size.
 *
 * <p>Uses TanStack Query's <code>useQueries</code> so each unique buildingId
 * is fetched (and cached) independently. Re-renders that drop a building from
 * the list don't refetch the others.</p>
 *
 * <p>Footprints have <code>width</code> (X axis) and <code>depth</code> (Z
 * axis) in meters; we mirror those names. <code>height</code> is exposed but
 * not used by the top-down view.</p>
 */
export interface BuildingFootprint {
  width: number;
  depth: number;
  height?: number;
}

export interface BuildingFootprintsResult {
  /** Map of buildingId → footprint, populated only for fetched + non-error entries. */
  byId: Record<string, BuildingFootprint>;
  /** True while at least one query is loading. */
  loading: boolean;
  /** True if any query failed; the editor still renders, missing buildings get a fallback footprint. */
  hasError: boolean;
}

export function useBuildingFootprints(
  gameSlug: string | undefined,
  buildingIds: string[],
): BuildingFootprintsResult {
  // Dedupe: many placements may reference the same building.
  const uniqueIds = useMemo(() => {
    const set = new Set(buildingIds.filter((s) => !!s));
    return Array.from(set);
  }, [buildingIds]);

  const queries = useQueries({
    queries: uniqueIds.map((id) => ({
      queryKey: ['building-footprint', gameSlug, id] as const,
      queryFn: () =>
        dataFilesApi.get<{ footprint?: BuildingFootprint }>(gameSlug!, 'BuildingDefinition', id),
      enabled: !!gameSlug && !!id,
      // Footprints rarely change during an editing session — cache hard.
      staleTime: 60_000,
    })),
  });

  return useMemo(() => {
    const byId: Record<string, BuildingFootprint> = {};
    let loading = false;
    let hasError = false;
    for (let i = 0; i < uniqueIds.length; i++) {
      const id = uniqueIds[i]!;
      const q = queries[i]!;
      if (q.isLoading) loading = true;
      if (q.isError) { hasError = true; continue; }
      const env = q.data as Envelope<{ footprint?: BuildingFootprint }> | undefined;
      const fp = env?.data?.footprint;
      if (fp && typeof fp.width === 'number' && typeof fp.depth === 'number') {
        byId[id] = { width: fp.width, depth: fp.depth, height: fp.height };
      }
    }
    return { byId, loading, hasError };
  }, [uniqueIds, queries]);
}
