import { useState, type FormEvent } from 'react';
import {
  Alert, Box, Button, Card, CardMedia, Chip, Dialog, DialogActions, DialogContent,
  DialogTitle, FormControlLabel, Stack, Switch, TextField, Typography,
} from '@mui/material';
import { useWardrobeStore } from '../store';
import { BODY_SLOTS, type Outfit } from '../types';

type DisplayMode = 'image' | 'swatch';

export function MirrorPage() {
  const items = useWardrobeStore((s) => s.items);
  const addOutfit = useWardrobeStore((s) => s.addOutfit);
  const [selected, setSelected] = useState<Record<string, string[]>>({});
  const [mode, setMode] = useState<DisplayMode>('image');
  const [showSocks, setShowSocks] = useState(true);
  const [saveOpen, setSaveOpen] = useState(false);
  const [outfitName, setOutfitName] = useState('');
  const [outfitDate, setOutfitDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [savedToast, setSavedToast] = useState<string | null>(null);

  function toggleItemInSlot(slot: string, itemId: string) {
    setSelected((prev) => {
      const cur = prev[slot] ?? [];
      const next = cur.includes(itemId) ? cur.filter((x) => x !== itemId) : [...cur, itemId];
      return { ...prev, [slot]: next };
    });
  }

  function saveOutfit(e: FormEvent) {
    e.preventDefault();
    const itemIds = Object.values(selected).flat();
    if (itemIds.length === 0) return;
    const outfit: Outfit = {
      id: crypto.randomUUID(),
      name: outfitName || 'Untitled outfit',
      date: outfitDate,
      itemIds,
    };
    addOutfit(outfit);
    setSavedToast(`Saved "${outfit.name}"`);
    setSaveOpen(false);
    setOutfitName('');
  }

  const slotsToShow = showSocks ? BODY_SLOTS : BODY_SLOTS.filter((s) => s !== 'socks');

  return (
    <Box>
      <Stack direction="row" alignItems="center" mb={3}>
        <Typography variant="h4" sx={{ flexGrow: 1 }}>Mirror</Typography>
        <FormControlLabel
          control={<Switch checked={mode === 'swatch'} onChange={(e) => setMode(e.target.checked ? 'swatch' : 'image')} />}
          label="Swatch mode"
        />
        <FormControlLabel
          control={<Switch checked={showSocks} onChange={(e) => setShowSocks(e.target.checked)} />}
          label="Show socks"
        />
        <Button variant="contained" onClick={() => setSaveOpen(true)} disabled={Object.values(selected).flat().length === 0}>
          Save outfit
        </Button>
      </Stack>

      {savedToast && <Alert severity="success" sx={{ mb: 2 }} onClose={() => setSavedToast(null)}>{savedToast}</Alert>}

      {items.length === 0 && (
        <Alert severity="info">Add clothing items first, then come back here to build outfits.</Alert>
      )}

      <Stack spacing={2}>
        {slotsToShow.map((slot) => {
          const slotItems = items.filter((i) => i.bodySlots.includes(slot) || matchesType(i.type, slot));
          const picked = selected[slot] ?? [];
          return (
            <Card key={slot} variant="outlined">
              <Box p={2}>
                <Typography variant="subtitle2" sx={{ textTransform: 'capitalize', mb: 1 }}>{slot}</Typography>
                {slotItems.length === 0 ? (
                  <Typography variant="caption" color="text.secondary">No items tagged for this slot.</Typography>
                ) : (
                  <Stack direction="row" spacing={1} flexWrap="wrap">
                    {slotItems.map((it) => {
                      const isPicked = picked.includes(it.id);
                      if (mode === 'swatch') {
                        const c = it.colorTags[0];
                        const bg = c ? `rgb(${c.r}, ${c.g}, ${c.b})` : '#ddd';
                        return (
                          <Chip
                            key={it.id}
                            label={it.name}
                            onClick={() => toggleItemInSlot(slot, it.id)}
                            sx={{
                              backgroundColor: bg,
                              color: '#fff',
                              border: isPicked ? '3px solid #000' : 'none',
                              m: 0.5,
                            }}
                          />
                        );
                      }
                      return (
                        <Card
                          key={it.id}
                          onClick={() => toggleItemInSlot(slot, it.id)}
                          sx={{
                            width: 72,
                            cursor: 'pointer',
                            border: isPicked ? '3px solid #5d4037' : '1px solid #ddd',
                            m: 0.5,
                          }}
                        >
                          {it.imageUrl
                            ? <CardMedia component="img" height="72" image={it.imageUrl} alt={it.name} />
                            : <Box height={72} display="flex" alignItems="center" justifyContent="center" bgcolor="#f5f5f5">
                                <Typography variant="caption">{it.name[0] ?? '?'}</Typography>
                              </Box>}
                        </Card>
                      );
                    })}
                  </Stack>
                )}
              </Box>
            </Card>
          );
        })}
      </Stack>

      <Dialog open={saveOpen} onClose={() => setSaveOpen(false)} fullWidth maxWidth="xs">
        <DialogTitle>Save outfit</DialogTitle>
        <form onSubmit={saveOutfit}>
          <DialogContent>
            <Stack spacing={2}>
              <TextField label="Name" value={outfitName} onChange={(e) => setOutfitName(e.target.value)} fullWidth required />
              <TextField type="date" label="Date" value={outfitDate} onChange={(e) => setOutfitDate(e.target.value)} fullWidth InputLabelProps={{ shrink: true }} />
            </Stack>
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setSaveOpen(false)}>Cancel</Button>
            <Button type="submit" variant="contained">Save</Button>
          </DialogActions>
        </form>
      </Dialog>
    </Box>
  );
}

// Falls back to type-based slot assignment for items without explicit bodySlots.
function matchesType(type: string, slot: string): boolean {
  const t = type.toLowerCase();
  switch (slot) {
    case 'head': return t.includes('headwear') || t === 'headwear';
    case 'neck': return t.includes('neckwear') || t === 'neckwear';
    case 'wrists': return t === 'watch' || t.includes('jewelry');
    case 'undershirt':
    case 'overshirt': return t.includes('shirt');
    case 'coat': return t.includes('coat') || t.includes('jacket');
    case 'dress': return t === 'dress' || t === 'skirt';
    case 'pants': return t.includes('pants') || t.includes('shorts');
    case 'socks': return t.includes('socks') || t.includes('stockings');
    case 'shoes': return t.includes('shoes');
    case 'ears': return t.includes('earrings');
    default: return false;
  }
}
