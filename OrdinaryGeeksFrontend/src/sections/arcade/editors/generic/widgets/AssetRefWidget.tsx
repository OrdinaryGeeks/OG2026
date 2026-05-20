import type { WidgetProps } from '@rjsf/utils';

/**
 * Widget for fields like `iconRef`, `screenshotRef`, etc.
 *
 * For now: a plain text input with a placeholder hint. Future: open an asset
 * picker dialog that browses a configurable asset CDN bucket and writes back
 * a normalized ref string. Keep this swappable — call sites use the widget
 * by registration name, not by import.
 */
export function AssetRefWidget(props: WidgetProps) {
  const { id, value, onChange, onBlur, onFocus, disabled, readonly, placeholder, autofocus } = props;
  return (
    <div className="row" style={{ gap: 6 }}>
      <input
        id={id}
        type="text"
        value={(value as string | undefined) ?? ''}
        onChange={(e) => onChange(e.target.value || undefined)}
        onBlur={(e) => onBlur(id, e.target.value)}
        onFocus={(e) => onFocus(id, e.target.value)}
        placeholder={placeholder ?? 'asset path or URL'}
        disabled={disabled || readonly}
        autoFocus={autofocus}
        style={{ flex: 1 }}
      />
      <button type="button" disabled title="Asset picker not implemented yet">Browse</button>
    </div>
  );
}
