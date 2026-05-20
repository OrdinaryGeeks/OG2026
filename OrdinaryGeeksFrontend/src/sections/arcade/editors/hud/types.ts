/**
 * Mirror of contracts/kinds/HudDefinition.schema.json.
 */

export type WidgetKind =
  | 'Health' | 'Resource' | 'Radar' | 'Minimap'
  | 'Chat' | 'QuestLog' | 'Hotbar' | 'Custom';

export type Anchor =
  | 'topLeft' | 'topCenter' | 'topRight'
  | 'middleLeft' | 'middleCenter' | 'middleRight'
  | 'bottomLeft' | 'bottomCenter' | 'bottomRight';

export interface HudWidget {
  widgetKind: WidgetKind;
  anchor: Anchor;
  offset: { x: number; y: number };
  size: { width: number; height: number };
  configJson?: Record<string, unknown>;
  visibilityCondition?: string;
}

export interface CanvasResolution {
  width: number;
  height: number;
}

export interface HudData {
  canvasResolution?: CanvasResolution;
  widgets: HudWidget[];
}

export const WIDGET_KINDS: WidgetKind[] = [
  'Health', 'Resource', 'Radar', 'Minimap',
  'Chat', 'QuestLog', 'Hotbar', 'Custom',
];

export const ANCHORS: Anchor[] = [
  'topLeft', 'topCenter', 'topRight',
  'middleLeft', 'middleCenter', 'middleRight',
  'bottomLeft', 'bottomCenter', 'bottomRight',
];

/**
 * Returns the canvas-space pixel position for a given anchor on a canvas
 * of the given size. The widget's `offset` is added to this to yield the
 * widget's top-left corner — except that the anchor also describes which
 * corner of the WIDGET ties to the anchor point.
 *
 * <p>Convention used here: the widget's *visual* position is
 * `anchorPoint + offset`, where:</p>
 * <ul>
 *   <li><b>top*</b> anchors: offset.y is downward (positive y goes down).</li>
 *   <li><b>bottom*</b> anchors: offset.y is upward (positive y goes up,
 *       since (0,0) at bottomRight should be in the corner).</li>
 *   <li><b>middle*</b> anchors: offset.y is downward.</li>
 *   <li><b>left*</b> anchors: offset.x is rightward.</li>
 *   <li><b>right*</b> anchors: offset.x is leftward (so (0,0) at bottomRight
 *       is the corner; -100 puts the widget 100px in from the right).</li>
 *   <li><b>center*</b> anchors: offset.x is rightward.</li>
 * </ul>
 *
 * <p>This isn't strictly Unity's UI convention, but it's the most common
 * "9-zone anchor" semantics and matches what designers expect.</p>
 */
export function anchorPoint(anchor: Anchor, canvas: CanvasResolution): { x: number; y: number } {
  let x = 0, y = 0;
  if (anchor.includes('Center') || anchor === 'topCenter' || anchor === 'middleCenter' || anchor === 'bottomCenter') {
    x = canvas.width / 2;
  } else if (anchor.endsWith('Right')) {
    x = canvas.width;
  } // else *Left → 0
  if (anchor.startsWith('top')) y = 0;
  else if (anchor.startsWith('middle')) y = canvas.height / 2;
  else y = canvas.height;
  return { x, y };
}

/** Sign convention multipliers — see anchorPoint comment. */
export function offsetSigns(anchor: Anchor): { sx: 1 | -1; sy: 1 | -1 } {
  const sx = anchor.endsWith('Right') ? -1 : 1;
  const sy = anchor.startsWith('bottom') ? -1 : 1;
  return { sx, sy };
}

/**
 * Pixel position of the widget's top-left corner in canvas space.
 * Top-left is what we render at; size extends from there.
 */
export function widgetTopLeft(w: HudWidget, canvas: CanvasResolution): { x: number; y: number } {
  const ap = anchorPoint(w.anchor, canvas);
  const { sx, sy } = offsetSigns(w.anchor);
  // For right-anchored widgets, we want the widget's RIGHT edge at anchor + offset.
  // For bottom-anchored, BOTTOM edge. Compute and back into top-left.
  let cornerX = ap.x + sx * w.offset.x;
  let cornerY = ap.y + sy * w.offset.y;
  // cornerX/Y is the anchored-corner. Convert to top-left:
  if (anchor_endsWithRight(w.anchor)) cornerX -= w.size.width;
  if (anchor_startsWithBottom(w.anchor)) cornerY -= w.size.height;
  // For *Center horizontally, anchor is widget's horizontal center.
  if (anchor_isHorizCenter(w.anchor)) cornerX = ap.x + sx * w.offset.x - w.size.width / 2;
  if (anchor_isVertCenter(w.anchor)) cornerY = ap.y + sy * w.offset.y - w.size.height / 2;
  return { x: cornerX, y: cornerY };
}

function anchor_endsWithRight(a: Anchor): boolean { return a.endsWith('Right'); }
function anchor_startsWithBottom(a: Anchor): boolean { return a.startsWith('bottom'); }
function anchor_isHorizCenter(a: Anchor): boolean {
  return a === 'topCenter' || a === 'middleCenter' || a === 'bottomCenter';
}
function anchor_isVertCenter(a: Anchor): boolean {
  return a === 'middleLeft' || a === 'middleCenter' || a === 'middleRight';
}

/**
 * Inverse of widgetTopLeft: given a desired top-left in canvas pixels and
 * an anchor + size, compute the offset.
 */
export function offsetForTopLeft(
  topLeft: { x: number; y: number },
  size: { width: number; height: number },
  anchor: Anchor,
  canvas: CanvasResolution,
): { x: number; y: number } {
  const ap = anchorPoint(anchor, canvas);
  const { sx, sy } = offsetSigns(anchor);
  let anchoredX = topLeft.x;
  let anchoredY = topLeft.y;
  if (anchor_endsWithRight(anchor)) anchoredX += size.width;
  if (anchor_startsWithBottom(anchor)) anchoredY += size.height;
  if (anchor_isHorizCenter(anchor)) anchoredX = topLeft.x + size.width / 2;
  if (anchor_isVertCenter(anchor)) anchoredY = topLeft.y + size.height / 2;
  // anchoredX/Y - ap = sx/sy * offset → offset = (anchoredX - ap.x) / sx
  return {
    x: (anchoredX - ap.x) * sx,    // sx is ±1 so multiplying = dividing
    y: (anchoredY - ap.y) * sy,
  };
}
