import {
  Alert, Box, Chip, IconButton, Stack, TextField, Tooltip, Typography,
} from '@mui/material';
import { CloudDownload, Refresh, Visibility } from '@mui/icons-material';
import { DataGrid, GridColDef } from '@mui/x-data-grid';
import { useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { format, parseISO } from 'date-fns';
import { api, errorMessage } from '../api/client';
import type { UserSummary } from '../types';

/**
 * Admin-only: list every user with summary info; tap into one to view
 * their data and promote foods.
 */
export function AdminUsersPage() {
  const nav = useNavigate();
  const [users, setUsers] = useState<UserSummary[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [search, setSearch] = useState('');

  const load = async () => {
    setBusy(true);
    setError(null);
    try {
      const r = await api.listUsers();
      setUsers(r);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => { load(); }, []);

  const filtered = useMemo(() => {
    const q = search.toLowerCase().trim();
    if (!q) return users;
    return users.filter((u) =>
      u.email.toLowerCase().includes(q) ||
      (u.displayName ?? '').toLowerCase().includes(q));
  }, [users, search]);

  const downloadBackup = async (u: UserSummary) => {
    try {
      const blob = await api.exportUserBackup(u.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      const stamp = new Date().toISOString()
        .replace(/[:T]/g, '-').slice(0, 16);
      a.download = `transformativelife-${u.email}-${stamp}.json`;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
    } catch (e) {
      setError(errorMessage(e));
    }
  };

  const cols: GridColDef<UserSummary>[] = [
    { field: 'email', headerName: 'Email', flex: 1, minWidth: 220 },
    { field: 'displayName', headerName: 'Display Name',
      flex: 0.7, minWidth: 160 },
    {
      field: 'isAdmin', headerName: 'Role', width: 90,
      renderCell: (p) => p.value
        ? <Chip size="small" color="warning" label="Admin" />
        : <Chip size="small" label="User" />,
    },
    { field: 'foodItemCount', headerName: 'Foods', width: 80,
      type: 'number' },
    {
      field: 'createdAt', headerName: 'Joined', width: 130,
      valueGetter: (_v, row) => {
        try { return format(parseISO(row.createdAt), 'MMM d, yyyy'); }
        catch { return row.createdAt; }
      },
    },
    {
      field: 'actions', headerName: '', width: 130,
      sortable: false, filterable: false,
      renderCell: (p) => (
        <Stack direction="row">
          <Tooltip title="View details">
            <IconButton size="small"
              onClick={() => nav(`/admin/users/${p.row.id}`)}>
              <Visibility fontSize="small" />
            </IconButton>
          </Tooltip>
          <Tooltip title="Download backup">
            <IconButton size="small" onClick={() => downloadBackup(p.row)}>
              <CloudDownload fontSize="small" />
            </IconButton>
          </Tooltip>
        </Stack>
      ),
    },
  ];

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={2}>
        <Typography variant="h4" fontWeight={700} flexGrow={1}>
          User Management
        </Typography>
        <Tooltip title="Refresh">
          <IconButton onClick={load}><Refresh /></IconButton>
        </Tooltip>
      </Stack>

      <TextField
        size="small"
        label="Filter"
        value={search}
        onChange={(e) => setSearch(e.target.value)}
        sx={{ maxWidth: 360 }}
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
          }}
          disableRowSelectionOnClick
        />
      </Box>
    </Stack>
  );
}
