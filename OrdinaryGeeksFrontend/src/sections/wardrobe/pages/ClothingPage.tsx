import { useState, type FormEvent } from 'react';
import {
  Box, Button, Card, CardContent, CardMedia, Dialog, DialogActions, DialogContent,
  DialogTitle, Grid, MenuItem, Stack, TextField, Typography,
} from '@mui/material';
import { useWardrobeStore } from '../store';
import { CLOTHING_TYPES, type ClothingItem } from '../types';

export function ClothingPage() {
  const items = useWardrobeStore((s) => s.items);
  const addItem = useWardrobeStore((s) => s.addItem);
  const deleteItem = useWardrobeStore((s) => s.deleteItem);
  const [open, setOpen] = useState(false);
  const [name, setName] = useState('');
  const [type, setType] = useState<string>(CLOTHING_TYPES[0]);
  const [imageUrl, setImageUrl] = useState('');
  const [tagsInput, setTagsInput] = useState('');

  function submit(e: FormEvent) {
    e.preventDefault();
    const item: ClothingItem = {
      id: crypto.randomUUID(),
      name,
      type,
      imageUrl: imageUrl || undefined,
      colorTags: [],
      tags: tagsInput.split(',').map((s) => s.trim()).filter(Boolean),
      bodySlots: [],
      createdAt: new Date().toISOString(),
    };
    addItem(item);
    setOpen(false);
    setName(''); setImageUrl(''); setTagsInput('');
  }

  return (
    <Box>
      <Stack direction="row" alignItems="center" mb={3}>
        <Typography variant="h4" sx={{ flexGrow: 1 }}>My clothing</Typography>
        <Button variant="contained" onClick={() => setOpen(true)}>+ Add item</Button>
      </Stack>

      {items.length === 0 && (
        <Typography color="text.secondary">
          Your wardrobe is empty. Click "+ Add item" to start cataloging.
        </Typography>
      )}

      <Grid container spacing={2}>
        {items.map((it) => (
          <Grid item xs={6} sm={4} md={3} key={it.id}>
            <Card>
              {it.imageUrl && <CardMedia component="img" height="180" image={it.imageUrl} alt={it.name} />}
              <CardContent>
                <Typography variant="subtitle1">{it.name}</Typography>
                <Typography variant="caption" color="text.secondary">{it.type}</Typography>
                {it.tags.length > 0 && (
                  <Typography variant="caption" display="block" sx={{ mt: 1 }}>
                    {it.tags.join(' · ')}
                  </Typography>
                )}
                <Button size="small" color="error" onClick={() => deleteItem(it.id)} sx={{ mt: 1 }}>Delete</Button>
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>

      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>Add clothing item</DialogTitle>
        <form onSubmit={submit}>
          <DialogContent>
            <Stack spacing={2}>
              <TextField label="Name" value={name} onChange={(e) => setName(e.target.value)} required fullWidth />
              <TextField select label="Type" value={type} onChange={(e) => setType(e.target.value)} fullWidth>
                {CLOTHING_TYPES.map((t) => <MenuItem key={t} value={t}>{t}</MenuItem>)}
              </TextField>
              <TextField label="Image URL (optional)" value={imageUrl} onChange={(e) => setImageUrl(e.target.value)} fullWidth />
              <TextField label="Tags (comma-separated)" value={tagsInput} onChange={(e) => setTagsInput(e.target.value)} fullWidth />
            </Stack>
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setOpen(false)}>Cancel</Button>
            <Button type="submit" variant="contained">Add</Button>
          </DialogActions>
        </form>
      </Dialog>
    </Box>
  );
}
