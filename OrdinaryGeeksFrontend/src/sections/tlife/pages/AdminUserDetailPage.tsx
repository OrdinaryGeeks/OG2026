import {
  Alert, Box, Button, Card, CardContent, Chip, IconButton, LinearProgress,
  Stack, Tooltip, Typography,
} from '@mui/material';
import {
  ArrowBack, CloudDownload, CloudUpload, Publish, Refresh,
} from '@mui/icons-material';
import { DataGrid, GridColDef, GridRenderCellParams } from '@mui/x-data-grid';
import { useEffect, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { FoodItemDto, FullBackup, ImportResult } from '../types';

/**
 * Admin: deep-dive into one user. Shows their food list with a
 * "promote to global" button on each row, plus full backup
 * download/upload for that user.
 */
export function AdminUserDetailPage() {
  const { userId } = useParams<{ userId: string }>();
  const nav = useNavigate();
  const fileRef = useRef<HTMLInputElement>(null);

  const [foods, setFoods] = useState<FoodItemDto[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [importBusy, setImportBusy] = useState(false);
  const [importResult, setImportResult] = useState<ImportResult | null>(null);

  const load = async () => {
    if (!userId) return;
    setBusy(true);
    setError(null);
    try {
      const r = await api.listUserFoods(userId);
      setFoods(r.items);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => { load(); }, [userId]);

  const promote = async (id: string) => {
    try {
      await api.promoteFood(id);
      await load();
    } catch (e) {
      setError(errorMessage(e));
    }
  };

  const downloadBackup = async () => {
    if (!userId) return;
    try {
      const blob = await api.exportUserBackup(userId);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      const stamp = new Date().toISOString()
        .replace(/[:T]/g, '-').slice(0, 16);
      a.download = `transformativelife-${userId}-${stamp}.json`;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
    } catch (e) {
      setError(errorMessage(e));
    }
  };

  const onPickImport = () => fileRef.current?.click();
  const onImport = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = '';
    if (!file || !userId) return;
    if (!confirm(`Import this backup INTO user ${userId}? `
      + 'Existing matched items (by clientId) will be overwritten.')) return;

    setImportBusy(true);
    setError(null);
    setImportResult(null);
    try {
      const text = await file.text();
      const parsed = JSON.parse(text) as FullBackup;
      const r = await api.adminImportBackup(userId, parsed,
        { overwriteExisting: true });
      setImportResult(r);
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setImportBusy(false);
    }
  };

  const cols: GridColDef<FoodItemDto>[] = [
    { field: 'name', headerName: 'Name', flex: 1, minWidth: 180 },
    { field: 'brand', headerName: 'Brand', flex: 0.7, minWidth: 140 },
    {
      field: 'serving',
      headerName: 'Serving',
      width: 120,
      renderCell: (p: GridRenderCellParams<FoodItemDto>) =>
        `${p.row.servingSize} ${p.row.servingUnit}`,
    },
    {
      field: 'calories', headerName: 'Calories', width: 100, type: 'number',
      valueGetter: (_v, row) => row.nutrition?.calories ?? null,
    },
    {
      field: 'promoted', headerName: 'Status', width: 110,
      renderCell: (p) => p.row.promotedToGlobal
        ? <Chip color="success" size="small" label="Global" />
        : <Chip size="small" label="Private" />,
    },
    {
      field: 'actions', headerName: '', width: 110,
      sortable: false, filterable: false,
      renderCell: (p) => p.row.promotedToGlobal ? null : (
        <Tooltip title="Promote to global library">
          <IconButton size="small" onClick={() => promote(p.row.id)}>
            <Publish fontSize="small" />
          </IconButton>
        </Tooltip>
      ),
    },
  ];

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={2}>
        <IconButton onClick={() => nav('/admin/users')}>
          <ArrowBack />
        </IconButton>
        <Typography variant="h4" fontWeight={700} flexGrow={1}>
          User Detail
        </Typography>
        <Tooltip title="Refresh">
          <IconButton onClick={load}><Refresh /></IconButton>
        </Tooltip>
      </Stack>

      <Card>
        <CardContent>
          <Stack spacing={2}>
            <Typography variant="subtitle2" color="text.secondary">
              User ID
            </Typography>
            <Typography sx={{ fontFamily: 'monospace' }}>
              {userId}
            </Typography>

            <input ref={fileRef} type="file" hidden
              accept="application/json,.json" onChange={onImport} />
            <Stack direction="row" spacing={1}>
              <Button variant="outlined" startIcon={<CloudDownload />}
                onClick={downloadBackup}>
                Download User Backup
              </Button>
              <Button variant="outlined" startIcon={<CloudUpload />}
                onClick={onPickImport} disabled={importBusy}>
                Import Backup For User
              </Button>
            </Stack>

            {importBusy && <LinearProgress />}
            {importResult && (
              <Alert severity="success">
                Imported: {importResult.foodItemsImported} foods,{' '}
                {importResult.workoutSessionsImported} sessions,{' '}
                {importResult.exercisesImported} exercises,{' '}
                {importResult.mealsImported} meals
                {' '}({importResult.skipped} skipped)
              </Alert>
            )}
          </Stack>
        </CardContent>
      </Card>

      {error && <Alert severity="error">{error}</Alert>}

      <Typography variant="h6">Personal Food Library</Typography>
      <Box sx={{ height: 500, width: '100%', bgcolor: 'background.paper' }}>
        <DataGrid
          rows={foods}
          columns={cols}
          loading={busy}
          getRowId={(r) => r.id}
          pageSizeOptions={[25, 50, 100]}
          initialState={{
            pagination: { paginationModel: { pageSize: 25 } },
          }}
          disableRowSelectionOnClick
        />
      </Box>
    </Stack>
  );
}
