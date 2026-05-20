import {
  Alert, Box, Button, Card, CardContent, Chip, CircularProgress,
  IconButton, Stack, Table, TableBody, TableCell, TableHead, TableRow,
  Typography,
} from '@mui/material';
import { Add, Delete } from '@mui/icons-material';
import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { CrosswordPuzzleSummary } from '../types';

export function AdminCrosswordsPage() {
  const nav = useNavigate();
  const [list, setList] = useState<CrosswordPuzzleSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  async function refresh() {
    setLoading(true); setError(null);
    try { setList(await api.listAdminCrosswords()); }
    catch (e) { setError(errorMessage(e)); }
    finally { setLoading(false); }
  }

  useEffect(() => { refresh(); }, []);

  async function remove(id: string) {
    if (!confirm('Delete this puzzle?')) return;
    await api.deleteCrossword(id);
    refresh();
  }

  return (
    <Stack spacing={3}>
      <Box display="flex" alignItems="center" justifyContent="space-between">
        <Box>
          <Typography variant="caption" color="text.secondary">Admin</Typography>
          <Typography variant="h4" fontWeight={700}>Crosswords</Typography>
        </Box>
        <Button variant="contained" startIcon={<Add />}
          onClick={() => nav('/tlife/admin/crosswords/new')}>
          New puzzle
        </Button>
      </Box>

      {error && <Alert severity="error">{error}</Alert>}

      {loading ? (
        <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>
      ) : list.length === 0 ? (
        <Card variant="outlined">
          <CardContent>
            <Typography color="text.secondary">
              No puzzles yet. Click "New puzzle" to open the Crossword Builder.
            </Typography>
          </CardContent>
        </Card>
      ) : (
        <Card variant="outlined">
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Name</TableCell>
                <TableCell>Category</TableCell>
                <TableCell>Difficulty</TableCell>
                <TableCell>Entries</TableCell>
                <TableCell>Created</TableCell>
                <TableCell />
              </TableRow>
            </TableHead>
            <TableBody>
              {list.map(p => (
                <TableRow key={p.id}>
                  <TableCell>{p.name}</TableCell>
                  <TableCell><Chip size="small" label={p.category} /></TableCell>
                  <TableCell>
                    {'★'.repeat(p.difficulty)}{'☆'.repeat(5 - p.difficulty)}
                  </TableCell>
                  <TableCell>{p.entryCount}</TableCell>
                  <TableCell>{new Date(p.createdAt).toLocaleDateString()}</TableCell>
                  <TableCell>
                    <IconButton size="small" onClick={() => remove(p.id)}>
                      <Delete fontSize="small" />
                    </IconButton>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </Card>
      )}
    </Stack>
  );
}
