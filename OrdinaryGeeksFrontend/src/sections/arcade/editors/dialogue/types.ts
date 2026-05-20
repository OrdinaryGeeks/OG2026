// Strict TS shapes mirroring DialogueTree.schema.json — kept narrow on purpose
// so typos surface in the editor instead of in the validator.

export interface DialogueChoice {
  text: string;
  nextNodeId?: string | null;
  condition?: string;
  sideEffectEvent?: string;
  sideEffectPayload?: Record<string, unknown>;
}

export interface DialogueNode {
  id: string;
  speakerId: string;
  text: string;
  choices?: DialogueChoice[];
  autoAdvanceToNodeId?: string | null;
  onEnterEvent?: string;
}

export interface DialogueData {
  rootNodeId: string;
  nodes: DialogueNode[];
}

/**
 * Stored per-envelope alongside the data: an optional layout map of nodeId -> { x, y }.
 * The schema doesn't require it (so non-admin consumers can ignore it). We round-trip
 * it through a sibling field on the envelope's `data` if present, otherwise auto-layout.
 *
 * NOTE: The schema sets `additionalProperties: false`, so we CANNOT persist layout
 * in `data` itself. Instead we store layouts in window.localStorage keyed by
 * envelope id. This is admin-only convenience, not part of the contract.
 */
export interface DialogueLayout {
  [nodeId: string]: { x: number; y: number };
}
