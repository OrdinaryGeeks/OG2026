import { useCallback, useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import {
  Alert,
  Avatar,
  Box,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  List,
  ListItem,
  ListItemAvatar,
  ListItemText,
  Rating,
  Stack,
  TextField,
  Typography,
} from '@mui/material';
import { EventDetail, GAME_TYPE_LABEL, Signup, SignupStatus, vcApi } from '../api';

const STATUS_TO_NUM: Record<SignupStatus, number> = {
  Going: 0,
  Maybe: 1,
  Waitlist: 2,
  NoShow: 10,
  Attended: 11,
  Withdrew: 20,
};

export function EventDetailPage() {
  const { id } = useParams<{ id: string }>();
  const eventId = Number(id);
  const [detail, setDetail] = useState<EventDetail | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [ratingDialog, setRatingDialog] = useState<{ kind: 'event' } | { kind: 'player'; signup: Signup } | null>(null);

  const reload = useCallback(async () => {
    setError(null);
    try {
      const d = await vcApi.getEvent(eventId);
      setDetail(d);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to load event.');
    }
  }, [eventId]);

  useEffect(() => {
    if (!Number.isFinite(eventId)) return;
    reload();
  }, [eventId, reload]);

  const setStatus = async (status: SignupStatus) => {
    setBusy(true);
    try {
      if (status === 'Withdrew') await vcApi.withdrawEvent(eventId);
      else await vcApi.joinEvent(eventId, STATUS_TO_NUM[status]);
      await reload();
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed.');
    } finally {
      setBusy(false);
    }
  };

  if (!Number.isFinite(eventId)) return <Alert severity="error">Invalid event id.</Alert>;
  if (!detail) return <CircularProgress size={20} />;

  const { summary } = detail;

  return (
    <Box>
      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {error}
        </Alert>
      )}
      <Stack direction="row" justifyContent="space-between" alignItems="flex-start" mb={2}>
        <Box>
          <Typography variant="h5">{summary.title}</Typography>
          <Typography variant="body2" color="text.secondary">
            {GAME_TYPE_LABEL[summary.gameType]}
            {summary.gameLabel ? ` · ${summary.gameLabel}` : ''} · {summary.mode}
          </Typography>
        </Box>
        <Stack direction="row" spacing={1}>
          <Chip label={summary.status} color={summary.status === 'Scheduled' ? 'primary' : 'default'} />
          <Chip
            label={`${summary.goingCount} going${summary.maxPlayers ? ` / ${summary.maxPlayers}` : ''}`}
          />
        </Stack>
      </Stack>

      <Typography variant="body1">{new Date(summary.startsAt).toLocaleString()}</Typography>
      {summary.venueName && <Typography>{summary.venueName}</Typography>}
      {summary.address && (
        <Typography variant="body2" color="text.secondary">
          {summary.address}
        </Typography>
      )}
      {detail.description && (
        <Typography variant="body2" sx={{ mt: 2, whiteSpace: 'pre-wrap' }}>
          {detail.description}
        </Typography>
      )}

      <Stack direction="row" spacing={1} mt={3}>
        <Button
          variant={detail.mySignupStatus === 'Going' ? 'contained' : 'outlined'}
          disabled={busy || summary.status !== 'Scheduled'}
          onClick={() => setStatus('Going')}
        >
          I'm going
        </Button>
        <Button
          variant={detail.mySignupStatus === 'Maybe' ? 'contained' : 'outlined'}
          disabled={busy || summary.status !== 'Scheduled'}
          onClick={() => setStatus('Maybe')}
        >
          Maybe
        </Button>
        <Button disabled={busy || !detail.mySignupStatus} onClick={() => setStatus('Withdrew')}>
          Withdraw
        </Button>
        {detail.iCanRate && (
          <Button variant="outlined" onClick={() => setRatingDialog({ kind: 'event' })}>
            {detail.myEventRating ? `Update rating (${detail.myEventRating})` : 'Rate event'}
          </Button>
        )}
      </Stack>

      <Typography variant="h6" mt={4} mb={1}>
        Players ({detail.signups.length})
      </Typography>
      <List>
        {detail.signups.map((s) => (
          <ListItem
            key={s.eventSignupId}
            secondaryAction={
              detail.iCanRate && s.userId !== summary.hostUserId ? (
                <Button size="small" onClick={() => setRatingDialog({ kind: 'player', signup: s })}>
                  Rate
                </Button>
              ) : null
            }
          >
            <ListItemAvatar>
              <Avatar src={s.avatarUrl ?? undefined}>{s.displayName.charAt(0)}</Avatar>
            </ListItemAvatar>
            <ListItemText primary={s.displayName} secondary={s.status} />
          </ListItem>
        ))}
      </List>

      {ratingDialog && (
        <RatingDialog
          eventId={eventId}
          dialog={ratingDialog}
          existingEventStars={detail.myEventRating ?? undefined}
          onClose={() => setRatingDialog(null)}
          onSaved={async () => {
            setRatingDialog(null);
            await reload();
          }}
        />
      )}
    </Box>
  );
}

function RatingDialog({
  eventId,
  dialog,
  existingEventStars,
  onClose,
  onSaved,
}: {
  eventId: number;
  dialog: { kind: 'event' } | { kind: 'player'; signup: Signup };
  existingEventStars?: number;
  onClose: () => void;
  onSaved: () => void;
}) {
  const [stars, setStars] = useState<number | null>(existingEventStars ?? 4);
  const [reliability, setReliability] = useState<number | null>(4);
  const [fun, setFun] = useState<number | null>(4);
  const [comment, setComment] = useState('');
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState<string | null>(null);

  const save = async () => {
    setBusy(true);
    setErr(null);
    try {
      if (dialog.kind === 'event') {
        if (!stars) throw new Error('Pick a star rating.');
        await vcApi.rateEvent(eventId, stars, comment.trim() || null);
      } else {
        if (!reliability || !fun) throw new Error('Pick both reliability and fun.');
        await vcApi.ratePlayer(eventId, dialog.signup.userId, reliability, fun, comment.trim() || null);
      }
      onSaved();
    } catch (e) {
      setErr(e instanceof Error ? e.message : 'Failed.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>
        {dialog.kind === 'event' ? 'Rate this event' : `Rate ${dialog.signup.displayName}`}
      </DialogTitle>
      <DialogContent>
        {err && (
          <Alert severity="error" sx={{ mb: 2 }}>
            {err}
          </Alert>
        )}
        {dialog.kind === 'event' ? (
          <Stack spacing={2}>
            <Box>
              <Typography variant="body2">Stars</Typography>
              <Rating value={stars} onChange={(_, v) => setStars(v)} />
            </Box>
          </Stack>
        ) : (
          <Stack spacing={2}>
            <Box>
              <Typography variant="body2">Reliability (showed up?)</Typography>
              <Rating value={reliability} onChange={(_, v) => setReliability(v)} />
            </Box>
            <Box>
              <Typography variant="body2">Fun</Typography>
              <Rating value={fun} onChange={(_, v) => setFun(v)} />
            </Box>
          </Stack>
        )}
        <TextField label="Comment (optional)" value={comment} onChange={(e) => setComment(e.target.value)} fullWidth multiline minRows={2} sx={{ mt: 2 }} />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" disabled={busy} onClick={save}>
          {busy ? 'Saving…' : 'Save'}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
