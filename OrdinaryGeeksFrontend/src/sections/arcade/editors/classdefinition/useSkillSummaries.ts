import { useMemo } from 'react';
import { useQueries } from '@tanstack/react-query';
import { dataFilesApi } from '@arcade/api/endpoints';
import type { Envelope } from '@arcade/types/api';

/**
 * Loads SkillDefinition envelopes referenced by a class's grantedSkills,
 * exposing each one's display name and prerequisites for the skill-tree
 * visualization.
 *
 * <p>Like {@link useBuildingFootprints} in PlacementDefinition, this uses
 * <code>useQueries</code> for parallel fetches with shared caching across
 * the editor session.</p>
 */
export interface SkillSummary {
  envelopeId: string;
  displayName: string;
  prerequisites: string[];
}

export interface SkillSummariesResult {
  byId: Record<string, SkillSummary>;
  loading: boolean;
  hasError: boolean;
}

export function useSkillSummaries(
  gameSlug: string | undefined,
  skillIds: string[],
): SkillSummariesResult {
  const uniqueIds = useMemo(() => {
    const set = new Set(skillIds.filter((s) => !!s));
    return Array.from(set);
  }, [skillIds]);

  const queries = useQueries({
    queries: uniqueIds.map((id) => ({
      queryKey: ['skill-summary', gameSlug, id] as const,
      queryFn: () =>
        dataFilesApi.get<{ displayName?: string; prerequisites?: string[] }>(
          gameSlug!, 'SkillDefinition', id),
      enabled: !!gameSlug && !!id,
      staleTime: 60_000,
    })),
  });

  return useMemo(() => {
    const byId: Record<string, SkillSummary> = {};
    let loading = false;
    let hasError = false;
    for (let i = 0; i < uniqueIds.length; i++) {
      const id = uniqueIds[i]!;
      const q = queries[i]!;
      if (q.isLoading) loading = true;
      if (q.isError) { hasError = true; continue; }
      const env = q.data as Envelope<{ displayName?: string; prerequisites?: string[] }> | undefined;
      if (!env) continue;
      byId[id] = {
        envelopeId: id,
        displayName: typeof env.data.displayName === 'string' && env.data.displayName.length > 0
          ? env.data.displayName
          : id,
        prerequisites: Array.isArray(env.data.prerequisites)
          ? env.data.prerequisites.filter((s): s is string => typeof s === 'string')
          : [],
      };
    }
    return { byId, loading, hasError };
  }, [uniqueIds, queries]);
}
