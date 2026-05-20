import Form from '@rjsf/core';
import validator from '@rjsf/validator-ajv8';
import type { RegistryWidgetsType, RJSFSchema, UiSchema } from '@rjsf/utils';
import { useMemo } from 'react';
import type { EditorProps } from '../registry';
import { AssetRefWidget } from './widgets/AssetRefWidget';
import { TagsWidget } from './widgets/TagsWidget';

/**
 * Generic schema-driven editor. Reads the schema for the envelope's `data`
 * field and renders a form. Custom widgets handle field shapes that RJSF's
 * defaults can't infer well (asset references, tags, dice notation).
 */
export function GenericEditor({ schema, value, onChange, disabled }: EditorProps<unknown>) {
  const uiSchema = useMemo<UiSchema>(() => buildUiSchema(schema as RJSFSchema), [schema]);
  const widgets = useMemo<RegistryWidgetsType>(
    () => ({
      assetRef: AssetRefWidget,
      tags: TagsWidget,
    }),
    [],
  );

  return (
    <Form
      schema={schema as RJSFSchema}
      uiSchema={uiSchema}
      validator={validator}
      formData={value}
      widgets={widgets}
      disabled={disabled}
      onChange={(e) => onChange(e.formData)}
      showErrorList={false}
      noHtml5Validate
      liveValidate={false}
    >
      {/* Passing any children suppresses RJSF's default submit button.
          The DataFileEditPage owns the save button. */}
      <></>
    </Form>
  );
}

/**
 * Walk the schema and assign sensible UI hints. We do this once per schema
 * load so we don't mutate the schema itself.
 *
 * Heuristics:
 *  - `format: "asset-ref"` (custom keyword we use on schema fields) → assetRef widget.
 *  - field name "tags" + array of strings → tags widget.
 *  - `description` field on a kind → textarea.
 */
function buildUiSchema(schema: RJSFSchema): UiSchema {
  const ui: UiSchema = {};
  if (!schema || typeof schema !== 'object') return ui;

  const props = (schema.properties ?? {}) as Record<string, RJSFSchema>;
  for (const [key, sub] of Object.entries(props)) {
    if (!sub || typeof sub !== 'object') continue;

    if (sub.format === 'asset-ref') {
      ui[key] = { 'ui:widget': 'assetRef' };
      continue;
    }
    if (key === 'tags' && sub.type === 'array' && (sub.items as RJSFSchema | undefined)?.type === 'string') {
      ui[key] = { 'ui:widget': 'tags' };
      continue;
    }
    if (key === 'description' && sub.type === 'string') {
      ui[key] = { 'ui:widget': 'textarea', 'ui:options': { rows: 4 } };
      continue;
    }
    // Recurse into object subschemas so nested formatting hints apply too.
    if (sub.type === 'object' && sub.properties) {
      ui[key] = buildUiSchema(sub);
    }
  }
  return ui;
}
