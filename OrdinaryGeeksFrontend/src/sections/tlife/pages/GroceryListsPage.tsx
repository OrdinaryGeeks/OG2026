import {
  Alert, Box, Card, CardActionArea, CardContent, Chip,
  CircularProgress, Grid2 as Grid, IconButton, Stack, Tooltip, Typography,
} from '@mui/material';
import { Delete, Refresh } from '@mui/icons-material';
import { format, parseISO } from 'date-fns';
import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { GroceryListDto } from '../types';

export function GroceryListsPage() {
  const nav = useNavigate();
  const [lists, setLists] = useState<GroceryListDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = async () => {
    setLoading(true); setError(null);
    try { setLists(await api.listGroceryLists()); }
    catch (e) { setError(errorMessage(e)); }
    finally { setLoading(false); }
  };
  useEffect(() => { load(); }, []);

  const onDelete = async (id: string) => {
    if (!confirm('Delete this grocery list?')) return;
    try { await api.deleteGroceryList(id); await load(); }
    catch (e) { setError(errorMessage(e)); }
  };

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={2}>
        <Typography variant="h4" fontWeight={700} flexGrow={1}>
          Grocery Lists
        </Typography>
        <Tooltip title="Refresh">
          <IconButton onClick={load}><Refresh /></IconButton>
        </Tooltip>
      </Stack>
      {error && <Alert severity="error">{error}</Alert>}
      {loading ? (
        <Box display="flex" justifyContent="center" py={4}>
          <CircularProgress />
        </Box>
      ) : lists.length === 0 ? (
        <Alert severity="info">
          No grocery lists yet. Pick a meal plan and tap
          "Grocery List → Save".
        </Alert>
      ) : (
        <Grid container spacing={2}>
          {lists.map(l => (
            <Grid key={l.id} size={{ xs: 12, sm: 6, md: 4 }}>
              <Card>
                <CardActionArea onClick={() => nav(`/grocery-lists/${l.id}`)}>
                  <CardContent>
                    <Typography variant="h6" fontWeight={700}>
                      {l.name}
                    </Typography>
                    <Stack direction="row" spacing={1} mt={1}
                      flexWrap="wrap" useFlexGap>
                      <Chip size="small"
                        label={`${l.items.length} items`} />
                      <Chip size="small" variant="outlined"
                        label={format(parseISO(l.createdAt), 'MMM d, yyyy')} />
                      {l.items.some(i => i.purchased) && (
                        <Chip size="small" color="success"
                          label={`${l.items.filter(i => i.purchased).length} purchased`} />
                      )}
                    </Stack>
                  </CardContent>
                </CardActionArea>
                <Box display="flex" justifyContent="flex-end" px={1} pb={1}>
                  <Tooltip title="Delete list">
                    <IconButton size="small"
                      onClick={() => onDelete(l.id)}>
                      <Delete fontSize="small" />
                    </IconButton>
                  </Tooltip>
                </Box>
              </Card>
            </Grid>
          ))}
        </Grid>
      )}
    </Stack>
  );
}
