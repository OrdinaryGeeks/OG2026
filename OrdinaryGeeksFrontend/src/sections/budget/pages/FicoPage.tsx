import { useEffect, useMemo, useState } from 'react';
import {
  Accordion, AccordionDetails, AccordionSummary, Alert, Box, Button, Chip,
  Grid2 as Grid, LinearProgress, ListItem, ListItemText, MenuItem, Paper, Stack,
  TextField, ToggleButton, ToggleButtonGroup, Typography, Divider,
  ListItemIcon, List,
} from '@mui/material';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import ErrorIcon from '@mui/icons-material/Error';
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutline';
import {
  DEFAULT_FICO_INPUTS, FICO_MODEL_GROUPS, VANTAGE_MODELS,
  calculateFicoScore, calculateVantageScore,
  getOnTimeRate, getUtilization, bankruptcyAgingMultiplier,
  type FicoInputs, type ScoreResult, type ScoreSystem,
} from '../lib/ficoCompute';

const STORAGE_KEY = 'btm_fico_state';

interface PersistedState {
  scoreSystem: ScoreSystem;
  selectedModel: string;
  selectedVantageModel: string;
  inputs: FicoInputs;
  result: ScoreResult | null;
}

function loadState(): PersistedState | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw);
    // Backward-compat: old Angular shape stored flat fields. If we see a
    // `totalPayments` at the top level, lift the fields into `inputs`.
    if (parsed && typeof parsed.totalPayments === 'number' && !parsed.inputs) {
      const { scoreSystem, selectedModel, selectedVantageModel, result, ...rest } = parsed;
      return {
        scoreSystem: scoreSystem ?? 'fico',
        selectedModel: selectedModel ?? 'FICO Score 8',
        selectedVantageModel: selectedVantageModel ?? 'VantageScore 4.0',
        inputs: { ...DEFAULT_FICO_INPUTS, ...rest },
        result: result ?? null,
      };
    }
    return parsed as PersistedState;
  } catch { return null; }
}

function saveState(s: PersistedState) {
  try { localStorage.setItem(STORAGE_KEY, JSON.stringify(s)); } catch {}
}

interface NumFieldProps {
  label: string;
  value: number;
  onChange: (n: number) => void;
  step?: number;
  min?: number;
  max?: number;
  helperText?: string;
}
function NumField(p: NumFieldProps) {
  return (
    <TextField
      fullWidth size="small" type="number"
      label={p.label}
      value={p.value}
      onChange={e => p.onChange(+e.target.value)}
      inputProps={{ step: p.step, min: p.min, max: p.max }}
      helperText={p.helperText}
    />
  );
}

export function FicoPage() {
  const initial = loadState();
  const [scoreSystem,      setScoreSystem]      = useState<ScoreSystem>(initial?.scoreSystem ?? 'fico');
  const [selectedModel,    setSelectedModel]    = useState<string>(initial?.selectedModel ?? 'FICO Score 8');
  const [selectedVantageModel, setSelectedVantageModel] = useState<string>(initial?.selectedVantageModel ?? 'VantageScore 4.0');
  const [inputs, setInputs] = useState<FicoInputs>(initial?.inputs ?? DEFAULT_FICO_INPUTS);
  const [result, setResult] = useState<ScoreResult | null>(initial?.result ?? null);

  // Debounced persistence
  useEffect(() => {
    const t = setTimeout(() => {
      saveState({ scoreSystem, selectedModel, selectedVantageModel, inputs, result });
    }, 300);
    return () => clearTimeout(t);
  }, [scoreSystem, selectedModel, selectedVantageModel, inputs, result]);

  const utilization = getUtilization(inputs);
  const onTimeRate  = getOnTimeRate(inputs);

  const isTrendedFico = scoreSystem === 'fico' && selectedModel.includes('10T');
  const isVantage40   = scoreSystem === 'vantage' && selectedVantageModel === 'VantageScore 4.0';

  const bankruptcyDesc = useMemo(() => {
    if (inputs.bankruptcies === 0) return '';
    const m = inputs.monthsSinceBankruptcy;
    const ch = inputs.bankruptcyChapter;
    const mult = bankruptcyAgingMultiplier(m, ch);
    const yrs = (m / 12).toFixed(1);
    const dropYear = ch === 13 ? 7 : 10;
    const remaining = Math.max(0, dropYear * 12 - m);
    const pct = Math.round(mult * 100);
    if (mult === 0) return `Chapter ${ch} bankruptcy has aged off — no scoring penalty remains.`;
    let phase = '';
    if (mult >= 0.85)      phase = 'Full impact phase — most lenders will decline';
    else if (mult >= 0.60) phase = 'Heavy impact — rebuilding credit is possible but limited';
    else if (mult >= 0.40) phase = 'Significant but declining';
    else if (mult >= 0.20) phase = 'Moderate impact';
    else                   phase = 'Minimal residual impact — flag drops off soon';
    return `${yrs} years since filing (Ch.${ch}). Penalty ~${pct}% of original. ${phase}. ~${Math.ceil(remaining / 12)} yr(s) until it drops off.`;
  }, [inputs.bankruptcies, inputs.monthsSinceBankruptcy, inputs.bankruptcyChapter]);

  const set = <K extends keyof FicoInputs>(key: K, value: FicoInputs[K]) =>
    setInputs(prev => ({ ...prev, [key]: value }));

  const compute = () => {
    const r = scoreSystem === 'fico'
      ? calculateFicoScore(inputs, selectedModel)
      : calculateVantageScore(inputs, selectedVantageModel);
    setResult(r);
    setTimeout(() => document.getElementById('fico-result')?.scrollIntoView({ behavior: 'smooth', block: 'start' }), 50);
  };

  const clearAll = () => {
    if (!confirm('Clear all FICO calculator inputs and saved score?')) return;
    localStorage.removeItem(STORAGE_KEY);
    setInputs(DEFAULT_FICO_INPUTS);
    setResult(null);
  };

  return (
    <Stack spacing={3}>
      <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ flexWrap: 'wrap', gap: 1 }}>
        <Typography variant="h5">FICO / VantageScore Estimator</Typography>
        <Button size="small" startIcon={<DeleteOutlineIcon />} onClick={clearAll}>Reset</Button>
      </Stack>

      <Alert severity="info" variant="outlined">
        This is a research-calibrated estimate, not your actual credit score. Calibration sources include FICO public data,
        myFICO forums, Federal Reserve studies, and CNBC's published FICO impact analysis.
      </Alert>

      {/* Score system + model picker */}
      <Paper sx={{ p: 2 }}>
        <Stack spacing={2}>
          <ToggleButtonGroup value={scoreSystem} exclusive size="small"
            onChange={(_, v) => v && setScoreSystem(v)}>
            <ToggleButton value="fico">FICO</ToggleButton>
            <ToggleButton value="vantage">VantageScore</ToggleButton>
          </ToggleButtonGroup>

          {scoreSystem === 'fico' ? (
            <TextField select size="small" fullWidth label="Scoring model"
              value={selectedModel} onChange={e => setSelectedModel(e.target.value)}>
              {FICO_MODEL_GROUPS.flatMap(g => [
                <MenuItem
                  key={`hdr-${g.label}`}
                  disabled
                  sx={{
                    opacity: '1 !important',
                    fontSize: 11, fontWeight: 700, letterSpacing: 0.6,
                    textTransform: 'uppercase',
                    color: 'text.secondary',
                    backgroundColor: 'action.hover',
                  }}
                >
                  {g.label}
                </MenuItem>,
                ...g.models.map(m => (
                  <MenuItem key={m.value} value={m.value}>{m.label}</MenuItem>
                )),
              ])}
            </TextField>
          ) : (
            <TextField select size="small" fullWidth label="VantageScore model"
              value={selectedVantageModel} onChange={e => setSelectedVantageModel(e.target.value)}>
              {VANTAGE_MODELS.map(m => <MenuItem key={m.value} value={m.value}>{m.label}</MenuItem>)}
            </TextField>
          )}
        </Stack>
      </Paper>

      {/* Inputs */}
      <Accordion defaultExpanded>
        <AccordionSummary expandIcon={<ExpandMoreIcon />}>
          <Typography sx={{ fontWeight: 600 }}>Payment history (35% FICO / 40% Vantage)</Typography>
        </AccordionSummary>
        <AccordionDetails>
          <Grid container spacing={2}>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Total payments tracked" value={inputs.totalPayments} onChange={n => set('totalPayments', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Paid on time" value={inputs.onTimePayments} onChange={n => set('onTimePayments', n)}
                min={0} max={inputs.totalPayments}
                helperText={`${onTimeRate}% on-time`} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="30-day lates" value={inputs.late30} onChange={n => set('late30', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="60-day lates" value={inputs.late60} onChange={n => set('late60', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="90+ day lates" value={inputs.late90} onChange={n => set('late90', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Months since most recent late" value={inputs.monthsSinceLate} onChange={n => set('monthsSinceLate', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Collections" value={inputs.collections} onChange={n => set('collections', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Medical collections" value={inputs.medCollections} onChange={n => set('medCollections', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Bankruptcies" value={inputs.bankruptcies} onChange={n => set('bankruptcies', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <TextField fullWidth size="small" select label="Bankruptcy chapter"
                value={inputs.bankruptcyChapter}
                onChange={e => set('bankruptcyChapter', +e.target.value as 7 | 13)}>
                <MenuItem value={7}>Chapter 7 (drops off at 10 yrs)</MenuItem>
                <MenuItem value={13}>Chapter 13 (drops off at 7 yrs)</MenuItem>
              </TextField>
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Months since bankruptcy" value={inputs.monthsSinceBankruptcy}
                onChange={n => set('monthsSinceBankruptcy', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Foreclosures" value={inputs.foreclosures} onChange={n => set('foreclosures', n)} min={0} />
            </Grid>
            {bankruptcyDesc && (
              <Grid size={12}>
                <Alert severity="info" variant="outlined">{bankruptcyDesc}</Alert>
              </Grid>
            )}
          </Grid>
        </AccordionDetails>
      </Accordion>

      <Accordion>
        <AccordionSummary expandIcon={<ExpandMoreIcon />}>
          <Typography sx={{ fontWeight: 600 }}>Amounts owed / utilization (30% FICO / 20% Vantage)</Typography>
        </AccordionSummary>
        <AccordionDetails>
          <Grid container spacing={2}>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Total credit limit ($)" value={inputs.totalLimit} onChange={n => set('totalLimit', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Total card balance ($)" value={inputs.totalBalance} onChange={n => set('totalBalance', n)} min={0}
                helperText={`${utilization.toFixed(1)}% utilization`} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Cards w/ balance" value={inputs.cardsWithBalance} onChange={n => set('cardsWithBalance', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Total cards" value={inputs.totalCards} onChange={n => set('totalCards', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Installment balance ($)" value={inputs.installBalance} onChange={n => set('installBalance', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Installment original ($)" value={inputs.installOriginal} onChange={n => set('installOriginal', n)} min={0} />
            </Grid>
            {scoreSystem === 'vantage' && (
              <>
                <Grid size={{ xs: 6, md: 3 }}>
                  <NumField label="Available credit ($)" value={inputs.availableCredit} onChange={n => set('availableCredit', n)} min={0} />
                </Grid>
                <Grid size={{ xs: 6, md: 3 }}>
                  <NumField label="Total debt ($)" value={inputs.totalDebt} onChange={n => set('totalDebt', n)} min={0} />
                </Grid>
              </>
            )}
          </Grid>
        </AccordionDetails>
      </Accordion>

      <Accordion>
        <AccordionSummary expandIcon={<ExpandMoreIcon />}>
          <Typography sx={{ fontWeight: 600 }}>Length of history (15% FICO) &amp; credit mix (10%)</Typography>
        </AccordionSummary>
        <AccordionDetails>
          <Grid container spacing={2}>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Oldest account (years)" value={inputs.oldestAccount} onChange={n => set('oldestAccount', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Average age (years)" value={inputs.avgAge} onChange={n => set('avgAge', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Newest account (months)" value={inputs.newestAccount} onChange={n => set('newestAccount', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Open accounts" value={inputs.openAccounts} onChange={n => set('openAccounts', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 4, md: 3 }}>
              <NumField label="# credit cards" value={inputs.mixCards} onChange={n => set('mixCards', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 4, md: 3 }}>
              <NumField label="# installment loans" value={inputs.mixInstall} onChange={n => set('mixInstall', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 4, md: 3 }}>
              <NumField label="# mortgages" value={inputs.mixMortgage} onChange={n => set('mixMortgage', n)} min={0} />
            </Grid>
          </Grid>
        </AccordionDetails>
      </Accordion>

      <Accordion>
        <AccordionSummary expandIcon={<ExpandMoreIcon />}>
          <Typography sx={{ fontWeight: 600 }}>New credit (10%)</Typography>
        </AccordionSummary>
        <AccordionDetails>
          <Grid container spacing={2}>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Hard inquiries (last 12 mo)" value={inputs.inquiries12} onChange={n => set('inquiries12', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Hard inquiries (last 24 mo)" value={inputs.inquiries24} onChange={n => set('inquiries24', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="New accounts opened" value={inputs.newAccounts} onChange={n => set('newAccounts', n)} min={0} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <NumField label="Months since newest" value={inputs.monthsSinceNew} onChange={n => set('monthsSinceNew', n)} min={0} />
            </Grid>
          </Grid>
        </AccordionDetails>
      </Accordion>

      {(isTrendedFico || isVantage40) && (
        <Accordion>
          <AccordionSummary expandIcon={<ExpandMoreIcon />}>
            <Typography sx={{ fontWeight: 600 }}>Trended data ({isTrendedFico ? 'FICO 10T' : 'VantageScore 4.0'})</Typography>
          </AccordionSummary>
          <AccordionDetails>
            <Grid container spacing={2}>
              <Grid size={{ xs: 12, md: 6 }}>
                <TextField fullWidth size="small" select label="Balance trend (24 mo)"
                  value={inputs.balanceTrend}
                  onChange={e => set('balanceTrend', e.target.value as FicoInputs['balanceTrend'])}>
                  <MenuItem value="decreasing">Decreasing — rewarded</MenuItem>
                  <MenuItem value="stable">Stable</MenuItem>
                  <MenuItem value="increasing">Increasing — penalized</MenuItem>
                </TextField>
              </Grid>
              {isTrendedFico && (
                <Grid size={{ xs: 12, md: 6 }}>
                  <TextField fullWidth size="small" select label="Payment pattern"
                    value={inputs.paymentPattern}
                    onChange={e => set('paymentPattern', e.target.value as FicoInputs['paymentPattern'])}>
                    <MenuItem value="transactor">Transactor — pays in full</MenuItem>
                    <MenuItem value="revolver">Revolver — carries balance</MenuItem>
                  </TextField>
                </Grid>
              )}
            </Grid>
          </AccordionDetails>
        </Accordion>
      )}

      {/* Compute button */}
      <Box sx={{ textAlign: 'center' }}>
        <Button size="large" variant="contained" onClick={compute}>Calculate Score</Button>
      </Box>

      {/* Result */}
      {result && (
        <Paper sx={{ p: 3 }} id="fico-result">
          <Stack alignItems="center" sx={{ mb: 2 }}>
            <Typography variant="overline" color="text.secondary" sx={{ letterSpacing: 1 }}>
              {result.scoreSystem === 'fico' ? selectedModel : selectedVantageModel}
            </Typography>
            <Typography variant="h1" sx={{ fontWeight: 800, color: result.band.color, lineHeight: 1 }}>
              {result.score}
            </Typography>
            <Typography variant="caption" color="text.secondary">
              Range {result.rangeMin}–{result.rangeMax}
            </Typography>
            <Chip
              label={result.band.label}
              sx={{ mt: 1, backgroundColor: result.band.color, color: '#fff', fontWeight: 600 }}
            />
            <Box sx={{ width: '100%', maxWidth: 480, mt: 2 }}>
              <LinearProgress
                variant="determinate"
                value={result.gaugePct}
                sx={{
                  height: 12, borderRadius: 1,
                  '& .MuiLinearProgress-bar': { backgroundColor: result.band.color },
                }}
              />
            </Box>
          </Stack>

          <Divider sx={{ my: 2 }}><Typography variant="caption">Factor breakdown</Typography></Divider>
          <Stack spacing={1.5}>
            {result.factors.map(f => (
              <Box key={f.label}>
                <Stack direction="row" justifyContent="space-between" sx={{ mb: 0.5 }}>
                  <Typography variant="body2" sx={{ fontWeight: 500 }}>{f.label}</Typography>
                  <Typography variant="caption" color="text.secondary">
                    {Math.round(f.weight * 100)}% weight · score {f.score}/100
                  </Typography>
                </Stack>
                <LinearProgress
                  variant="determinate"
                  value={f.score}
                  sx={{ height: 8, borderRadius: 1, '& .MuiLinearProgress-bar': { backgroundColor: f.color } }}
                />
              </Box>
            ))}
          </Stack>

          {(result.positives.length > 0 || result.negatives.length > 0) && (
            <Divider sx={{ my: 2 }}><Typography variant="caption">Insights</Typography></Divider>
          )}
          {result.positives.length > 0 && (
            <List dense>
              {result.positives.map((p, idx) => (
                <ListItem key={idx}>
                  <ListItemIcon sx={{ minWidth: 32 }}><CheckCircleIcon fontSize="small" color="success" /></ListItemIcon>
                  <ListItemText primary={p} primaryTypographyProps={{ variant: 'body2' }} />
                </ListItem>
              ))}
            </List>
          )}
          {result.negatives.length > 0 && (
            <List dense>
              {result.negatives.map((n, idx) => (
                <ListItem key={idx}>
                  <ListItemIcon sx={{ minWidth: 32 }}><ErrorIcon fontSize="small" color="error" /></ListItemIcon>
                  <ListItemText primary={n} primaryTypographyProps={{ variant: 'body2' }} />
                </ListItem>
              ))}
            </List>
          )}
        </Paper>
      )}
    </Stack>
  );
}
