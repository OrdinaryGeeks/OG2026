import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, Card, CardContent, Chip, Collapse, Dialog,
  DialogActions, DialogContent, DialogTitle, Divider, Stack, TextField, Typography,
} from '@mui/material';
import { questionsApi } from '../api/client';
import { useGroupStore } from '../store/groupStore';
import { GroupPicker } from '../components/GroupPicker';
import type { Question, QuestionReply } from '../types';

export function QuestionsPage() {
  const groupId = useGroupStore((s) => s.activeGroupId);
  const [questions, setQuestions] = useState<Question[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [askOpen, setAskOpen] = useState(false);
  const [askClass, setAskClass] = useState('');
  const [askBody, setAskBody] = useState('');

  // Per-question expanded state + replies cache + draft reply text.
  const [expanded, setExpanded] = useState<Record<string, boolean>>({});
  const [replies, setReplies] = useState<Record<string, QuestionReply[]>>({});
  const [draft, setDraft] = useState<Record<string, string>>({});

  useEffect(() => {
    if (!groupId) { setQuestions([]); return; }
    let cancelled = false;
    setLoading(true); setError(null);
    questionsApi.list(groupId)
      .then((rows) => { if (!cancelled) setQuestions(rows); })
      .catch((err) => { if (!cancelled) setError(err instanceof Error ? err.message : String(err)); })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [groupId]);

  async function handleAsk() {
    if (!groupId) return;
    const q = await questionsApi.ask(groupId, {
      className: askClass.trim() || undefined,
      body: askBody.trim(),
    });
    setQuestions((rows) => [q, ...rows]);
    setAskOpen(false); setAskBody(''); setAskClass('');
  }

  async function toggleExpand(q: Question) {
    if (!groupId) return;
    const isOpen = !!expanded[q.id];
    setExpanded((m) => ({ ...m, [q.id]: !isOpen }));
    if (!isOpen && !replies[q.id]) {
      const r = await questionsApi.replies(groupId, q.id);
      setReplies((m) => ({ ...m, [q.id]: r }));
    }
  }

  async function handleReply(q: Question) {
    if (!groupId) return;
    const text = (draft[q.id] ?? '').trim();
    if (!text) return;
    const r = await questionsApi.reply(groupId, q.id, text);
    setReplies((m) => ({ ...m, [q.id]: [...(m[q.id] ?? []), r] }));
    setDraft((m) => ({ ...m, [q.id]: '' }));
    setQuestions((rows) => rows.map((row) => row.id === q.id ? { ...row, replyCount: row.replyCount + 1 } : row));
  }

  return (
    <Box>
      <Typography variant="h6">Questions</Typography>
      <GroupPicker />
      {!groupId ? null : (
        <Stack spacing={2}>
          <Stack direction="row" justifyContent="flex-end">
            <Button variant="contained" onClick={() => setAskOpen(true)}>Ask a question</Button>
          </Stack>
          {error && <Alert severity="error">{error}</Alert>}
          {loading && <Typography color="text.secondary">Loading…</Typography>}
          {!loading && questions.length === 0 && <Typography color="text.secondary">No questions yet.</Typography>}
          {questions.map((q) => (
            <Card key={q.id} variant="outlined">
              <CardContent>
                <Stack direction="row" spacing={1} alignItems="center">
                  {q.className && <Chip size="small" label={q.className} />}
                  <Typography variant="caption" color="text.secondary">
                    {q.authorDisplayName} · {new Date(q.createdAt).toLocaleString()}
                  </Typography>
                </Stack>
                <Typography variant="body1" sx={{ mt: 1, whiteSpace: 'pre-wrap' }}>{q.body}</Typography>
                <Button size="small" onClick={() => toggleExpand(q)} sx={{ mt: 1 }}>
                  {expanded[q.id] ? 'Hide' : 'Show'} replies ({q.replyCount})
                </Button>
                <Collapse in={!!expanded[q.id]}>
                  <Divider sx={{ my: 1 }} />
                  <Stack spacing={1}>
                    {(replies[q.id] ?? []).map((r) => (
                      <Box key={r.id}>
                        <Typography variant="caption" color="text.secondary">
                          {r.authorDisplayName} · {new Date(r.createdAt).toLocaleString()}
                        </Typography>
                        <Typography variant="body2" sx={{ whiteSpace: 'pre-wrap' }}>{r.body}</Typography>
                      </Box>
                    ))}
                    <Stack direction="row" spacing={1}>
                      <TextField
                        size="small" fullWidth placeholder="Write a reply…"
                        value={draft[q.id] ?? ''}
                        onChange={(e) => setDraft((m) => ({ ...m, [q.id]: e.target.value }))}
                      />
                      <Button variant="outlined" onClick={() => handleReply(q)} disabled={!(draft[q.id] ?? '').trim()}>
                        Reply
                      </Button>
                    </Stack>
                  </Stack>
                </Collapse>
              </CardContent>
            </Card>
          ))}
        </Stack>
      )}

      <Dialog open={askOpen} onClose={() => setAskOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>Ask a question</DialogTitle>
        <DialogContent>
          <TextField
            margin="normal" label="Class (optional)" fullWidth size="small"
            value={askClass} onChange={(e) => setAskClass(e.target.value)}
          />
          <TextField
            margin="normal" label="Question" fullWidth multiline minRows={3} required autoFocus
            value={askBody} onChange={(e) => setAskBody(e.target.value)}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setAskOpen(false)}>Cancel</Button>
          <Button variant="contained" disabled={!askBody.trim()} onClick={handleAsk}>Ask</Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}
