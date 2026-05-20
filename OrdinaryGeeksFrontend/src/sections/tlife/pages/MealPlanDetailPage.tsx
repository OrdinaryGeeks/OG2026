import {
  Accordion, AccordionDetails, AccordionSummary, Alert, Box, Button,
  Card, CardContent, Chip, CircularProgress, Dialog, DialogActions,
  DialogContent, DialogTitle, IconButton, LinearProgress, List,
  ListItem, ListItemText, Stack, Tooltip, Typography,
} from '@mui/material';
import {
  ArrowBack, CheckCircle, ExpandMore, ShoppingCart, SwapHoriz,
} from '@mui/icons-material';
import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type {
  FoodItemDto, GroceryListDto, MealPlanDayDto, MealPlanDetailDto,
  MealPlanItemDto, UserMealPlan,
} from '../types';

export function MealPlanDetailPage() {
  const { id } = useParams<{ id: string }>();
  const nav = useNavigate();
  const [plan, setPlan] = useState<MealPlanDetailDto | null>(null);
  const [enrollment, setEnrollment] = useState<UserMealPlan | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [enrolling, setEnrolling] = useState(false);

  const [groceryBusy, setGroceryBusy] = useState(false);
  const [groceryPreview, setGroceryPreview] = useState<GroceryListDto | null>(null);

  const [subsDialogItem, setSubsDialogItem] = useState<MealPlanItemDto | null>(null);
  const [subs, setSubs] = useState<FoodItemDto[]>([]);
  const [subsLoading, setSubsLoading] = useState(false);

  useEffect(() => {
    if (!id) return;
    let alive = true;
    setLoading(true); setError(null);
    Promise.all([api.getMealPlan(id), api.getMyEnrollment()])
      .then(([p, e]) => {
        if (!alive) return;
        setPlan(p);
        setEnrollment(e);
      })
      .catch(e => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, [id]);

  const isEnrolled = enrollment && enrollment.mealPlanId === id
    && enrollment.isActive;

  const enroll = async () => {
    if (!plan) return;
    setEnrolling(true); setError(null);
    try {
      const today = new Date().toISOString().slice(0, 10);
      const e = await api.enrollInPlan({
        mealPlanId: plan.id, startDate: today,
        targetCalories: plan.targetCalories,
      });
      setEnrollment(e);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setEnrolling(false);
    }
  };

  const unenroll = async () => {
    setEnrolling(true);
    try { await api.unenrollFromPlan(); setEnrollment(null); }
    catch (e) { setError(errorMessage(e)); }
    finally { setEnrolling(false); }
  };

  const previewGrocery = async () => {
    if (!plan) return;
    setGroceryBusy(true); setError(null);
    try {
      const list = await api.generateGroceryList({
        mealPlanId: plan.id, save: false,
      });
      setGroceryPreview(list);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setGroceryBusy(false);
    }
  };

  const saveGrocery = async () => {
    if (!plan) return;
    setGroceryBusy(true); setError(null);
    try {
      const list = await api.generateGroceryList({
        mealPlanId: plan.id, save: true,
      });
      nav(`/grocery-lists/${list.id}`);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setGroceryBusy(false);
    }
  };

  const openSubs = async (item: MealPlanItemDto) => {
    setSubsDialogItem(item);
    setSubs([]);
    setSubsLoading(true);
    try {
      const rows = await api.getMealPlanSubstitutions(item.id);
      setSubs(rows);
    } catch {
      // Empty list is fine; just show the substitutionNote.
    } finally {
      setSubsLoading(false);
    }
  };

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}>
      <CircularProgress />
    </Box>;
  }
  if (!plan) {
    return <Alert severity="error">{error ?? 'Plan not found.'}</Alert>;
  }

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={2}>
        <IconButton onClick={() => nav('/meal-plans')}><ArrowBack /></IconButton>
        <Box flexGrow={1}>
          <Typography variant="h4" fontWeight={700}>{plan.name}</Typography>
          <Typography color="text.secondary">{plan.description}</Typography>
        </Box>
      </Stack>

      <Card>
        <CardContent>
          <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}
            alignItems={{ md: 'center' }}>
            <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap
              flexGrow={1}>
              <Chip color="primary"
                label={`${plan.targetCalories} kcal / day`} />
              {plan.targetProteinG && (
                <Chip color="success"
                  label={`Protein ${plan.targetProteinG}g`} />
              )}
              {plan.targetCarbsG && (
                <Chip color="warning"
                  label={`Carbs ${plan.targetCarbsG}g`} />
              )}
              {plan.targetFatG && (
                <Chip color="info" label={`Fat ${plan.targetFatG}g`} />
              )}
              <Chip label={`${plan.durationDays} days`} />
              <Chip label={`Goal: ${plan.goal}`} variant="outlined" />
            </Stack>
            <Stack direction="row" spacing={1}>
              {isEnrolled
                ? <Button variant="outlined" color="warning"
                    onClick={unenroll} disabled={enrolling}
                    startIcon={<CheckCircle />}>Enrolled — Unenroll</Button>
                : <Button variant="contained" onClick={enroll}
                    disabled={enrolling}>Enroll in Plan</Button>}
              <Button variant="outlined" startIcon={<ShoppingCart />}
                onClick={previewGrocery} disabled={groceryBusy}>
                Grocery List
              </Button>
            </Stack>
          </Stack>
        </CardContent>
      </Card>

      {error && <Alert severity="error">{error}</Alert>}
      {groceryBusy && <LinearProgress />}

      {plan.days.map(d => (
        <DayCard key={d.id} day={d} onSubs={openSubs} />
      ))}

      {/* Grocery list preview dialog */}
      <Dialog open={!!groceryPreview} onClose={() => setGroceryPreview(null)}
        maxWidth="md" fullWidth>
        <DialogTitle>Grocery List — Preview</DialogTitle>
        <DialogContent dividers>
          {groceryPreview && <GroceryPreview list={groceryPreview} />}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setGroceryPreview(null)}>Close</Button>
          <Button variant="contained" startIcon={<ShoppingCart />}
            onClick={saveGrocery} disabled={groceryBusy}>
            Save as my Grocery List
          </Button>
        </DialogActions>
      </Dialog>

      {/* Substitutions dialog */}
      <Dialog open={!!subsDialogItem} onClose={() => setSubsDialogItem(null)}
        maxWidth="sm" fullWidth>
        <DialogTitle>
          Substitutions — {subsDialogItem?.name}
        </DialogTitle>
        <DialogContent dividers>
          {subsDialogItem?.substitutionNote && (
            <Alert severity="info" sx={{ mb: 2 }}>
              {subsDialogItem.substitutionNote}
            </Alert>
          )}
          {subsLoading
            ? <Box display="flex" justifyContent="center" py={2}>
                <CircularProgress size={24} />
              </Box>
            : subs.length === 0
              ? <Typography color="text.secondary">
                  {subsDialogItem?.substitutionNote
                    ? 'See suggestion above. Linked alternates can be added by the admin.'
                    : 'No substitutions configured for this item.'}
                </Typography>
              : <List>
                  {subs.map(f => (
                    <ListItem key={f.id}>
                      <ListItemText
                        primary={f.name}
                        secondary={`${f.brand ? f.brand + ' · ' : ''}`
                          + `${f.servingSize} ${f.servingUnit} · `
                          + `${f.nutrition?.calories ?? '?'} kcal · `
                          + `P ${f.nutrition?.proteinG ?? '?'}g · `
                          + `C ${f.nutrition?.totalCarbsG ?? '?'}g · `
                          + `F ${f.nutrition?.totalFatG ?? '?'}g`}
                      />
                    </ListItem>
                  ))}
                </List>
          }
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setSubsDialogItem(null)}>Close</Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}

function DayCard({ day, onSubs }:
  { day: MealPlanDayDto; onSubs: (i: MealPlanItemDto) => void }) {
  // Group items by meal slot.
  const groups = new Map<string, MealPlanItemDto[]>();
  for (const i of day.items) {
    const arr = groups.get(i.mealSlot) ?? [];
    arr.push(i);
    groups.set(i.mealSlot, arr);
  }
  return (
    <Accordion defaultExpanded={day.dayNumber === 1}>
      <AccordionSummary expandIcon={<ExpandMore />}>
        <Stack direction="row" alignItems="center" spacing={2}
          sx={{ width: '100%' }}>
          <Box>
            <Typography fontWeight={700}>Day {day.dayNumber}</Typography>
            <Typography variant="caption" color="text.secondary">
              {day.label}
            </Typography>
          </Box>
          <Stack direction="row" spacing={1} flexGrow={1}
            justifyContent="flex-end">
            <Chip size="small"
              label={`${Math.round(day.totals.calories)} kcal`} />
            <Chip size="small" color="success"
              label={`P ${Math.round(day.totals.proteinG)}g`} />
            <Chip size="small" color="warning"
              label={`C ${Math.round(day.totals.carbsG)}g`} />
            <Chip size="small" color="info"
              label={`F ${Math.round(day.totals.fatG)}g`} />
          </Stack>
        </Stack>
      </AccordionSummary>
      <AccordionDetails>
        {Array.from(groups.entries()).map(([slot, items]) => (
          <Box key={slot} mb={2}>
            <Typography variant="overline" color="text.secondary">
              {slot}
            </Typography>
            <Stack spacing={1}>
              {items.map(i => <ItemRow key={i.id} item={i} onSubs={onSubs} />)}
            </Stack>
          </Box>
        ))}
      </AccordionDetails>
    </Accordion>
  );
}

function ItemRow({ item, onSubs }:
  { item: MealPlanItemDto; onSubs: (i: MealPlanItemDto) => void }) {
  const n = item.itemNutrition;
  return (
    <Box sx={{
      p: 1.5, borderRadius: 1, border: 1,
      borderColor: 'grey.200', bgcolor: 'grey.50',
    }}>
      <Stack direction="row" alignItems="flex-start" spacing={1}>
        <Box flexGrow={1}>
          <Stack direction="row" spacing={1} alignItems="center">
            <Typography fontWeight={600}>
              {item.quantity} {item.unit} · {item.name}
            </Typography>
            <Chip size="small" label={item.groceryCategory}
              sx={{ height: 18, fontSize: 10 }} />
          </Stack>
          {item.preparationNote && (
            <Typography variant="caption" color="text.secondary"
              fontStyle="italic">
              {item.preparationNote}
            </Typography>
          )}
          {n ? (
            <Stack direction="row" spacing={1} mt={0.5} flexWrap="wrap"
              useFlexGap>
              <Chip size="small"
                label={`${Math.round(n.calories ?? 0)} kcal`} />
              <Chip size="small" color="success"
                label={`P ${Math.round(n.proteinG ?? 0)}g`} />
              <Chip size="small" color="warning"
                label={`C ${Math.round(n.totalCarbsG ?? 0)}g`} />
              <Chip size="small" color="info"
                label={`F ${Math.round(n.totalFatG ?? 0)}g`} />
              {!!n.fiberG && n.fiberG > 0 && (
                <Chip size="small" variant="outlined"
                  label={`Fiber ${Math.round(n.fiberG)}g`} />
              )}
            </Stack>
          ) : (
            <Typography variant="caption" color="text.secondary">
              No linked food yet — caloric breakdown unavailable.
            </Typography>
          )}
        </Box>
        {(item.substitutionNote
          || item.substituteFoodIds.length > 0) && (
          <Tooltip title="View substitutions">
            <IconButton size="small" onClick={() => onSubs(item)}>
              <SwapHoriz />
            </IconButton>
          </Tooltip>
        )}
      </Stack>
    </Box>
  );
}

function GroceryPreview({ list }: { list: GroceryListDto }) {
  // Group by category, sorted alphabetically.
  const byCat = new Map<string, typeof list.items>();
  for (const i of list.items) {
    const arr = byCat.get(i.category) ?? [];
    arr.push(i);
    byCat.set(i.category, arr);
  }
  const cats = Array.from(byCat.keys()).sort();
  return (
    <Stack spacing={2}>
      {cats.map(cat => (
        <Box key={cat}>
          <Typography variant="overline" color="text.secondary">
            {cat}
          </Typography>
          <List dense>
            {byCat.get(cat)!.map(i => (
              <ListItem key={i.id}>
                <ListItemText
                  primary={`${i.name} — ${i.quantity} ${i.unit}`}
                />
              </ListItem>
            ))}
          </List>
        </Box>
      ))}
    </Stack>
  );
}
