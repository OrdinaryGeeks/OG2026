import {
  Alert, Box, Button, Checkbox, CircularProgress, IconButton,
  Stack, TextField, Tooltip, Typography,
} from '@mui/material';
import {
  ArrowBack, Edit, OpenInNew,
} from '@mui/icons-material';
import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import { FoodEditDialog } from '../components/FoodEditDialog';
import type {
  CreateFoodItemRequest, FoodItemDto, GroceryListDto, GroceryListItemDto,
} from '../types';

/**
 * Show one grocery list grouped by category. Tap a checkbox to mark
 * purchased. Tap the pencil to update the nutrition info on the linked
 * global food (handy after looking at the actual label of the brand you
 * bought).
 */
export function GroceryListDetailPage() {
  const { id } = useParams<{ id: string }>();
  const nav = useNavigate();
  const [list, setList] = useState<GroceryListDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [editingFood, setEditingFood] = useState<FoodItemDto | null>(null);

  const load = async () => {
    if (!id) return;
    setLoading(true); setError(null);
    try { setList(await api.getGroceryList(id)); }
    catch (e) { setError(errorMessage(e)); }
    finally { setLoading(false); }
  };
  useEffect(() => { load(); }, [id]);

  const togglePurchased = async (item: GroceryListItemDto) => {
    if (!id) return;
    // Optimistic update
    setList(prev => prev && {
      ...prev,
      items: prev.items.map(i => i.id === item.id
        ? { ...i, purchased: !i.purchased } : i),
    });
    try {
      await api.updateGroceryItem(id, item.id,
        { purchased: !item.purchased });
    } catch (e) {
      setError(errorMessage(e));
      load();
    }
  };

  const onChangeNotes = async (item: GroceryListItemDto, notes: string) => {
    if (!id) return;
    try {
      await api.updateGroceryItem(id, item.id, { notes });
    } catch (e) {
      setError(errorMessage(e));
    }
  };

  const openEdit = async (item: GroceryListItemDto) => {
    if (!item.globalFoodItemId) {
      alert('This item is not linked to a global food yet, '
        + 'so its nutrition is generic. An admin can link it from '
        + 'the meal plan editor.');
      return;
    }
    // Fetch the global food and open the editor (admins only can save).
    try {
      const all = await api.listGlobalFoods('', 1, 500);
      const f = all.items.find(f => f.id === item.globalFoodItemId);
      if (!f) {
        alert('Linked food not found in the global library.');
        return;
      }
      setEditingFood(f);
    } catch (e) {
      setError(errorMessage(e));
    }
  };

  const saveFood = async (req: CreateFoodItemRequest) => {
    if (!editingFood) return;
    try {
      await api.updateGlobalFood(editingFood.id, req);
      setEditingFood(null);
    } catch (e) {
      setError(errorMessage(e));
    }
  };

  if (loading) return <Box display="flex" justifyContent="center" py={6}>
    <CircularProgress /></Box>;
  if (!list) return <Alert severity="error">{error ?? 'List not found.'}</Alert>;

  const total = list.items.length;
  const done = list.items.filter(i => i.purchased).length;

  // Group by category, alphabetical.
  const byCat = new Map<string, GroceryListItemDto[]>();
  for (const i of list.items) {
    const arr = byCat.get(i.category) ?? [];
    arr.push(i);
    byCat.set(i.category, arr);
  }
  const cats = Array.from(byCat.keys()).sort();

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={2}>
        <IconButton onClick={() => nav('/grocery-lists')}><ArrowBack /></IconButton>
        <Box flexGrow={1}>
          <Typography variant="h4" fontWeight={700}>{list.name}</Typography>
          <Typography color="text.secondary">
            {done} / {total} purchased
          </Typography>
        </Box>
        {list.mealPlanId && (
          <Button variant="outlined" startIcon={<OpenInNew />}
            onClick={() => nav(`/meal-plans/${list.mealPlanId}`)}>
            Open plan
          </Button>
        )}
      </Stack>

      {error && <Alert severity="error">{error}</Alert>}

      {cats.map(cat => (
        <Box key={cat}>
          <Typography variant="overline" color="text.secondary">
            {cat}
          </Typography>
          <Stack spacing={1} mt={1}>
            {byCat.get(cat)!.map(i => (
              <Box key={i.id} sx={{
                p: 1.5, borderRadius: 1, border: 1,
                borderColor: 'grey.200',
                bgcolor: i.purchased ? 'grey.100' : 'background.paper',
                textDecoration: i.purchased ? 'line-through' : 'none',
                color: i.purchased ? 'text.secondary' : 'text.primary',
              }}>
                <Stack direction="row" alignItems="center" spacing={1}>
                  <Checkbox checked={i.purchased}
                    onChange={() => togglePurchased(i)} />
                  <Box flexGrow={1}>
                    <Typography fontWeight={600}>
                      {i.name} — {round1(i.quantity)} {i.unit}
                    </Typography>
                    <TextField
                      placeholder="Notes (brand, store, price…)"
                      defaultValue={i.notes ?? ''}
                      size="small" fullWidth
                      onBlur={(e) => {
                        if (e.target.value !== (i.notes ?? '')) {
                          onChangeNotes(i, e.target.value);
                        }
                      }}
                      variant="standard"
                    />
                  </Box>
                  <Tooltip title="Update nutrition info for this item">
                    <span>
                      <IconButton size="small" onClick={() => openEdit(i)}
                        disabled={!i.globalFoodItemId}>
                        <Edit fontSize="small" />
                      </IconButton>
                    </span>
                  </Tooltip>
                </Stack>
              </Box>
            ))}
          </Stack>
        </Box>
      ))}

      <FoodEditDialog
        open={!!editingFood}
        initial={editingFood}
        title="Update Nutrition (Global Food)"
        onClose={() => setEditingFood(null)}
        onSave={saveFood}
      />
    </Stack>
  );
}

function round1(x: number) {
  return Math.round(x * 10) / 10;
}
