import { useState } from 'react';
import {
  Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle,
  Stack, Typography,
} from '@mui/material';
import type { CookSession, CreateKnowledgeRequest, KnowledgeEntry } from '../types/models';
import { entryTitle, fmtMinutes, fmtTemp, methodLabel } from '../lib/format';
import { KnowledgeEditor } from './KnowledgeEditor';

/**
 * After a cook ends, offer to save what was learned. Two paths:
 *
 *   1. "Save as new card" — opens the KnowledgeEditor pre-filled with the
 *      session's actual values. User can tweak and save.
 *   2. "Update [linked card]" — only shown when the cook started from a
 *      user-owned card. Same editor, but pre-filled with the card's current
 *      values overlaid by the session's actuals where different.
 *   3. "No thanks" — dismiss.
 *
 * The component owns its own visibility; pass open + onClose from above.
 */
export interface PostCookPromptProps {
  open: boolean;
  onClose: () => void;
  session: CookSession;
  /** When the linked card is user-owned, this is it. Null otherwise (system or none). */
  linkedUserEntry: KnowledgeEntry | null;
  onCreateCard: (req: CreateKnowledgeRequest) => Promise<void>;
  onUpdateCard: (id: string, req: CreateKnowledgeRequest) => Promise<void>;
}

export function PostCookPrompt(props: PostCookPromptProps) {
  const { open, onClose, session, linkedUserEntry, onCreateCard, onUpdateCard } = props;

  // ── Mode selection — the prompt is two-stage: pick action, then editor ──
  type Mode = 'choose' | 'create' | 'update';
  const [mode, setMode] = useState<Mode>('choose');

  // Reset to "choose" whenever the prompt is reopened for a new session.
  if (!open && mode !== 'choose') {
    // Intentionally a render-time reset — useEffect would lag by a frame.
    setTimeout(() => setMode('choose'), 0);
  }

  // Build a synthetic "card" to seed the editor from.
  const cardFromSession = (): KnowledgeEntry => ({
    id: 'pending',
    food:            session.food,
    cut:             session.cut,
    method:          session.method,
    tempF:           session.actualTempF ?? session.targetTempF,
    timeMinutes:     session.actualTimeMinutes ?? session.targetTimeMinutes,
    timeUnit:        'total',
    internalTargetF: session.actualInternalF ?? session.targetInternalF,
    notes:           session.notes,
    source:          'user',
    createdAt:       new Date().toISOString(),
    updatedAt:       new Date().toISOString(),
  });

  // For "update" mode: start from the linked card, then overlay session actuals.
  const cardFromLinkedOverlay = (): KnowledgeEntry => {
    const base = linkedUserEntry!;
    return {
      ...base,
      tempF:           session.actualTempF       ?? base.tempF,
      timeMinutes:     session.actualTimeMinutes ?? base.timeMinutes,
      internalTargetF: session.actualInternalF   ?? base.internalTargetF,
      // Preserve existing notes — user can add to them in the editor.
      notes:           base.notes,
    };
  };

  // ── Chooser screen ──
  if (mode === 'choose') {
    return (
      <Dialog open={open} onClose={onClose} fullWidth maxWidth="xs">
        <DialogTitle>Save what you learned?</DialogTitle>
        <DialogContent>
          <Stack spacing={1.5} sx={{ pt: 1 }}>
            <Typography variant="body2">
              You just finished <strong>{entryTitle({ food: session.food, cut: session.cut })}</strong>{' '}
              on <strong>{methodLabel(session.method)}</strong>:
            </Typography>
            <Stack spacing={0.5} sx={{ pl: 1.5 }}>
              <Typography variant="body2" color="text.secondary">
                • Time: {fmtMinutes(session.actualTimeMinutes ?? session.targetTimeMinutes)}
              </Typography>
              {(session.actualTempF != null || session.targetTempF != null) && (
                <Typography variant="body2" color="text.secondary">
                  • Surface temp: {fmtTemp(session.actualTempF ?? session.targetTempF)}
                </Typography>
              )}
              {(session.actualInternalF != null || session.targetInternalF != null) && (
                <Typography variant="body2" color="text.secondary">
                  • Internal: {fmtTemp(session.actualInternalF ?? session.targetInternalF)}
                </Typography>
              )}
            </Stack>
            {linkedUserEntry
              ? <Alert severity="info">You started from your card "{entryTitle(linkedUserEntry)}" — you can update it with what just happened, or save a separate card.</Alert>
              : session.knowledgeEntryId
                ? <Alert severity="info">This cook started from a curated card. You can save your version as a new card — your card will win over the curated one next time.</Alert>
                : <Typography variant="body2" color="text.secondary">Save it as a new card so next time you can start from your numbers.</Typography>
            }
          </Stack>
        </DialogContent>
        <DialogActions sx={{ flexWrap: 'wrap', gap: 0.5 }}>
          <Button onClick={onClose}>No thanks</Button>
          {linkedUserEntry && (
            <Button onClick={() => setMode('update')} variant="outlined">
              Update my card
            </Button>
          )}
          <Button onClick={() => setMode('create')} variant="contained">
            Save as new card
          </Button>
        </DialogActions>
      </Dialog>
    );
  }

  // ── Editor screen — reuses KnowledgeEditor ──
  return (
    <KnowledgeEditor
      open={open}
      onClose={onClose}
      initial={mode === 'update' ? cardFromLinkedOverlay() : cardFromSession()}
      onSubmit={async (req) => {
        if (mode === 'update' && linkedUserEntry) {
          await onUpdateCard(linkedUserEntry.id, req);
        } else {
          await onCreateCard(req);
        }
      }}
    />
  );
}
