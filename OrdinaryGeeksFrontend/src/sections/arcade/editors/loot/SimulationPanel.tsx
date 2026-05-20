import { useMemo, useState, useTransition } from 'react';
import { useQuery } from '@tanstack/react-query';
import { dataFilesApi } from '@arcade/api/endpoints';
import type { Envelope } from '@arcade/types/api';
import type { LootTableData } from './types';
import { mulberry32, roll, type Drop, type TableResolver } from './lootRoller';
import { detectCycles } from './cycleDetection';

interface Props {
  /** The current (in-memory) loot table. NOT yet saved — but the simulator works on it as-is. */
  table: LootTableData;
  /** The id of the table being edited. Used to detect self-reference cycles. */
  tableEnvelopeId: string;
  gameSlug: string;
}

const DEFAULT_RUNS = 1000;
const MAX_RUNS = 10_000;

/**
 * Simulation panel.
 *
 * Pulls in OTHER LootTable envelopes from the same game (so tableRef
 * recursion can resolve), then runs the same `LootRoller.roll` algorithm
 * the Unity SDK runs at runtime.
 *
 * Performance note: 10k rolls of a non-recursive table runs in &lt;50ms in
 * a typical browser. Deeply recursive tables can be slower, but we use a
 * useTransition so the UI doesn't freeze.
 */
export function SimulationPanel({ table, tableEnvelopeId, gameSlug }: Props) {
  const [runs, setRuns] = useState(DEFAULT_RUNS);
  const [seed, setSeed] = useState(() => Math.floor(Math.random() * 0x7fffffff));
  const [result, setResult] = useState<{ runs: number; drops: Map<string, number>; warnings: string[] } | null>(null);
  const [isPending, startTransition] = useTransition();

  // Load sibling LootTables so tableRef can resolve. We load just the summaries
  // (no payloads) up front, then fetch full envelopes lazily on first use.
  const siblingsQ = useQuery({
    queryKey: ['loot-siblings', gameSlug],
    queryFn: () => dataFilesApi.list(gameSlug, { kind: 'LootTable', pageSize: 200 }),
    enabled: !!gameSlug,
    staleTime: 60_000,
  });

  // Cache of fetched sibling table data, keyed by envelopeId. Populated on
  // demand by preloadSiblings — we don't pre-fetch all of them.
  const siblingCache = useMemo(() => new Map<string, LootTableData | null>(), [gameSlug]);

  // Resolver returns the in-progress table for self-references and the cached
  // copy for everyone else. Synchronous on purpose — async fetches inside the
  // roll loop would make the simulator non-deterministic; we pre-load on user
  // action instead.
  const resolveTable: TableResolver = (id: string) => {
    if (id === tableEnvelopeId) return table;
    return siblingCache.get(id) ?? null;
  };

  // Pre-fetch siblings referenced by the current table. We walk one level
  // down — full transitive closure on demand would be more complete, but the
  // payoff is small and the implementation gets messy.
  const referencedSiblingIds = useMemo(() => {
    const ids = new Set<string>();
    for (const e of table.entries ?? []) if (e?.tableRef) ids.add(e.tableRef);
    ids.delete(tableEnvelopeId);
    return ids;
  }, [table, tableEnvelopeId]);

  async function preloadSiblings(): Promise<string[]> {
    const warnings: string[] = [];
    const known = new Set(siblingsQ.data?.items.map((i) => i.envelopeId) ?? []);
    const tasks: Promise<void>[] = [];
    for (const id of referencedSiblingIds) {
      if (siblingCache.has(id)) continue;
      if (!known.has(id)) {
        siblingCache.set(id, null);
        warnings.push(`tableRef "${id}" is not a known LootTable in this game.`);
        continue;
      }
      tasks.push(
        dataFilesApi
          .get<LootTableData>(gameSlug, 'LootTable', id)
          .then((env: Envelope<LootTableData>) => { siblingCache.set(id, env.data); })
          .catch(() => {
            siblingCache.set(id, null);
            warnings.push(`Failed to fetch sibling "${id}".`);
          }),
      );
    }
    if (tasks.length) await Promise.all(tasks);
    return warnings;
  }

  async function runSim() {
    const fetchWarnings = await preloadSiblings();
    startTransition(() => {
      const rng = mulberry32(seed);
      const totals = new Map<string, number>();
      let totalRolls = 0;

      for (let i = 0; i < runs; i++) {
        const drops: Drop[] = roll(table, rng, { resolveTable });
        totalRolls++;
        for (const d of drops) totals.set(d.itemRef, (totals.get(d.itemRef) ?? 0) + d.quantity);
      }

      // If the ROOT table has zero eligible weight, no drops will ever
      // happen — call that out specifically.
      const rootEligibleWeight = (table.entries ?? []).reduce(
        (s, e) => s + (e?.weight && e.weight > 0 && (e.itemRef || e.tableRef) ? e.weight : 0),
        0,
      );
      const cycleWarnings = detectCycles(tableEnvelopeId, table, resolveTable);
      const warnings = [...fetchWarnings, ...cycleWarnings];
      if (rootEligibleWeight === 0) {
        warnings.push('No entries with positive weight have an itemRef or tableRef — this table cannot drop anything.');
      }

      setResult({ runs: totalRolls, drops: totals, warnings });
    });
  }

  return (
    <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
      <div className="row" style={{ alignItems: 'center', gap: 8 }}>
        <strong>Simulator</strong>
        <span className="muted" style={{ fontSize: 12 }}>
          Same algorithm the runtime uses. Pin a seed for reproducible runs.
        </span>
      </div>

      <div className="row" style={{ marginTop: 8, gap: 12, alignItems: 'flex-end', flexWrap: 'wrap' }}>
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Runs</span>
          <input
            type="number"
            value={runs}
            min={1}
            max={MAX_RUNS}
            onChange={(e) => {
              const n = Math.max(1, Math.min(MAX_RUNS, Number(e.target.value) || DEFAULT_RUNS));
              setRuns(n);
            }}
            style={{ width: 100 }}
          />
        </label>
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Seed</span>
          <input
            type="number"
            value={seed}
            onChange={(e) => setSeed(Number(e.target.value) || 0)}
            style={{ width: 140 }}
          />
        </label>
        <button onClick={() => setSeed(Math.floor(Math.random() * 0x7fffffff))} title="Generate a random seed">
          ↻ seed
        </button>
        <div className="spacer" />
        <button className="primary" onClick={runSim} disabled={isPending}>
          {isPending ? 'Rolling…' : `Roll ${runs.toLocaleString()}×`}
        </button>
      </div>

      {result && (
        <div style={{ marginTop: 12 }}>
          {result.warnings.length > 0 && (
            <div
              style={{
                padding: 8,
                marginBottom: 8,
                borderLeft: '3px solid var(--color-accent, #f5b73a)',
                background: 'var(--color-bg-elev-1)',
                fontSize: 12,
              }}
            >
              {result.warnings.map((w, i) => (
                <div key={i} className="muted">{w}</div>
              ))}
            </div>
          )}

          {result.drops.size === 0 ? (
            <div className="muted" style={{ fontSize: 12 }}>
              {result.runs.toLocaleString()} rolls produced no drops.
            </div>
          ) : (
            <Histogram drops={result.drops} runs={result.runs} />
          )}
        </div>
      )}
    </div>
  );
}

interface HistogramProps {
  drops: Map<string, number>;
  runs: number;
}

function Histogram({ drops, runs }: HistogramProps) {
  // Sort by total quantity descending — most prominent drops at the top.
  const rows = [...drops.entries()].sort((a, b) => b[1] - a[1]);
  const max = rows[0]?.[1] ?? 1;

  return (
    <div className="col" style={{ gap: 4, fontSize: 12 }}>
      <div className="muted">
        After {runs.toLocaleString()} rolls — total drops by item:
      </div>
      <div className="col" style={{ gap: 2 }}>
        {rows.map(([itemRef, count]) => {
          const pct = (count / max) * 100;
          const perRoll = count / runs;
          return (
            <div key={itemRef} className="row" style={{ alignItems: 'center', gap: 8 }}>
              <code style={{ minWidth: 180, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                {itemRef}
              </code>
              <div style={{ flex: 1, height: 14, background: 'var(--color-bg-elev-1)', borderRadius: 3, overflow: 'hidden' }}>
                <div
                  style={{
                    width: `${pct}%`,
                    height: '100%',
                    background: 'var(--color-accent, #f5b73a)',
                    transition: 'width 100ms ease',
                  }}
                />
              </div>
              <div style={{ minWidth: 90, textAlign: 'right' }} className="muted">
                {count.toLocaleString()} <span style={{ opacity: 0.7 }}>· {perRoll.toFixed(2)}/roll</span>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
