import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Alert, Box, Button, Card, CardActionArea, CardContent, Chip, Grid2 as Grid,
  IconButton, MenuItem, Stack, TextField, Typography, ToggleButtonGroup,
  ToggleButton, LinearProgress, Tooltip,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import RestaurantIcon from '@mui/icons-material/Restaurant';
import VerifiedIcon from '@mui/icons-material/Verified';
import PersonIcon from '@mui/icons-material/Person';
import { useShallow } from 'zustand/react/shallow';
import {
  useGrillCookStore, selectFilteredEntries,
} from '../store/grillcookStore';
import {
  COOKING_METHODS, METHOD_LABELS,
  type CookingMethod, type KnowledgeEntry, type KnowledgeSource,
} from '../types/models';
import { entrySummary, entryTitle, methodLabel } from '../lib/format';
import { KnowledgeEditor } from '../components/KnowledgeEditor';

export function KnowledgePage() {
  const nav = useNavigate();
  const refresh        = useGrillCookStore(s => s.refreshEntries);
  const status         = useGrillCookStore(s => s.entriesStatus);
  const errorMsg       = useGrillCookStore(s => s.entriesError);
  const filtered       = useGrillCookStore(useShallow(selectFilteredEntries));
  const filterFood     = useGrillCookStore(s => s.filterFood);
  const filterMethod   = useGrillCookStore(s => s.filterMethod);
  const filterSource   = useGrillCookStore(s => s.filterSource);
  const setFood        = useGrillCookStore(s => s.setFilterFood);
  const setMethod      = useGrillCookStore(s => s.setFilterMethod);
  const setSource      = useGrillCookStore(s => s.setFilterSource);
  const addEntry       = useGrillCookStore(s => s.addEntry);
  const updateEntry    = useGrillCookStore(s => s.updateEntry);
  const removeEntry    = useGrillCookStore(s => s.removeEntry);

  const [editorOpen, setEditorOpen] = useState(false);
  const [editing, setEditing] = useState<KnowledgeEntry | null>(null);

  useEffect(() => {
    if (status === 'idle') refresh();
  }, [status, refresh]);

  const openAdd = () => { setEditing(null); setEditorOpen(true); };
  const openEdit = (e: KnowledgeEntry) => { setEditing(e); setEditorOpen(true); };

  const onSubmit = async (req: Parameters<typeof addEntry>[0]) => {
    if (editing && editing.source === 'user') {
      await updateEntry(editing.id, req);
    } else {
      // Add OR "save as my version" of a system card
      await addEntry(req);
    }
  };

  const onDelete = async (e: KnowledgeEntry) => {
    if (!confirm(`Delete "${entryTitle(e)}"?`)) return;
    try { await removeEntry(e.id); }
    catch (err) { alert((err as Error).message); }
  };

  const startCookFrom = (e: KnowledgeEntry) => {
    // Pass the source entry as router state so the Cook page can pre-fill.
    // The Cook page also accepts a knowledgeEntryId query param as a fallback.
    nav('/grillcook/cook', { state: { fromEntryId: e.id } });
  };

  return (
    <Stack spacing={3}>
      <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ flexWrap: 'wrap', gap: 1 }}>
        <Typography variant="h5">Knowledge</Typography>
        <Button startIcon={<AddIcon />} variant="contained" onClick={openAdd}>
          Add card
        </Button>
      </Stack>

      {/* Filter bar */}
      <Stack direction={{ xs: 'column', md: 'row' }} spacing={1.5} alignItems={{ xs: 'stretch', md: 'center' }}>
        <TextField
          size="small" label="Search food or cut" sx={{ flex: 1, minWidth: 200 }}
          value={filterFood}
          onChange={e => setFood(e.target.value)}
        />
        <TextField
          size="small" select label="Method" sx={{ minWidth: 180 }}
          value={filterMethod}
          onChange={e => setMethod(e.target.value as CookingMethod | 'all')}
        >
          <MenuItem value="all">All methods</MenuItem>
          {COOKING_METHODS.map(m => (
            <MenuItem key={m} value={m}>{METHOD_LABELS[m]}</MenuItem>
          ))}
        </TextField>
        <ToggleButtonGroup
          exclusive size="small"
          value={filterSource}
          onChange={(_, v) => { if (v) setSource(v as KnowledgeSource | 'all'); }}
        >
          <ToggleButton value="all">All</ToggleButton>
          <ToggleButton value="system">Curated</ToggleButton>
          <ToggleButton value="user">Mine</ToggleButton>
        </ToggleButtonGroup>
      </Stack>

      {status === 'loading' && <LinearProgress />}
      {errorMsg && <Alert severity="error">{errorMsg}</Alert>}

      {filtered.length === 0 && status !== 'loading' && (
        <Box sx={{ textAlign: 'center', py: 6, color: 'text.secondary' }}>
          {filterFood || filterMethod !== 'all' || filterSource !== 'all'
            ? <>No cards match those filters.</>
            : <>No cards loaded. <Button size="small" onClick={() => refresh()}>Reload</Button></>}
        </Box>
      )}

      {/* Card grid */}
      <Grid container spacing={2}>
        {filtered.map(e => (
          <Grid key={e.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
            <Card sx={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
              <CardActionArea onClick={() => openEdit(e)} sx={{ flex: 1, alignItems: 'flex-start' }}>
                <CardContent sx={{ width: '100%' }}>
                  <Stack direction="row" alignItems="flex-start" justifyContent="space-between" sx={{ mb: 1 }}>
                    <Box sx={{ minWidth: 0, flex: 1 }}>
                      <Typography variant="subtitle1" sx={{ fontWeight: 700, lineHeight: 1.2 }} noWrap>
                        {entryTitle(e)}
                      </Typography>
                      <Stack direction="row" alignItems="center" spacing={0.5} sx={{ mt: 0.5 }}>
                        <Chip size="small" label={methodLabel(e.method)} variant="outlined" />
                        {e.source === 'system'
                          ? <Tooltip title="Curated card"><VerifiedIcon fontSize="small" sx={{ color: 'success.main' }} /></Tooltip>
                          : <Tooltip title="Your card"><PersonIcon fontSize="small" sx={{ color: 'secondary.main' }} /></Tooltip>}
                      </Stack>
                    </Box>
                  </Stack>
                  <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
                    {entrySummary(e)}
                  </Typography>
                  {e.notes && (
                    <Typography variant="caption" sx={{
                      display: '-webkit-box', WebkitLineClamp: 3, WebkitBoxOrient: 'vertical',
                      overflow: 'hidden', textOverflow: 'ellipsis', color: 'text.secondary',
                    }}>
                      {e.notes}
                    </Typography>
                  )}
                </CardContent>
              </CardActionArea>
              <Box sx={{ display: 'flex', borderTop: '1px solid', borderColor: 'divider' }}>
                <Button
                  startIcon={<RestaurantIcon />}
                  fullWidth size="small" color="secondary"
                  onClick={() => startCookFrom(e)}
                >
                  Cook this
                </Button>
                {e.source === 'user' && (
                  <>
                    <IconButton size="small" onClick={() => openEdit(e)} title="Edit">
                      <EditIcon fontSize="small" />
                    </IconButton>
                    <IconButton size="small" color="error" onClick={() => onDelete(e)} title="Delete">
                      <DeleteIcon fontSize="small" />
                    </IconButton>
                  </>
                )}
              </Box>
            </Card>
          </Grid>
        ))}
      </Grid>

      <KnowledgeEditor
        open={editorOpen}
        onClose={() => setEditorOpen(false)}
        initial={editing}
        onSubmit={onSubmit}
      />
    </Stack>
  );
}
