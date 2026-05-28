import { useEffect } from 'react';
import {
  Alert, Box, Button, CircularProgress, FormControl,
  MenuItem, Select, Stack, Typography,
} from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { useGroupStore } from '../store/groupStore';

/**
 * Sits at the top of every page that needs an active group. Drives the
 * `activeGroupId` in the section store. If the user has no groups yet,
 * tells them to go create or join one.
 */
export function GroupPicker() {
  const { groups, activeGroupId, loading, error, refresh, setActive } = useGroupStore();

  useEffect(() => {
    if (groups.length === 0 && !loading) {
      void refresh();
    }
    // We want this to run once on mount; refresh is stable.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  if (loading && groups.length === 0) {
    return <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}><CircularProgress size={24} /></Box>;
  }
  if (error) {
    return <Alert severity="error" sx={{ my: 2 }}>{error}</Alert>;
  }
  if (groups.length === 0) {
    return (
      <Alert
        severity="info"
        sx={{ my: 2 }}
        action={
          <Button component={RouterLink} to="/groupnotetake/groups" color="inherit" size="small">
            Manage groups
          </Button>
        }
      >
        You aren't in any groups yet. Create one or join with a code.
      </Alert>
    );
  }

  return (
    <Stack direction="row" spacing={2} alignItems="center" sx={{ my: 2 }}>
      <Typography variant="subtitle2">Group:</Typography>
      <FormControl size="small" sx={{ minWidth: 240 }}>
        <Select
          value={activeGroupId ?? ''}
          onChange={(e) => setActive(e.target.value)}
        >
          {groups.map((g) => (
            <MenuItem key={g.id} value={g.id}>
              {g.name} <Box component="span" sx={{ opacity: 0.6, ml: 1 }}>({g.memberCount})</Box>
            </MenuItem>
          ))}
        </Select>
      </FormControl>
      <Button component={RouterLink} to="/groupnotetake/groups" size="small">
        Manage
      </Button>
    </Stack>
  );
}
