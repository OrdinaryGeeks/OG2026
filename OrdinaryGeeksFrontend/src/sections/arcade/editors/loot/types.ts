// Shape mirrors:
//   /contracts/kinds/LootTable.schema.json
//   /unity-sdk/.../Envelopes/LootTableData.cs
// Keep these three in sync. The schema is the source of truth.

export interface LootTableData {
  rolls: { min: number; max: number };
  entries: LootEntry[];
}

export interface LootEntry {
  weight: number;
  /** Mutually exclusive with tableRef. */
  itemRef?: string | null;
  /** Reference to another LootTable id. Mutually exclusive with itemRef. */
  tableRef?: string | null;
  minQty?: number;
  maxQty?: number;
  conditions?: string[];
}

/** Computed eligibility / probability for a single entry, used by the readout. */
export interface EntryStats {
  /** Probability of being picked on one roll. 0 if zero-weight. */
  probability: number;
  /** Expected quantity if picked. (minQty + maxQty) / 2. */
  expectedQty: number;
  /** Drops contributed per single roll, on average. */
  expectedPerRoll: number;
}

/** Result of simulating N rolls. */
export interface SimulationResult {
  totalRolls: number;
  /** itemRef -> count, summed across all rolls. tableRefs are flattened by the resolver. */
  drops: Record<string, number>;
  /** entries with conditions get tracked separately if a predicate is supplied. */
  warnings: string[];
}
