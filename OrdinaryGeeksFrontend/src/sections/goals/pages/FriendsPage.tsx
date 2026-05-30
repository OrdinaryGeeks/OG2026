import { useEffect, useState } from 'react';
import {
  Alert, Button, Card, CardContent, Chip, CircularProgress, Divider, Stack, TextField, Typography,
} from '@mui/material';
import {
  goalsApi, type Friend, type FriendRequest, type UserSearchResult,
} from '../api';

export function FriendsPage() {
  const [friends, setFriends] = useState<Friend[]>([]);
  const [requests, setRequests] = useState<FriendRequest[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [q, setQ] = useState('');
  const [results, setResults] = useState<UserSearchResult[]>([]);
  const [searching, setSearching] = useState(false);

  async function load() {
    setLoading(true);
    setError(null);
    try {
      const [f, r] = await Promise.all([goalsApi.listFriends(), goalsApi.listRequests()]);
      setFriends(f);
      setRequests(r);
    } catch {
      setError('Could not load friends.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { void load(); }, []);

  async function search() {
    if (q.trim().length < 2) { setResults([]); return; }
    setSearching(true);
    try {
      setResults(await goalsApi.searchUsers(q.trim()));
    } finally {
      setSearching(false);
    }
  }

  async function sendRequest(userId: string) {
    await goalsApi.sendRequest(userId);
    await search();
    await load();
  }
  async function respond(id: string, accept: boolean) {
    if (accept) await goalsApi.acceptRequest(id);
    else await goalsApi.declineRequest(id);
    await load();
  }
  async function remove(userId: string) {
    await goalsApi.removeFriend(userId);
    await load();
  }

  const incoming = requests.filter((r) => r.direction === 'incoming');
  const outgoing = requests.filter((r) => r.direction === 'outgoing');

  return (
    <Stack spacing={2}>
      <Typography variant="h5">Friends</Typography>
      {error && <Alert severity="error">{error}</Alert>}

      <Stack direction="row" spacing={1}>
        <TextField
          fullWidth size="small" label="Find people by name or email" value={q}
          onChange={(e) => setQ(e.target.value)}
          onKeyDown={(e) => { if (e.key === 'Enter') void search(); }}
        />
        <Button variant="contained" onClick={() => void search()}>Search</Button>
      </Stack>
      {searching && <CircularProgress size={20} />}
      {results.map((u) => (
        <Card key={u.userId} variant="outlined">
          <CardContent sx={{ py: 1.5 }}>
            <Stack direction="row" justifyContent="space-between" alignItems="center">
              <Typography>{u.displayName ?? u.email}</Typography>
              {u.relationshipStatus === 'none' && (
                <Button size="small" onClick={() => void sendRequest(u.userId)}>Add friend</Button>
              )}
              {u.relationshipStatus === 'friends' && <Chip size="small" color="success" label="Friends" />}
              {u.relationshipStatus === 'request_sent' && <Chip size="small" label="Requested" />}
              {u.relationshipStatus === 'request_received' && (
                <Chip size="small" color="primary" label="Wants to connect" />
              )}
            </Stack>
          </CardContent>
        </Card>
      ))}

      {incoming.length > 0 && (
        <>
          <Divider textAlign="left"><Typography variant="overline">Requests</Typography></Divider>
          {incoming.map((r) => (
            <Card key={r.id} variant="outlined">
              <CardContent sx={{ py: 1.5 }}>
                <Stack direction="row" justifyContent="space-between" alignItems="center">
                  <Typography>{r.displayName ?? r.email}</Typography>
                  <Stack direction="row" spacing={1}>
                    <Button size="small" variant="contained" onClick={() => void respond(r.id, true)}>Accept</Button>
                    <Button size="small" onClick={() => void respond(r.id, false)}>Decline</Button>
                  </Stack>
                </Stack>
              </CardContent>
            </Card>
          ))}
        </>
      )}

      <Divider textAlign="left"><Typography variant="overline">Your friends</Typography></Divider>
      {loading ? <CircularProgress /> : friends.length === 0 ? (
        <Typography color="text.secondary">No friends yet. Search above to connect.</Typography>
      ) : (
        friends.map((f) => (
          <Card key={f.userId} variant="outlined">
            <CardContent sx={{ py: 1.5 }}>
              <Stack direction="row" justifyContent="space-between" alignItems="center">
                <Typography>{f.displayName ?? f.email}</Typography>
                <Button size="small" color="error" onClick={() => void remove(f.userId)}>Remove</Button>
              </Stack>
            </CardContent>
          </Card>
        ))
      )}

      {outgoing.length > 0 && (
        <Typography variant="caption" color="text.secondary">
          {outgoing.length} pending sent request{outgoing.length > 1 ? 's' : ''}.
        </Typography>
      )}
    </Stack>
  );
}
