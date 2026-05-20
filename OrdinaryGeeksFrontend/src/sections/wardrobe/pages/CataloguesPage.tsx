import { useMemo, useState } from 'react';
import {
  Box, Card, CardContent, CardMedia, Chip, Grid, Slider, Stack, Typography,
} from '@mui/material';
import { useWardrobeStore } from '../store';

export function CataloguesPage() {
  const items = useWardrobeStore((s) => s.items);
  const tags = useWardrobeStore((s) => s.tags);
  const [selectedTags, setSelectedTags] = useState<string[]>([]);
  const [targetRgb, setTargetRgb] = useState<[number, number, number]>([128, 128, 128]);
  const [tolerance, setTolerance] = useState(50);

  function toggleTag(label: string) {
    setSelectedTags((prev) => prev.includes(label) ? prev.filter((t) => t !== label) : [...prev, label]);
  }

  const filtered = useMemo(() => {
    return items.filter((it) => {
      if (selectedTags.length > 0 && !selectedTags.every((t) => it.tags.includes(t))) return false;
      if (it.colorTags.length > 0) {
        const matches = it.colorTags.some((c) =>
          Math.abs(c.r - targetRgb[0]) <= tolerance &&
          Math.abs(c.g - targetRgb[1]) <= tolerance &&
          Math.abs(c.b - targetRgb[2]) <= tolerance);
        if (!matches) return false;
      }
      return true;
    });
  }, [items, selectedTags, targetRgb, tolerance]);

  return (
    <Box>
      <Typography variant="h4" gutterBottom>Catalogues</Typography>

      <Stack direction="row" spacing={1} flexWrap="wrap" mb={3}>
        {tags.length === 0 && <Typography color="text.secondary" variant="body2">No tags yet. Create some on the Tags page.</Typography>}
        {tags.map((t) => (
          <Chip
            key={t.id}
            label={t.label}
            color={selectedTags.includes(t.label) ? 'primary' : 'default'}
            onClick={() => toggleTag(t.label)}
            sx={{ m: 0.5 }}
          />
        ))}
      </Stack>

      <Box mb={3}>
        <Typography variant="subtitle2">Target color (R / G / B)</Typography>
        <Stack direction="row" spacing={2} alignItems="center">
          {(['R', 'G', 'B'] as const).map((channel, i) => (
            <Box key={channel} sx={{ flexGrow: 1 }}>
              <Typography variant="caption">{channel}: {targetRgb[i]}</Typography>
              <Slider
                value={targetRgb[i]}
                min={0}
                max={255}
                onChange={(_, v) => {
                  const next: [number, number, number] = [...targetRgb];
                  next[i] = v as number;
                  setTargetRgb(next);
                }}
              />
            </Box>
          ))}
          <Box sx={{ width: 32, height: 32, borderRadius: 1, border: '1px solid #ccc', backgroundColor: `rgb(${targetRgb[0]}, ${targetRgb[1]}, ${targetRgb[2]})` }} />
        </Stack>
        <Typography variant="caption">± tolerance: {tolerance}</Typography>
        <Slider value={tolerance} min={0} max={128} onChange={(_, v) => setTolerance(v as number)} />
      </Box>

      <Typography variant="caption" color="text.secondary">{filtered.length} item(s) match</Typography>
      <Grid container spacing={2} mt={1}>
        {filtered.map((it) => (
          <Grid item xs={6} sm={4} md={3} key={it.id}>
            <Card>
              {it.imageUrl && <CardMedia component="img" height="160" image={it.imageUrl} alt={it.name} />}
              <CardContent>
                <Typography variant="subtitle2">{it.name}</Typography>
                <Typography variant="caption" color="text.secondary">{it.type}</Typography>
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>
    </Box>
  );
}
