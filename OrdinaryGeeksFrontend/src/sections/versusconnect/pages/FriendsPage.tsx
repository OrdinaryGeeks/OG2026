import { useEffect, useState } from 'react';
import {
  Alert,
  Avatar,
  Box,
  Button,
  Chip,
  List,
  ListItem,
  ListItemAvatar,
  ListItemText,
  Stack,
  TextField,
  Typography,
} from '@mui/material';
import { Friend, vcApi } from '../api';

export function FriendsPage() {
  const [friends, setFriends] = useState<Friend[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [addId, setAddId] = useState('');
  const [busy, setBusy] = useState(false);

  const reload = async () => {
    try {
      setFriends(await vcApi.listFriends());
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed.');
    }
  };

  useEffect(() => {
    reload();
  }, []);

  const add = async () => {
    if (!addId.trim()) return;
    setBusy(true);
    try {
      await vcApi.requestFriend(addId.trim());
      setAddId('');
      await reload();
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed.');
    } finally {
      setBusy(false);
    }
  };

  const accept = async (id: number) => {
    await vcApi.acceptFriend(id);
    await reload();
  };
  const decline = async (id: number) => {
    await vcApi.declineFriend(id);
    await reload();
  };
  const remove = async (id: number) => {
    await vcApi.removeFriend(id);
    await reload();
  };

  return (
    <Box>
      <Typography variant="h5" mb={2}>
        Friends
      </Typography>
      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {error}
        </Alert>
      )}
      <Stack direction="row" spacing={1} mb={3}>
        <TextField
          label="Player user id"
          value={addId}
          onChange={(e) => setAddId(e.target.value)}
          size="small"
          helperText="Use the player's profile page URL to find their user id."
          sx={{ flexGrow: 1 }}
        />
        <Button variant="contained" disabled={busy} onClick={add}>
          Send request
        </Button>
      </Stack>

      <List>
        {friends.map((f) => (
          <ListItem
            key={f.friendshipId}
            secondaryAction={
              f.status === 'Pending' && f.theyRequested ? (
                <Stack direction="row" spacing={1}>
                  <Button size="small" variant="contained" onClick={() => accept(f.friendshipId)}>
                    Accept
                  </Button>
                  <Button size="small" onClick={() => decline(f.friendshipId)}>
                    Decline
                  </Button>
                </Stack>
              ) : (
                <Button size="small" color="error" onClick={() => remove(f.friendshipId)}>
                  Remove
                </Button>
              )
            }
          >
            <ListItemAvatar>
              <Avatar src={f.avatarUrl ?? undefined}>{f.displayName.charAt(0)}</Avatar>
            </ListItemAvatar>
            <ListItemText
              primary={f.displayName}
              secondary={
                <>
                  <Chip
                    size="small"
                    label={f.status}
                    color={f.status === 'Accepted' ? 'success' : f.status === 'Pending' ? 'warning' : 'default'}
                  />{' '}
                  {f.status === 'Pending' && (f.theyRequested ? 'wants to be friends' : 'request sent')}
                </>
              }
            />
          </ListItem>
        ))}
      </List>
      {friends.length === 0 && <Typography color="text.secondary">No friends yet.</Typography>}
    </Box>
  );
}
