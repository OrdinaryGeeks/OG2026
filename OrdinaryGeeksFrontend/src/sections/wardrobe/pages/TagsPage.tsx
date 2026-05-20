import { useState, type FormEvent } from 'react';
import { Box, Button, Chip, IconButton, Stack, TextField, Typography } from '@mui/material';
import { Delete } from '@mui/icons-material';
import { useWardrobeStore } from '../store';

export function TagsPage() {
  const tags = useWardrobeStore((s) => s.tags);
  const addTag = useWardrobeStore((s) => s.addTag);
  const deleteTag = useWardrobeStore((s) => s.deleteTag);
  const [label, setLabel] = useState('');

  function submit(e: FormEvent) {
    e.preventDefault();
    if (!label.trim()) return;
    addTag({ id: crypto.randomUUID(), label: label.trim() });
    setLabel('');
  }

  return (
    <Box>
      <Typography variant="h4" gutterBottom>Tags</Typography>
      <Typography variant="body2" color="text.secondary" mb={2}>
        Tags let you group clothing for outfit ideas: "club", "school", "business", "weekend". You can also create custom clothing types here in a future update.
      </Typography>

      <form onSubmit={submit}>
        <Stack direction="row" spacing={2} mb={3}>
          <TextField label="New tag" value={label} onChange={(e) => setLabel(e.target.value)} size="small" />
          <Button type="submit" variant="contained">Add</Button>
        </Stack>
      </form>

      <Stack direction="row" spacing={1} flexWrap="wrap">
        {tags.length === 0 && <Typography color="text.secondary">No tags yet.</Typography>}
        {tags.map((t) => (
          <Chip
            key={t.id}
            label={t.label}
            onDelete={() => deleteTag(t.id)}
            deleteIcon={<IconButton size="small"><Delete fontSize="inherit" /></IconButton>}
            sx={{ m: 0.5 }}
          />
        ))}
      </Stack>
    </Box>
  );
}
