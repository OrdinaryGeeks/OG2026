import { useQuery } from '@tanstack/react-query';
import { dataFilesApi } from '@arcade/api/endpoints';
import type { Envelope } from '@arcade/types/api';

/**
 * Loads the referenced MapDefinition's dimensions for the visual placement
 * canvas. The schema gives us tile counts (<code>width × height</code>); we
 * treat those as meters (1 tile = 1 m) since BuildingDefinition.footprint is
 * in meters and placement coordinates are too. Games using a different scale
 * still work — the canvas is just visually scaled. The 1:1 assumption is
 * documented in the editor.
 */
export interface MapDimensions {
  width: number;
  height: number;
  /** Map kind (world / region / dungeon) — surfaced for the editor's header label. */
  kind: string;
}

export interface UseMapDimensionsResult {
  dims?: MapDimensions;
  loading: boolean;
  hasError: boolean;
}

export function useMapDimensions(
  gameSlug: string | undefined,
  mapId: string | null | undefined,
): UseMapDimensionsResult {
  const q = useQuery({
    queryKey: ['map-dimensions', gameSlug, mapId],
    queryFn: () =>
      dataFilesApi.get<{ width: number; height: number; kind: string }>(
        gameSlug!, 'MapDefinition', mapId!),
    enabled: !!gameSlug && !!mapId,
    staleTime: 60_000,
  });

  if (!gameSlug || !mapId) return { loading: false, hasError: false };
  if (q.isLoading) return { loading: true, hasError: false };
  if (q.isError) return { loading: false, hasError: true };
  const env = q.data as Envelope<{ width: number; height: number; kind: string }> | undefined;
  if (!env) return { loading: false, hasError: false };
  return {
    dims: {
      width: env.data.width,
      height: env.data.height,
      kind: env.data.kind,
    },
    loading: false,
    hasError: false,
  };
}
