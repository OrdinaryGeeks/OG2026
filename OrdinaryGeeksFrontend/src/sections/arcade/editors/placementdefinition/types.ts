/**
 * Mirror of contracts/kinds/PlacementDefinition.schema.json.
 *
 * List of building/prop placements for a given map. WorldBuilder consumes
 * these at scene load. The editor doesn't visualize placements on the map
 * itself (that's the "ambitious" version); it does provide kind-filtered
 * pickers for `mapId` and each `buildingId`.
 */

export interface Placement {
  buildingId: string;
  x: number;
  y: number;
  z: number;
  rotationDeg?: number;
  scale?: number;
  tags?: string[];
}

export interface PlacementDefinitionData {
  mapId: string;
  placements: Placement[];
}

export function defaultPlacementData(): PlacementDefinitionData {
  return { mapId: '', placements: [] };
}

export function defaultPlacement(): Placement {
  return { buildingId: '', x: 0, y: 0, z: 0, rotationDeg: 0, scale: 1.0 };
}
