import { useEffect, useMemo, useState } from 'react';
import {
  Alert, Box, Button, Chip, CircularProgress, Dialog, DialogActions,
  DialogContent, DialogContentText, DialogTitle, IconButton, Stack,
  TextField, Tooltip, Typography,
} from '@mui/material';
import {
  AdminPanelSettings, DeleteOutline, RemoveModerator, Refresh,
} from '@mui/icons-material';
import { DataGrid, type GridColDef } from '@mui/x-data-grid';
import { format, parseISO } from 'date-fns';
import { useAuthStore } from '@/auth/authStore';
import {
  adminUsersApi,
  type AdminUserRow,
  type DeleteUserResult,
} from './api';

/**
 * Platform-wide user management. Lists every signed-up user with role +
 * activity summary, lets admins promote / demote / delete. Photo and
 * document content is never returned by these endpoints — the page only
 * surfaces metadata.
 */
export function AdminUsersPage() {
  const me = useAuthStore((s) => s.user);
  const [rows, setRows] = useState<AdminUserRow[]>([]);
  const [totalAdmins, setTotalAdmins] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [pending, setPending] = useState<
    | { kind: 'promote' | 'demote' | 'delete'; row: AdminUserRow }
    | null
  >(null);
  const [working, setWorking] = useState(false);
  const [deleteResult, setDeleteResult] = useState<DeleteUserResult | null>(
    null,
  );


  const load = async () => {
    setBusy(true);
    setError(null);
    try {
      const r = await adminUsersApi.list();
      setRows(r.users);
      setTotalAdmins(r.totalAdmins);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => { load(); }, []);

  const filtered = useMemo(() => {
    const q = search.toLowerCase().trim();
    if (!q) return rows;
    return rows.filter((u) =>
      u.email.toLowerCase().includes(q)
      || (u.displayName ?? '').toLowerCase().includes(q));
  }, [rows, search]);

  const runAction = async () => {
    if (!pending) return;
    setWorking(true);
    setError(null);
    setDeleteResult(null);
    try {
      const id = pending.row.id;
      if (pending.kind === 'promote') {
        await adminUsersApi.promote(id);
      } else if (pending.kind === 'demote') {
        await adminUsersApi.demote(id);
      } else {
        const result = await adminUsersApi.remove(id);
        setDeleteResult(result);
      }
      setPending(null);
      await load();
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setWorking(false);
    }
  };

  const cols: GridColDef<AdminUserRow>[] = [
    {
      field: 'email', headerName: 'Email', flex: 1, minWidth: 240,
      renderCell: (p) => (
        <Stack direction="row" alignItems="center" spacing={1}>
          <span>{p.value as string}</span>
          {p.row.isCurrentUser && (
            <Chip size="small" label="you" variant="outlined" />
          )}
        </Stack>
      ),
    },
    {
      field: 'displayName', headerName: 'Display Name',
      flex: 0.7, minWidth: 160,
      valueGetter: (_v, row) => row.displayName ?? '—',
    },
    {
      field: 'isAdmin', headerName: 'Role', width: 100,
      renderCell: (p) => p.value
        ? <Chip size="small" color="warning" label="Admin" />
        : <Chip size="small" label="User" />,
    },
    {
      field: 'sections', headerName: 'Sections',
      flex: 0.8, minWidth: 180, sortable: false, filterable: false,
      renderCell: (p) => {
        const arr = (p.value as string[]) ?? [];
        if (arr.length === 0) return (
          <Typography variant="caption" color="text.secondary">—</Typography>
        );
        return (
          <Stack direction="row" spacing={0.5} flexWrap="wrap">
            {arr.map((s) => (
              <Chip key={s} size="small" label={s} variant="outlined" />
            ))}
          </Stack>
        );
      },
    },
    {
      field: 'createdAt', headerName: 'Joined', width: 130,
      valueGetter: (_v, row) => {
        try { return format(parseISO(row.createdAt), 'MMM d, yyyy'); }
        catch { return row.createdAt; }
      },
    },
    {
      field: 'lastLoginAt', headerName: 'Last seen', width: 130,
      valueGetter: (_v, row) => {
        if (!row.lastLoginAt) return '—';
        try { return format(parseISO(row.lastLoginAt), 'MMM d, yyyy'); }
        catch { return row.lastLoginAt; }
      },
    },
    {
      field: 'actions', headerName: '', width: 160,
      sortable: false, filterable: false,
      renderCell: (p) => (
        <Stack direction="row">
          {p.row.isAdmin
            ? (
              <Tooltip title={p.row.isCurrentUser
                ? "Can't demote yourself"
                : 'Remove Admin role'}>
                <span>
                  <IconButton
                    size="small"
                    disabled={p.row.isCurrentUser}
                    onClick={() => setPending(
                      { kind: 'demote', row: p.row })}>
                    <RemoveModerator fontSize="small" />
                  </IconButton>
                </span>
              </Tooltip>
            )
            : (
              <Tooltip title="Make Admin">
                <IconButton size="small"
                  onClick={() => setPending(
                    { kind: 'promote', row: p.row })}>
                  <AdminPanelSettings fontSize="small" />
                </IconButton>
              </Tooltip>
            )}
          <Tooltip title={p.row.isCurrentUser
            ? "Can't delete yourself"
            : 'Delete account'}>
            <span>
              <IconButton
                size="small"
                color="error"
                disabled={p.row.isCurrentUser}
                onClick={() => setPending(
                  { kind: 'delete', row: p.row })}>
                <DeleteOutline fontSize="small" />
              </IconButton>
            </span>
          </Tooltip>
        </Stack>
      ),
    },
  ];

  return (
    <Stack spacing={2} sx={{ p: 3 }}>
      <Stack direction="row" alignItems="center" spacing={2}>
        <Typography variant="h4" fontWeight={700} flexGrow={1}>
          User Management
        </Typography>
        <Typography variant="body2" color="text.secondary">
          {rows.length} users · {totalAdmins} admin
          {totalAdmins === 1 ? '' : 's'}
        </Typography>
        <Tooltip title="Refresh">
          <span>
            <IconButton onClick={load} disabled={busy}>
              {busy ? <CircularProgress size={18} /> : <Refresh />}
            </IconButton>
          </span>
        </Tooltip>
      </Stack>

      <Alert severity="info">
        Admin actions are limited to account-level controls (role, delete).
        User-owned photos and documents are not exposed to admins.
      </Alert>

      <TextField
        size="small"
        label="Filter by email or display name"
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
          initialState={{ pagination: { paginationModel: { pageSize: 25 } } }}
          disableRowSelectionOnClick
        />
      </Box>

      <ConfirmDialog
        pending={pending}
        working={working}
        currentUserId={me?.id}
        onClose={() => setPending(null)}
        onConfirm={runAction}
      />

      <DeleteResultDialog
        result={deleteResult}
        onClose={() => setDeleteResult(null)}
      />
    </Stack>
  );
}

function DeleteResultDialog({
  result,
  onClose,
}: {
  result: DeleteUserResult | null;
  onClose: () => void;
}) {
  if (!result) return null;
  const sections = result.sectionReports.filter(
    (s) => s.rowsDeleted > 0 || s.objectsDeleted > 0 || s.warnings.length > 0,
  );
  const hasWarnings = result.sectionReports.some(
    (s) => s.warnings.length > 0,
  );
  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Account deleted</DialogTitle>
      <DialogContent>
        <DialogContentText sx={{ mb: 2 }}>
          {result.totalRowsDeleted} DB rows removed
          {result.totalObjectsDeleted > 0
            ? ` · ${result.totalObjectsDeleted} R2 object${
                result.totalObjectsDeleted === 1 ? '' : 's'
              } deleted`
            : ''}
          .
        </DialogContentText>
        {sections.length === 0 ? (
          <Typography variant="body2" color="text.secondary">
            No section data was attached to this account.
          </Typography>
        ) : (
          <Stack spacing={1}>
            {sections.map((s) => (
              <Box key={s.sectionName}>
                <Typography variant="subtitle2">
                  {s.sectionName}: {s.rowsDeleted} row
                  {s.rowsDeleted === 1 ? '' : 's'}
                  {s.objectsDeleted > 0 && (
                    <> · {s.objectsDeleted} R2 object
                      {s.objectsDeleted === 1 ? '' : 's'}</>
                  )}
                </Typography>
                {Object.keys(s.byTable).length > 0 && (
                  <Typography
                    variant="caption"
                    color="text.secondary"
                    sx={{ display: 'block', ml: 1 }}
                  >
                    {Object.entries(s.byTable)
                      .map(([t, n]) => `${t}: ${n}`)
                      .join(' · ')}
                  </Typography>
                )}
                {s.warnings.length > 0 && (
                  <Alert severity="warning" sx={{ mt: 0.5 }}>
                    {s.warnings.map((w, i) => (
                      <Typography key={i} variant="caption" display="block">
                        {w}
                      </Typography>
                    ))}
                  </Alert>
                )}
              </Box>
            ))}
          </Stack>
        )}
        {hasWarnings && (
          <Alert severity="info" sx={{ mt: 2 }}>
            Warnings are non-fatal — R2 orphans (if any) can be cleaned up
            by a sweep job later.
          </Alert>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} variant="contained">Close</Button>
      </DialogActions>
    </Dialog>
  );
}

function ConfirmDialog({
  pending, working, currentUserId, onClose, onConfirm,
}: {
  pending:
    | { kind: 'promote' | 'demote' | 'delete'; row: AdminUserRow }
    | null;
  working: boolean;
  currentUserId?: string;
  onClose: () => void;
  onConfirm: () => void;
}) {
  if (!pending) return null;
  const { kind, row } = pending;
  const title = kind === 'promote'
    ? 'Make this user an admin?'
    : kind === 'demote'
      ? 'Remove this user\'s admin role?'
      : 'Delete this account?';
  const body = kind === 'promote'
    ? `${row.email} will be able to see all users and manage roles.`
    : kind === 'demote'
      ? `${row.email} will lose admin access. They\'ll still be a normal user.`
      : `${row.email}'s account will be deleted. They won't be able to sign in again. Their content (photos, documents, structured records) will remain in section tables but become unreachable.`;
  const confirmLabel = kind === 'delete' ? 'Delete account' : 'Confirm';
  const confirmColor: 'primary' | 'error' = kind === 'delete' ? 'error' : 'primary';
  const targetingSelf = row.id === currentUserId;
  return (
    <Dialog open onClose={working ? undefined : onClose} maxWidth="xs" fullWidth>
      <DialogTitle>{title}</DialogTitle>
      <DialogContent>
        <DialogContentText>{body}</DialogContentText>
        {targetingSelf && (
          <Alert severity="error" sx={{ mt: 2 }}>
            This is your own account — the server will refuse.
          </Alert>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={working}>Cancel</Button>
        <Button
          onClick={onConfirm}
          color={confirmColor}
          variant="contained"
          disabled={working || targetingSelf}>
          {working
            ? <CircularProgress size={18} color="inherit" />
            : confirmLabel}
        </Button>
      </DialogActions>
    </Dialog>
  );
}

function errorMessage(e: unknown): string {
  if (typeof e === 'object' && e !== null) {
    const anyErr = e as {
      response?: { data?: { message?: string; title?: string } };
      message?: string;
    };
    return anyErr.response?.data?.message
      ?? anyErr.response?.data?.title
      ?? anyErr.message
      ?? 'Request failed.';
  }
  return String(e);
}
