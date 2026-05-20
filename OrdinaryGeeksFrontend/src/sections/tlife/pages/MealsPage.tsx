import {
  Alert, Box, IconButton, Stack, Tooltip, Typography,
} from '@mui/material';
import { Delete, Refresh } from '@mui/icons-material';
import { DataGrid, GridColDef } from '@mui/x-data-grid';
import { useEffect, useState } from 'react';
import { api, errorMessage } from '../api/client';
import type { MealEntryDto } from '../types';

export function MealsPage() {
  const [items, setItems] = useState<MealEntryDto[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const load = async () => {
    setBusy(true);
    setError(null);
    try {
      const r = await api.listMeals();
      setItems(r);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => { load(); }, []);

  const onDelete = async (id: string) => {
    if (!confirm('Delete this meal?')) return;
    try {
      await api.deleteMeal(id);
      await load();
    } catch (e) {
      setError(errorMessage(e));
    }
  };

  const cols: GridColDef<MealEntryDto>[] = [
    { field: 'date', headerName: 'Date', width: 120 },
    { field: 'category', headerName: 'Meal', width: 100 },
    { field: 'name', headerName: 'Item', flex: 1, minWidth: 200 },
    {
      field: 'size',
      headerName: 'Size',
      width: 110,
      valueGetter: (_v, row) =>
        row.size ? `${row.size} ${row.sizeUnit ?? ''}`.trim() : '',
    },
    {
      field: 'cal',
      headerName: 'Calories',
      width: 100,
      type: 'number',
      valueGetter: (_v, row) =>
        row.calories ?? row.nutrition?.calories ?? null,
    },
    {
      field: 'protein',
      headerName: 'Protein',
      width: 90,
      type: 'number',
      valueGetter: (_v, row) => row.nutrition?.proteinG ?? null,
    },
    {
      field: 'carbs',
      headerName: 'Carbs',
      width: 80,
      type: 'number',
      valueGetter: (_v, row) => row.nutrition?.totalCarbsG ?? null,
    },
    {
      field: 'fat',
      headerName: 'Fat',
      width: 80,
      type: 'number',
      valueGetter: (_v, row) => row.nutrition?.totalFatG ?? null,
    },
    {
      field: 'actions',
      headerName: '',
      width: 60,
      sortable: false,
      filterable: false,
      renderCell: (p) => (
        <IconButton size="small" onClick={() => onDelete(p.row.id)}>
          <Delete fontSize="small" />
        </IconButton>
      ),
    },
  ];

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={2}>
        <Typography variant="h4" fontWeight={700} flexGrow={1}>
          Meals
        </Typography>
        <Tooltip title="Refresh">
          <IconButton onClick={load}><Refresh /></IconButton>
        </Tooltip>
      </Stack>

      {error && <Alert severity="error">{error}</Alert>}

      <Box sx={{ height: 600, width: '100%', bgcolor: 'background.paper' }}>
        <DataGrid
          rows={items}
          columns={cols}
          loading={busy}
          getRowId={(r) => r.id}
          pageSizeOptions={[25, 50, 100]}
          initialState={{
            pagination: { paginationModel: { pageSize: 25 } },
            sorting: { sortModel: [{ field: 'date', sort: 'desc' }] },
          }}
          disableRowSelectionOnClick
        />
      </Box>
    </Stack>
  );
}
