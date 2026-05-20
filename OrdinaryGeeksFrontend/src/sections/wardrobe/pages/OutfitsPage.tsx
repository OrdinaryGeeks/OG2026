import { useMemo, useState } from 'react';
import {
  Alert, Box, Card, CardContent, Grid, IconButton, Stack, Typography,
} from '@mui/material';
import { ChevronLeft, ChevronRight, Delete } from '@mui/icons-material';
import { useWardrobeStore } from '../store';

function startOfMonth(d: Date): Date { return new Date(d.getFullYear(), d.getMonth(), 1); }
function daysInMonth(d: Date): number { return new Date(d.getFullYear(), d.getMonth() + 1, 0).getDate(); }
function isoDate(d: Date): string { return d.toISOString().slice(0, 10); }

export function OutfitsPage() {
  const outfits = useWardrobeStore((s) => s.outfits);
  const items = useWardrobeStore((s) => s.items);
  const deleteOutfit = useWardrobeStore((s) => s.deleteOutfit);
  const [cursor, setCursor] = useState(startOfMonth(new Date()));
  const [selectedDate, setSelectedDate] = useState<string | null>(isoDate(new Date()));

  const byDate = useMemo(() => {
    const map: Record<string, typeof outfits> = {};
    for (const o of outfits) (map[o.date] ??= []).push(o);
    return map;
  }, [outfits]);

  const firstDay = startOfMonth(cursor);
  const padding = firstDay.getDay();
  const total = daysInMonth(cursor);
  const cells: ({ day: number; date: string } | null)[] = [];
  for (let i = 0; i < padding; i++) cells.push(null);
  for (let d = 1; d <= total; d++) {
    const date = new Date(cursor.getFullYear(), cursor.getMonth(), d);
    cells.push({ day: d, date: isoDate(date) });
  }

  const selectedOutfits = selectedDate ? byDate[selectedDate] ?? [] : [];
  const monthLabel = cursor.toLocaleString(undefined, { month: 'long', year: 'numeric' });

  return (
    <Box>
      <Typography variant="h4" gutterBottom>Outfit calendar</Typography>

      <Stack direction="row" alignItems="center" mb={2}>
        <IconButton onClick={() => setCursor(new Date(cursor.getFullYear(), cursor.getMonth() - 1, 1))}><ChevronLeft /></IconButton>
        <Typography variant="h6" sx={{ flexGrow: 1, textAlign: 'center' }}>{monthLabel}</Typography>
        <IconButton onClick={() => setCursor(new Date(cursor.getFullYear(), cursor.getMonth() + 1, 1))}><ChevronRight /></IconButton>
      </Stack>

      <Grid container spacing={0.5}>
        {['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'].map((d) => (
          <Grid item xs={12 / 7} key={d}>
            <Typography variant="caption" color="text.secondary" align="center" display="block">{d}</Typography>
          </Grid>
        ))}
        {cells.map((cell, i) => (
          <Grid item xs={12 / 7} key={i}>
            {!cell ? (
              <Box height={56} />
            ) : (
              <Card
                variant="outlined"
                onClick={() => setSelectedDate(cell.date)}
                sx={{
                  height: 56,
                  cursor: 'pointer',
                  background: selectedDate === cell.date ? '#5d4037' : 'transparent',
                  color: selectedDate === cell.date ? '#fff' : 'inherit',
                }}
              >
                <Box p={0.5}>
                  <Typography variant="caption">{cell.day}</Typography>
                  {byDate[cell.date]?.length && (
                    <Typography variant="caption" display="block" sx={{ fontWeight: 700 }}>
                      • {byDate[cell.date].length}
                    </Typography>
                  )}
                </Box>
              </Card>
            )}
          </Grid>
        ))}
      </Grid>

      <Box mt={3}>
        <Typography variant="h6">{selectedDate}</Typography>
        {selectedOutfits.length === 0
          ? <Alert severity="info" sx={{ mt: 1 }}>No outfits saved for this day.</Alert>
          : <Stack spacing={2} mt={1}>
              {selectedOutfits.map((o) => (
                <Card key={o.id}>
                  <CardContent>
                    <Stack direction="row" alignItems="center">
                      <Typography variant="subtitle1" sx={{ flexGrow: 1 }}>{o.name}</Typography>
                      <IconButton size="small" onClick={() => deleteOutfit(o.id)}><Delete /></IconButton>
                    </Stack>
                    <Typography variant="caption" color="text.secondary">
                      {o.itemIds.map((id) => items.find((i) => i.id === id)?.name).filter(Boolean).join(' · ')}
                    </Typography>
                  </CardContent>
                </Card>
              ))}
            </Stack>}
      </Box>
    </Box>
  );
}
