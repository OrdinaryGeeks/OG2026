import {
  Accordion, AccordionDetails, AccordionSummary, Alert, Box, Chip,
  IconButton, Stack, Tooltip, Typography,
} from '@mui/material';
import {
  ExpandMore, FitnessCenter, DirectionsRun, Refresh, Delete,
} from '@mui/icons-material';
import { format, parseISO } from 'date-fns';
import { useEffect, useState } from 'react';
import { api, errorMessage } from '../api/client';
import type { ExerciseEntryDto, WorkoutSessionDto } from '../types';

interface SetEntry { setNumber: number; reps: number; weight?: number | null }

function parseSetData(json?: string | null): SetEntry[] {
  if (!json) return [];
  try {
    const arr = JSON.parse(json);
    if (Array.isArray(arr)) return arr as SetEntry[];
    return [];
  } catch { return []; }
}

export function WorkoutsPage() {
  const [sessions, setSessions] = useState<WorkoutSessionDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const r = await api.listSessions();
      setSessions(r);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { load(); }, []);

  const onDelete = async (id: string) => {
    if (!confirm('Delete this workout session and all its exercises?')) return;
    try {
      await api.deleteSession(id);
      await load();
    } catch (e) {
      setError(errorMessage(e));
    }
  };

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={2}>
        <Typography variant="h4" fontWeight={700} flexGrow={1}>
          Workouts
        </Typography>
        <Tooltip title="Refresh">
          <IconButton onClick={load}><Refresh /></IconButton>
        </Tooltip>
      </Stack>

      {error && <Alert severity="error">{error}</Alert>}

      {!loading && sessions.length === 0 && (
        <Alert severity="info">No workouts saved yet.</Alert>
      )}

      {sessions.map((s) => (
        <SessionCard key={s.id} session={s} onDelete={onDelete} />
      ))}
    </Stack>
  );
}

function SessionCard(
  { session, onDelete }: {
    session: WorkoutSessionDto; onDelete: (id: string) => void;
  },
) {
  const realExercises = session.exercises.filter(
    (e) => e.name !== '__session_photo__');
  const hasCardio = realExercises.some((e) => e.workoutType === 'cardio');
  const hasLift = realExercises.some((e) => e.workoutType === 'weightlifting');
  const totalCalories = realExercises.reduce(
    (sum, e) => sum + (e.caloriesBurned ?? 0), 0);

  let dateLabel = session.date;
  try {
    dateLabel = format(parseISO(session.date), 'EEE, MMM d, yyyy');
  } catch {}

  return (
    <Accordion>
      <AccordionSummary expandIcon={<ExpandMore />}>
        <Stack direction="row" alignItems="center" spacing={2}
          sx={{ width: '100%' }}>
          {hasCardio && !hasLift
            ? <DirectionsRun color="secondary" />
            : <FitnessCenter color="primary" />}
          <Box flexGrow={1}>
            <Typography fontWeight={600}>{session.name}</Typography>
            <Typography variant="caption" color="text.secondary">
              {dateLabel}
            </Typography>
          </Box>
          <Chip size="small"
            label={`${realExercises.length} exercises`} />
          {totalCalories > 0 && (
            <Chip size="small" color="warning"
              label={`${totalCalories} kcal`} />
          )}
          <Tooltip title="Delete session">
            <IconButton
              size="small"
              onClick={(e) => { e.stopPropagation(); onDelete(session.id); }}
            >
              <Delete fontSize="small" />
            </IconButton>
          </Tooltip>
        </Stack>
      </AccordionSummary>
      <AccordionDetails>
        {realExercises.length === 0
          ? <Typography color="text.secondary">No exercises</Typography>
          : (
            <Stack spacing={1}>
              {realExercises.map((e) => <ExerciseRow key={e.id} ex={e} />)}
            </Stack>
          )}
      </AccordionDetails>
    </Accordion>
  );
}

function ExerciseRow({ ex }: { ex: ExerciseEntryDto }) {
  const sets = parseSetData(ex.setData);
  return (
    <Box sx={{
      p: 1.5, borderRadius: 1, bgcolor: 'grey.50',
      border: 1, borderColor: 'grey.200',
    }}>
      <Stack direction="row" alignItems="center" spacing={1}>
        {ex.workoutType === 'cardio'
          ? <DirectionsRun fontSize="small" color="secondary" />
          : <FitnessCenter fontSize="small" color="primary" />}
        <Typography fontWeight={600}>{ex.name}</Typography>
        {ex.fromHealthSync && (
          <Chip size="small" label="⌚ Synced" color="info"
            sx={{ height: 18, fontSize: 10 }} />
        )}
        {ex.bodyParts && (
          <Typography variant="caption" color="text.secondary">
            {ex.bodyParts}
          </Typography>
        )}
      </Stack>
      {ex.workoutType === 'cardio' ? (
        <Typography variant="body2" color="text.secondary">
          {ex.duration != null && `${ex.duration.toFixed(1)} min`}
          {ex.distance != null && ` · ${ex.distance} `}
          {ex.caloriesBurned != null && ` · ${ex.caloriesBurned} cal`}
          {ex.avgHeartRate != null && ` · avg ${ex.avgHeartRate} bpm`}
        </Typography>
      ) : sets.length > 0 ? (
        <Box mt={0.5}>
          {sets.map((s) => (
            <Typography variant="body2" key={s.setNumber}>
              Set {s.setNumber}: {s.reps} reps
              {s.weight != null && ` @ ${s.weight}`}
            </Typography>
          ))}
        </Box>
      ) : (
        <Typography variant="body2" color="text.secondary">
          {ex.sets ?? '?'} × {ex.reps ?? '?'}
          {ex.weight != null && ` @ ${ex.weight}`}
        </Typography>
      )}
      {(ex.formRating || ex.difficultyRating || ex.speedRating) && (
        <Typography variant="caption" color="text.secondary">
          Ratings: F{ex.formRating ?? '–'} D{ex.difficultyRating ?? '–'}{' '}
          S{ex.speedRating ?? '–'}
        </Typography>
      )}
      {ex.notes && (
        <Typography variant="caption" fontStyle="italic"
          display="block" color="text.secondary">
          {ex.notes}
        </Typography>
      )}
    </Box>
  );
}
