import {
  Accordion, AccordionDetails, AccordionSummary, Alert, Box, Button,
  Checkbox, Dialog, DialogActions, DialogContent, DialogTitle,
  FormControlLabel, Grid2 as Grid, MenuItem, Stack, TextField,
} from '@mui/material';
import { ExpandMore } from '@mui/icons-material';
import { useEffect, useState } from 'react';
import type {
  CreateFoodItemRequest, FoodItemDto, NutritionFacts,
} from '../types';
import { emptyNutrition } from '../types';

interface Props {
  open: boolean;
  initial?: FoodItemDto | null;
  onSave: (req: CreateFoodItemRequest) => Promise<void>;
  onClose: () => void;
  title?: string;
}

const SERVING_UNITS = [
  'serving', 'g', 'oz', 'ml', 'fl oz', 'cup', 'tbsp', 'tsp', 'piece', 'slice',
];

/**
 * Single component used both for personal food editing and admin
 * curation of the global library.
 */
export function FoodEditDialog({ open, initial, onSave, onClose, title }: Props) {
  const [name, setName] = useState('');
  const [brand, setBrand] = useState('');
  const [servingSize, setServingSize] = useState<number>(1);
  const [servingUnit, setServingUnit] = useState('serving');
  const [nutrition, setNutrition] = useState<NutritionFacts>(emptyNutrition());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (open) {
      setName(initial?.name ?? '');
      setBrand(initial?.brand ?? '');
      setServingSize(initial?.servingSize ?? 1);
      setServingUnit(initial?.servingUnit ?? 'serving');
      setNutrition(initial?.nutrition ?? emptyNutrition());
      setError(null);
    }
  }, [open, initial]);

  const setN = (key: keyof NutritionFacts) =>
    (e: React.ChangeEvent<HTMLInputElement>) => {
      const raw = e.target.value;
      const val = raw === '' ? null : Number(raw);
      setNutrition((n) => ({ ...n, [key]: val }));
    };

  const setBool = (key: keyof NutritionFacts) =>
    (e: React.ChangeEvent<HTMLInputElement>) =>
      setNutrition((n) => ({ ...n, [key]: e.target.checked }));

  const handleSave = async () => {
    setBusy(true);
    setError(null);
    try {
      const req: CreateFoodItemRequest = {
        name: name.trim(),
        brand: brand.trim(),
        servingSize: Number(servingSize) || 1,
        servingUnit: servingUnit.trim() || 'serving',
        clientId: initial?.clientId ?? initial?.id ?? undefined,
        nutrition,
      };
      if (!req.name) throw new Error('Name is required');
      await onSave(req);
      onClose();
    } catch (e: any) {
      setError(e.message ?? String(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>{title ?? (initial ? 'Edit Food' : 'New Food')}</DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} mt={1}>
          <Grid container spacing={2}>
            <Grid size={{ xs: 12, sm: 8 }}>
              <TextField label="Name" value={name}
                onChange={(e) => setName(e.target.value)}
                fullWidth required autoFocus />
            </Grid>
            <Grid size={{ xs: 12, sm: 4 }}>
              <TextField label="Brand" value={brand}
                onChange={(e) => setBrand(e.target.value)} fullWidth />
            </Grid>
            <Grid size={{ xs: 6, sm: 4 }}>
              <TextField
                label="Serving Size"
                type="number"
                inputProps={{ step: 'any', min: 0 }}
                value={servingSize}
                onChange={(e) => setServingSize(Number(e.target.value) || 0)}
                fullWidth
              />
            </Grid>
            <Grid size={{ xs: 6, sm: 4 }}>
              <TextField
                select label="Unit" value={servingUnit}
                onChange={(e) => setServingUnit(e.target.value)} fullWidth
              >
                {SERVING_UNITS.map((u) =>
                  <MenuItem key={u} value={u}>{u}</MenuItem>)}
              </TextField>
            </Grid>
            <Grid size={{ xs: 12, sm: 4 }}>
              <TextField
                label="Calories" type="number"
                inputProps={{ step: 'any', min: 0 }}
                value={nutrition.calories ?? ''}
                onChange={setN('calories')} fullWidth
              />
            </Grid>
          </Grid>

          <Accordion defaultExpanded>
            <AccordionSummary expandIcon={<ExpandMore />}>
              Macros
            </AccordionSummary>
            <AccordionDetails>
              <Grid container spacing={2}>
                {([
                  ['totalFatG', 'Total Fat (g)'],
                  ['saturatedFatG', 'Saturated Fat (g)'],
                  ['transFatG', 'Trans Fat (g)'],
                  ['polyFatG', 'Poly Fat (g)'],
                  ['monoFatG', 'Mono Fat (g)'],
                  ['cholesterolMg', 'Cholesterol (mg)'],
                  ['sodiumMg', 'Sodium (mg)'],
                  ['totalCarbsG', 'Total Carbs (g)'],
                  ['fiberG', 'Fiber (g)'],
                  ['totalSugarsG', 'Total Sugars (g)'],
                  ['addedSugarsG', 'Added Sugars (g)'],
                  ['proteinG', 'Protein (g)'],
                ] as const).map(([key, label]) => (
                  <Grid key={key} size={{ xs: 6, sm: 4, md: 3 }}>
                    <TextField label={label} type="number"
                      inputProps={{ step: 'any', min: 0 }}
                      value={(nutrition[key] as number | null | undefined) ?? ''}
                      onChange={setN(key)} fullWidth size="small"
                    />
                  </Grid>
                ))}
              </Grid>
            </AccordionDetails>
          </Accordion>

          <Accordion>
            <AccordionSummary expandIcon={<ExpandMore />}>
              Vitamins & Minerals
            </AccordionSummary>
            <AccordionDetails>
              <Grid container spacing={2}>
                {([
                  ['vitDPct', 'Vit D (%DV)'],
                  ['vitCPct', 'Vit C (%DV)'],
                  ['vitB6Pct', 'Vit B6 (%DV)'],
                  ['vitAPct', 'Vit A (%DV)'],
                  ['vitB12Pct', 'Vit B12 (%DV)'],
                  ['vitEPct', 'Vit E (%DV)'],
                  ['vitKPct', 'Vit K (%DV)'],
                  ['calciumMg', 'Calcium (mg)'],
                  ['ironMg', 'Iron (mg)'],
                  ['potassiumMg', 'Potassium (mg)'],
                  ['magnesiumMg', 'Magnesium (mg)'],
                  ['zincMg', 'Zinc (mg)'],
                  ['phosphorusMg', 'Phosphorus (mg)'],
                ] as const).map(([key, label]) => (
                  <Grid key={key} size={{ xs: 6, sm: 4, md: 3 }}>
                    <TextField label={label} type="number"
                      inputProps={{ step: 'any', min: 0 }}
                      value={(nutrition[key] as number | null | undefined) ?? ''}
                      onChange={setN(key)} fullWidth size="small"
                    />
                  </Grid>
                ))}
              </Grid>
            </AccordionDetails>
          </Accordion>

          <Accordion>
            <AccordionSummary expandIcon={<ExpandMore />}>
              Diet flags & tags
            </AccordionSummary>
            <AccordionDetails>
              <Stack direction="row" flexWrap="wrap" gap={2}>
                <FormControlLabel
                  control={<Checkbox checked={nutrition.glutenFree ?? false}
                    onChange={setBool('glutenFree')} />}
                  label="Gluten-free" />
                <FormControlLabel
                  control={<Checkbox checked={nutrition.dairyFree ?? false}
                    onChange={setBool('dairyFree')} />}
                  label="Dairy-free" />
                <FormControlLabel
                  control={<Checkbox checked={nutrition.vegan ?? false}
                    onChange={setBool('vegan')} />}
                  label="Vegan" />
                <FormControlLabel
                  control={<Checkbox checked={nutrition.vegetarian ?? false}
                    onChange={setBool('vegetarian')} />}
                  label="Vegetarian" />
                <FormControlLabel
                  control={<Checkbox checked={nutrition.organic ?? false}
                    onChange={setBool('organic')} />}
                  label="Organic" />
              </Stack>
              <Box mt={2}>
                <TextField
                  label="Custom tags (comma-separated)"
                  value={nutrition.customTags ?? ''}
                  onChange={(e) => setNutrition(
                    (n) => ({ ...n, customTags: e.target.value }))}
                  fullWidth size="small"
                />
              </Box>
            </AccordionDetails>
          </Accordion>

          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" onClick={handleSave} disabled={busy}>
          {initial ? 'Save Changes' : 'Create Food'}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
