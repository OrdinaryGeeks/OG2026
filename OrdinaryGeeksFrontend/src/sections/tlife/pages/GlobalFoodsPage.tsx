import {
  Alert, Box, Button, Chip, IconButton, Stack, TextField, Tooltip,
  Typography,
} from '@mui/material';
import { Add, Delete, Edit, Refresh } from '@mui/icons-material';
import { DataGrid, GridColDef, GridRenderCellParams } from '@mui/x-data-grid';
import { useEffect, useMemo, useState } from 'react';
import { api, errorMessage } from '../api/client';
import { useAuth } from '../contexts/AuthContext';
import type { CreateFoodItemRequest, FoodItemDto } from '../types';
import { FoodEditDialog } from '../components/FoodEditDialog';

/**
 * Global / curated food library.
 * - Any signed-in user can read.
 * - Admin can create, edit, delete via /api/admin/global-foods.
 */
export function GlobalFoodsPage() {
  const { isAdmin } = useAuth();
  const [items, setItems] = useState<FoodItemDto[]>([]);
  const [search, setSearch] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState<FoodItemDto | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);

  const load = async () => {
    setBusy(true);
    setError(null);
    try {
      const r = await api.listGlobalFoods('', 1, 500);
      setItems(r.items);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => { load(); }, []);

  const filtered = useMemo(() => {
    const q = search.toLowerCase().trim();
    if (!q) return items;
    return items.filter((i) =>
      i.name.toLowerCase().includes(q) ||
      i.brand.toLowerCase().includes(q));
  }, [items, search]);

  const handleSave = async (req: CreateFoodItemRequest) => {
    if (editing) {
      await api.updateGlobalFood(editing.id, req);
    } else {
      await api.createGlobalFood(req);
    }
    await load();
  };

  const handleDelete = async (id: string) => {
    if (!confirm('Delete this global food?')) return;
    try {
      await api.deleteGlobalFood(id);
      await load();
    } catch (e) {
      setError(errorMessage(e));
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
      field: 'calories',
      headerName: 'Calories',
      width: 100,
      type: 'number',
      valueGetter: (_v, row) => row.nutrition?.calories ?? null,
    },
    {
      field: 'protein',
      headerName: 'Protein',
      width: 90,
      type: 'number',
      valueGetter: (_v, row) => row.nutrition?.proteinG ?? null,
    },
  ];
  if (isAdmin) {
    cols.push({
      field: 'actions',
      headerName: '',
      width: 100,
      sortable: false,
      filterable: false,
      renderCell: (p) => (
        <>
          <Tooltip title="Edit">
            <IconButton size="small" onClick={() => {
              setEditing(p.row); setDialogOpen(true);
            }}>
              <Edit fontSize="small" />
            </IconButton>
          </Tooltip>
          <Tooltip title="Delete">
            <IconButton size="small" onClick={() => handleDelete(p.row.id)}>
              <Delete fontSize="small" />
            </IconButton>
          </Tooltip>
        </>
      ),
    });
  }

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={2}>
        <Typography variant="h4" fontWeight={700} flexGrow={1}>
          Global Food Library
        </Typography>
        <Chip
          color={isAdmin ? 'primary' : 'default'}
          label={isAdmin ? 'Editable (admin)' : 'Read-only'}
          size="small"
        />
        {isAdmin && (
          <Button
            variant="contained"
            startIcon={<Add />}
            onClick={() => { setEditing(null); setDialogOpen(true); }}
          >
            New Global Food
          </Button>
        )}
        <Tooltip title="Refresh">
          <IconButton onClick={load}>
            <Refresh />
          </IconButton>
        </Tooltip>
      </Stack>

      <TextField
        size="small"
        label="Search"
        value={search}
        onChange={(e) => setSearch(e.target.value)}
        sx={{ maxWidth: 400 }}
      />

      {error && <Alert severity="error">{error}</Alert>}

      <Box sx={{ height: 600, width: '100%', bgcolor: 'background.paper' }}>
        <DataGrid
          rows={filtered}
          columns={cols}
          loading={busy}
          getRowId={(r) => r.id}
          pageSizeOptions={[25, 50, 100]}
          initialState={{
            pagination: { paginationModel: { pageSize: 25 } },
            sorting: { sortModel: [{ field: 'name', sort: 'asc' }] },
          }}
          disableRowSelectionOnClick
        />
      </Box>

      <FoodEditDialog
        open={dialogOpen}
        initial={editing}
        onClose={() => setDialogOpen(false)}
        onSave={handleSave}
        title={editing ? 'Edit Global Food' : 'New Global Food'}
      />
    </Stack>
  );
}
