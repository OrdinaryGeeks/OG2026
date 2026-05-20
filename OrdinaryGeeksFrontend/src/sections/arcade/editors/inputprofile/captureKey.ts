/**
 * Convert a browser KeyboardEvent into a Unity Input System binding path.
 *
 * Reference: <https://docs.unity3d.com/Packages/[email protected]/api/UnityEngine.InputSystem.Key.html>
 *
 * Browser KeyboardEvent.code is the *physical* key (e.g. "KeyA", "Digit1",
 * "ArrowLeft") which is the right thing to use for binding capture — it
 * doesn't shift with locale or modifier state.
 *
 * Returns null for keys we don't recognize (the user will see "?" and can
 * type the path manually).
 */
export function keyboardEventToUnityPath(ev: KeyboardEvent): string | null {
  const code = ev.code;

  // Direct mappings — most common keys handled here.
  const direct = DIRECT_MAP[code];
  if (direct) return `<Keyboard>/${direct}`;

  // Letter keys: "KeyA".."KeyZ" → "a".."z"
  if (/^Key[A-Z]$/.test(code)) {
    return `<Keyboard>/${code.slice(3).toLowerCase()}`;
  }
  // Number keys: "Digit0".."Digit9" → "0".."9"
  if (/^Digit\d$/.test(code)) {
    return `<Keyboard>/${code.slice(5)}`;
  }
  // Numpad: "Numpad0".."Numpad9" → "numpad0".."numpad9"
  if (/^Numpad\d$/.test(code)) {
    return `<Keyboard>/${code.toLowerCase()}`;
  }
  // Function keys: "F1".."F24" → "f1".."f24"
  if (/^F([1-9]|1\d|2[0-4])$/.test(code)) {
    return `<Keyboard>/${code.toLowerCase()}`;
  }
  return null;
}

/**
 * Lookup table for keys whose KeyboardEvent.code doesn't match the Unity
 * naming pattern. Names on the right are Unity Key enum values, lowercased
 * (the binding path syntax is lowercased in practice).
 */
const DIRECT_MAP: Record<string, string> = {
  Space: 'space',
  Enter: 'enter',
  Escape: 'escape',
  Tab: 'tab',
  Backspace: 'backspace',
  Delete: 'delete',
  Insert: 'insert',
  Home: 'home',
  End: 'end',
  PageUp: 'pageUp',
  PageDown: 'pageDown',
  ArrowUp: 'upArrow',
  ArrowDown: 'downArrow',
  ArrowLeft: 'leftArrow',
  ArrowRight: 'rightArrow',
  ShiftLeft: 'leftShift',
  ShiftRight: 'rightShift',
  ControlLeft: 'leftCtrl',
  ControlRight: 'rightCtrl',
  AltLeft: 'leftAlt',
  AltRight: 'rightAlt',
  MetaLeft: 'leftMeta',
  MetaRight: 'rightMeta',
  CapsLock: 'capsLock',
  Backquote: 'backquote',
  Minus: 'minus',
  Equal: 'equals',
  BracketLeft: 'leftBracket',
  BracketRight: 'rightBracket',
  Backslash: 'backslash',
  Semicolon: 'semicolon',
  Quote: 'quote',
  Comma: 'comma',
  Period: 'period',
  Slash: 'slash',
  NumpadAdd: 'numpadPlus',
  NumpadSubtract: 'numpadMinus',
  NumpadMultiply: 'numpadMultiply',
  NumpadDivide: 'numpadDivide',
  NumpadEnter: 'numpadEnter',
  NumpadDecimal: 'numpadPeriod',
};
