import type { DialogueChoice, DialogueData, DialogueNode } from './types';

interface Props {
  node: DialogueNode;
  data: DialogueData;
  isRoot: boolean;
  disabled: boolean;
  onChange: (next: DialogueNode) => void;
  onDelete: () => void;
  onSetRoot: () => void;
}

/**
 * Right-rail panel. Edits one node's metadata and choice list.
 *
 * Choices are inline because the dialogue editor lives or dies by how fast
 * you can write a 3-choice branch — popping a modal for each one would kill it.
 */
export function NodeInspector({ node, data, isRoot, disabled, onChange, onDelete, onSetRoot }: Props) {
  const otherIds = data.nodes.map((n) => n.id).filter((id) => id !== node.id);

  const setChoices = (next: DialogueChoice[]) => onChange({ ...node, choices: next });

  const addChoice = () => {
    const next: DialogueChoice = { text: 'New choice', nextNodeId: null };
    setChoices([...(node.choices ?? []), next]);
  };

  const updateChoice = (i: number, patch: Partial<DialogueChoice>) => {
    const arr = (node.choices ?? []).slice();
    arr[i] = { ...arr[i]!, ...patch };
    setChoices(arr);
  };

  const removeChoice = (i: number) => {
    const arr = (node.choices ?? []).slice();
    arr.splice(i, 1);
    setChoices(arr);
  };

  return (
    <div className="col" style={{ gap: 12 }}>
      <div className="row">
        <div className="col" style={{ gap: 2 }}>
          <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em' }}>
            Node
          </div>
          <h3 style={{ margin: 0 }}>{node.id}</h3>
        </div>
        <div className="spacer" />
        {!isRoot && (
          <button onClick={onSetRoot} disabled={disabled} title="Make this the dialogue's root node">
            Set as root
          </button>
        )}
        <button className="danger" onClick={onDelete} disabled={disabled || isRoot} title={isRoot ? 'Cannot delete root' : 'Delete this node'}>
          Delete
        </button>
      </div>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Node id</span>
        <input
          value={node.id}
          onChange={(e) => onChange({ ...node, id: e.target.value })}
          disabled={disabled}
          placeholder="unique within tree"
        />
      </label>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Speaker id</span>
        <input
          value={node.speakerId}
          onChange={(e) => onChange({ ...node, speakerId: e.target.value })}
          disabled={disabled}
          placeholder="entity id, 'player', or 'narrator'"
        />
      </label>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Line</span>
        <textarea
          value={node.text}
          onChange={(e) => onChange({ ...node, text: e.target.value })}
          disabled={disabled}
          rows={4}
          maxLength={4096}
          style={{ resize: 'vertical' }}
        />
      </label>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">On enter event (optional)</span>
        <input
          value={node.onEnterEvent ?? ''}
          onChange={(e) => onChange({ ...node, onEnterEvent: e.target.value || undefined })}
          disabled={disabled}
          placeholder="e.g. quest.foo.advance"
        />
      </label>

      <div className="col" style={{ gap: 6 }}>
        <div className="row">
          <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em' }}>
            Choices
          </div>
          <div className="spacer" />
          <button onClick={addChoice} disabled={disabled}>+ Add</button>
        </div>

        {(node.choices ?? []).length === 0 && (
          <div className="muted" style={{ fontSize: 12 }}>
            No choices. Use auto-advance below for a one-way line.
          </div>
        )}

        {(node.choices ?? []).map((c, i) => (
          <div key={i} className="card" style={{ background: 'var(--color-bg-elev-2)', padding: 8, gap: 6 }}>
            <div className="row">
              <input
                value={c.text}
                onChange={(e) => updateChoice(i, { text: e.target.value })}
                disabled={disabled}
                maxLength={512}
                placeholder="choice text"
                style={{ flex: 1 }}
              />
              <button className="danger" onClick={() => removeChoice(i)} disabled={disabled} aria-label="Remove choice">×</button>
            </div>
            <label className="col" style={{ gap: 2, fontSize: 11 }}>
              <span className="muted">Next node</span>
              <select
                value={c.nextNodeId ?? ''}
                onChange={(e) => updateChoice(i, { nextNodeId: e.target.value === '' ? null : e.target.value })}
                disabled={disabled}
              >
                <option value="">-- end of dialogue --</option>
                {otherIds.map((id) => (
                  <option key={id} value={id}>{id}</option>
                ))}
              </select>
            </label>
            <label className="col" style={{ gap: 2, fontSize: 11 }}>
              <span className="muted">Condition (optional)</span>
              <input
                value={c.condition ?? ''}
                onChange={(e) => updateChoice(i, { condition: e.target.value || undefined })}
                disabled={disabled}
                placeholder="e.g. stat:faith:>=:5"
              />
            </label>
            <label className="col" style={{ gap: 2, fontSize: 11 }}>
              <span className="muted">Side-effect event (optional)</span>
              <input
                value={c.sideEffectEvent ?? ''}
                onChange={(e) => updateChoice(i, { sideEffectEvent: e.target.value || undefined })}
                disabled={disabled}
                placeholder="e.g. quest.start"
              />
            </label>
          </div>
        ))}
      </div>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Auto-advance to (used when no choices)</span>
        <select
          value={node.autoAdvanceToNodeId ?? ''}
          onChange={(e) => onChange({ ...node, autoAdvanceToNodeId: e.target.value === '' ? null : e.target.value })}
          disabled={disabled}
        >
          <option value="">-- none --</option>
          {otherIds.map((id) => (
            <option key={id} value={id}>{id}</option>
          ))}
        </select>
      </label>
    </div>
  );
}
