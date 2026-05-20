import {
  Alert, Avatar, Box, Button, Card, CardContent, Chip,
  CircularProgress, Dialog, DialogActions, DialogContent, DialogTitle,
  Divider, IconButton, MenuItem, Stack, Tab, Tabs, TextField, Tooltip,
  Typography,
} from '@mui/material';
import {
  ArrowBack, Cancel, Check, Delete, Favorite, FavoriteBorder,
  Flag, Send,
} from '@mui/icons-material';
import {
  HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel,
} from '@microsoft/signalr';
import { useEffect, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useAuthStore } from '../../../auth/authStore';
import { api, errorMessage } from '../api/client';
import type {
  EatingTag, GroupChatMessage, GroupComment, GroupDetail,
  GroupJoinRequestDto, GroupMember, GroupPost, Mood,
} from '../types';

const MOOD_LABEL: Record<Mood, string> = {
  great: 'Great',
  good: 'Good',
  ok: 'OK',
  low: 'Low',
  struggling: 'Struggling',
};

const EATING_LABEL: Record<EatingTag, string> = {
  'on-plan': 'On plan',
  'off-plan': 'Off plan',
  binged: 'Binged',
  fasting: 'Fasting',
  'macros-hit': 'Hit macros',
};

export function GroupDetailPage() {
  const { id = '' } = useParams<{ id: string }>();
  const nav = useNavigate();
  const [group, setGroup] = useState<GroupDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [tab, setTab] = useState<'feed' | 'chat' | 'members'>('feed');

  async function refresh() {
    setError(null);
    try {
      const g = await api.getGroup(id);
      setGroup(g);
    } catch (e) {
      setError(errorMessage(e));
    }
  }

  useEffect(() => {
    let alive = true;
    setLoading(true);
    api.getGroup(id)
      .then(g => { if (alive) setGroup(g); })
      .catch(e => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, [id]);

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;
  }
  if (error || !group) {
    return <Alert severity="error">{error ?? 'Group not found.'}</Alert>;
  }

  const isMember = !!group.myRole;
  const isOwner = group.myRole === 'owner';

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav('/tlife/groups')}><ArrowBack /></IconButton>
        <Box flexGrow={1}>
          <Typography variant="h5" fontWeight={700}>{group.name}</Typography>
          <Stack direction="row" spacing={1} alignItems="center">
            <Chip size="small" label={group.privacy} />
            {group.focus && <Chip size="small" label={group.focus} variant="outlined" />}
            <Typography variant="body2" color="text.secondary">
              {group.memberCount} member{group.memberCount === 1 ? '' : 's'}
            </Typography>
            {isOwner && (group.pendingRequestCount ?? 0) > 0 && (
              <Chip size="small" color="warning"
                label={`${group.pendingRequestCount} pending`} />
            )}
          </Stack>
        </Box>
        <GroupActions group={group} onChanged={refresh} />
      </Stack>

      {group.description && (
        <Typography variant="body2" color="text.secondary">{group.description}</Typography>
      )}

      {!isMember && (
        <Alert severity="info" action={
          <JoinButton group={group} onJoined={refresh} />
        }>
          Join this group to read the feed and chat.
        </Alert>
      )}

      {isMember && (
        <>
          <Tabs value={tab} onChange={(_, v) => setTab(v)}>
            <Tab value="feed" label="Feed" />
            <Tab value="chat" label="Chat" />
            <Tab value="members" label={`Members (${group.memberCount})`} />
          </Tabs>
          <Divider />
          {tab === 'feed' && <FeedTab groupId={id} />}
          {tab === 'chat' && <ChatTab groupId={id} />}
          {tab === 'members' && <MembersTab group={group} onChanged={refresh} />}
        </>
      )}
    </Stack>
  );
}

// ── Header actions ──────────────────────────────────────────────────────────

function JoinButton({ group, onJoined }: { group: GroupDetail; onJoined: () => void }) {
  const [busy, setBusy] = useState(false);
  const [requested, setRequested] = useState(false);
  async function go() {
    setBusy(true);
    try {
      const r = await api.joinGroup(group.id);
      if ('status' in r) setRequested(true);
      else onJoined();
    } catch {
      // surfaced upstream via refresh
    } finally {
      setBusy(false);
    }
  }
  if (requested) return <Chip size="small" label="Request sent" color="info" />;
  return <Button onClick={go} disabled={busy} variant="contained" size="small">
    {group.privacy === 'request' ? 'Request to join' : 'Join'}
  </Button>;
}

function GroupActions({ group, onChanged }: { group: GroupDetail; onChanged: () => void }) {
  const [busy, setBusy] = useState(false);
  async function leave() {
    if (!confirm('Leave this group?')) return;
    setBusy(true);
    try { await api.leaveGroup(group.id); onChanged(); } finally { setBusy(false); }
  }
  if (group.myRole === 'owner') {
    return <Tooltip title="You own this group">
      <Chip size="small" label="Owner" color="primary" />
    </Tooltip>;
  }
  if (group.myRole) {
    return <Button size="small" onClick={leave} disabled={busy}>Leave</Button>;
  }
  return null;
}

// ── Feed tab ────────────────────────────────────────────────────────────────

function FeedTab({ groupId }: { groupId: string }) {
  const [posts, setPosts] = useState<GroupPost[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  async function refresh() {
    setError(null);
    try { setPosts(await api.listPosts(groupId)); }
    catch (e) { setError(errorMessage(e)); }
  }

  useEffect(() => { setLoading(true); refresh().finally(() => setLoading(false)); }, [groupId]);

  return (
    <Stack spacing={2} mt={1}>
      <PostComposer groupId={groupId} onPosted={refresh} />
      {error && <Alert severity="error">{error}</Alert>}
      {loading ? (
        <Box display="flex" justifyContent="center" py={4}><CircularProgress /></Box>
      ) : posts.length === 0 ? (
        <Typography color="text.secondary" textAlign="center" py={4}>
          No posts yet — be the first to share an update.
        </Typography>
      ) : posts.map(p => (
        <PostCard key={p.id} post={p} groupId={groupId} onChanged={refresh} />
      ))}
    </Stack>
  );
}

function PostComposer({ groupId, onPosted }: { groupId: string; onPosted: () => void }) {
  const [body, setBody] = useState('');
  const [weight, setWeight] = useState('');
  const [mood, setMood] = useState<Mood | ''>('');
  const [eating, setEating] = useState<EatingTag | ''>('');
  const [busy, setBusy] = useState(false);

  async function post() {
    if (!body.trim()) return;
    setBusy(true);
    try {
      await api.createPost(groupId, {
        body: body.trim(),
        weightLbs: weight ? Number(weight) : null,
        mood: mood || null,
        eatingTag: eating || null,
      });
      setBody(''); setWeight(''); setMood(''); setEating('');
      onPosted();
    } finally { setBusy(false); }
  }

  return (
    <Card variant="outlined">
      <CardContent>
        <TextField
          fullWidth multiline minRows={2}
          placeholder="Share an update — how's your eating, mood, or progress?"
          value={body}
          onChange={e => setBody(e.target.value)}
          inputProps={{ maxLength: 4000 }} />
        <Stack direction="row" spacing={1} mt={2} alignItems="center" flexWrap="wrap">
          <TextField
            label="Weight (lb)" size="small" type="number"
            value={weight} onChange={e => setWeight(e.target.value)}
            sx={{ width: 140 }} />
          <TextField
            label="Mood" select size="small"
            value={mood} onChange={e => setMood(e.target.value as Mood | '')}
            sx={{ width: 160 }}>
            <MenuItem value="">—</MenuItem>
            {Object.entries(MOOD_LABEL).map(([k, v]) =>
              <MenuItem key={k} value={k}>{v}</MenuItem>)}
          </TextField>
          <TextField
            label="Eating" select size="small"
            value={eating} onChange={e => setEating(e.target.value as EatingTag | '')}
            sx={{ width: 160 }}>
            <MenuItem value="">—</MenuItem>
            {Object.entries(EATING_LABEL).map(([k, v]) =>
              <MenuItem key={k} value={k}>{v}</MenuItem>)}
          </TextField>
          <Box flexGrow={1} />
          <Button variant="contained" onClick={post} disabled={busy || !body.trim()}>
            Post
          </Button>
        </Stack>
      </CardContent>
    </Card>
  );
}

function PostCard({ post, groupId, onChanged }:
  { post: GroupPost; groupId: string; onChanged: () => void }) {
  const userId = useAuthStore(s => s.user?.id);
  const [comments, setComments] = useState<GroupComment[] | null>(null);
  const [showComments, setShowComments] = useState(false);
  const [commentBody, setCommentBody] = useState('');
  const [cheered, setCheered] = useState(post.mineCheered);
  const [cheerCount, setCheerCount] = useState(post.cheerCount);
  const [reportOpen, setReportOpen] = useState(false);

  async function loadComments() {
    setComments(await api.listComments(groupId, post.id));
  }

  async function toggleComments() {
    if (!showComments && comments === null) await loadComments();
    setShowComments(v => !v);
  }

  async function addComment() {
    if (!commentBody.trim()) return;
    const c = await api.addComment(groupId, post.id, commentBody.trim());
    setComments(cs => [...(cs ?? []), c]);
    setCommentBody('');
  }

  async function toggleCheer() {
    // Optimistic: keep UX snappy even if the round-trip is slow.
    setCheered(v => !v);
    setCheerCount(c => c + (cheered ? -1 : 1));
    try {
      if (cheered) await api.uncheerPost(groupId, post.id);
      else await api.cheerPost(groupId, post.id);
    } catch {
      setCheered(v => !v);
      setCheerCount(c => c + (cheered ? 1 : -1));
    }
  }

  async function remove() {
    if (!confirm('Delete this post?')) return;
    await api.deletePost(groupId, post.id);
    onChanged();
  }

  return (
    <Card variant="outlined">
      <CardContent>
        <Stack direction="row" spacing={1} alignItems="center" mb={1}>
          <Avatar sx={{ width: 32, height: 32 }}>
            {(post.authorDisplayName ?? '?').charAt(0).toUpperCase()}
          </Avatar>
          <Box flexGrow={1}>
            <Typography variant="subtitle2">
              {post.authorDisplayName ?? 'Member'}
            </Typography>
            <Typography variant="caption" color="text.secondary">
              {new Date(post.createdAt).toLocaleString()}
            </Typography>
          </Box>
          {post.authorId === userId && (
            <IconButton size="small" onClick={remove}><Delete fontSize="small" /></IconButton>
          )}
          <IconButton size="small" onClick={() => setReportOpen(true)}>
            <Flag fontSize="small" />
          </IconButton>
        </Stack>

        <Typography variant="body1" sx={{ whiteSpace: 'pre-wrap' }}>{post.body}</Typography>

        <Stack direction="row" spacing={1} mt={1} flexWrap="wrap">
          {post.weightLbs != null && <Chip size="small" label={`${post.weightLbs} lb`} />}
          {post.mood && <Chip size="small" label={MOOD_LABEL[post.mood]} variant="outlined" />}
          {post.eatingTag && <Chip size="small" label={EATING_LABEL[post.eatingTag]} variant="outlined" />}
        </Stack>

        <Stack direction="row" spacing={1} mt={2} alignItems="center">
          <IconButton size="small" onClick={toggleCheer} color={cheered ? 'error' : 'default'}>
            {cheered ? <Favorite fontSize="small" /> : <FavoriteBorder fontSize="small" />}
          </IconButton>
          <Typography variant="caption">{cheerCount}</Typography>
          <Button size="small" onClick={toggleComments}>
            {showComments ? 'Hide' : 'Show'} {post.commentCount} comment{post.commentCount === 1 ? '' : 's'}
          </Button>
        </Stack>

        {showComments && (
          <Box mt={1} pl={2} borderLeft="2px solid" borderColor="divider">
            {comments === null
              ? <CircularProgress size={20} />
              : comments.map(c => (
                <Box key={c.id} my={1}>
                  <Typography variant="caption" color="text.secondary">
                    {c.authorDisplayName ?? 'Member'} · {new Date(c.createdAt).toLocaleString()}
                  </Typography>
                  <Typography variant="body2">{c.body}</Typography>
                </Box>
              ))}
            <Stack direction="row" spacing={1} mt={1}>
              <TextField
                size="small" fullWidth placeholder="Add a comment…"
                value={commentBody}
                onChange={e => setCommentBody(e.target.value)}
                onKeyDown={e => { if (e.key === 'Enter') addComment(); }} />
              <Button onClick={addComment} disabled={!commentBody.trim()}>Reply</Button>
            </Stack>
          </Box>
        )}
      </CardContent>

      <ReportDialog
        open={reportOpen}
        onClose={() => setReportOpen(false)}
        targetType="post"
        targetId={post.id}
        groupId={groupId} />
    </Card>
  );
}

// ── Chat tab ────────────────────────────────────────────────────────────────

function ChatTab({ groupId }: { groupId: string }) {
  const userId = useAuthStore(s => s.user?.id);
  const token = useAuthStore(s => s.token);
  const [messages, setMessages] = useState<GroupChatMessage[]>([]);
  const [body, setBody] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [connected, setConnected] = useState(false);
  const connRef = useRef<HubConnection | null>(null);
  const endRef = useRef<HTMLDivElement | null>(null);

  // Load history once.
  useEffect(() => {
    api.chatHistory(groupId).then(setMessages).catch(e => setError(errorMessage(e)));
  }, [groupId]);

  // Open SignalR connection for live updates.
  useEffect(() => {
    if (!token) return;
    const conn = new HubConnectionBuilder()
      .withUrl('/hubs/tlife/group-chat', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    conn.on('OnMessage', (m: GroupChatMessage) => {
      if (m.groupId !== groupId) return;
      setMessages(prev => prev.some(x => x.id === m.id) ? prev : [...prev, m]);
    });
    conn.on('OnMessageDeleted', ({ messageId }: { messageId: string }) => {
      setMessages(prev => prev.filter(m => m.id !== messageId));
    });

    conn.start()
      .then(() => conn.invoke('JoinGroup', groupId))
      .then(() => setConnected(true))
      .catch(e => setError(errorMessage(e)));

    connRef.current = conn;
    return () => {
      conn.stop().catch(() => {});
      connRef.current = null;
      setConnected(false);
    };
  }, [groupId, token]);

  // Auto-scroll on new messages.
  useEffect(() => { endRef.current?.scrollIntoView({ behavior: 'smooth' }); }, [messages]);

  async function send() {
    const text = body.trim();
    if (!text) return;
    setBody('');
    try {
      const conn = connRef.current;
      if (conn?.state === HubConnectionState.Connected) {
        await conn.invoke('SendMessage', groupId, text);
      } else {
        // Fallback: persist via REST so reconnects still see the message.
        const m = await api.sendChat(groupId, text);
        setMessages(prev => [...prev, m]);
      }
    } catch (e) {
      setError(errorMessage(e));
    }
  }

  return (
    <Stack spacing={1} mt={1}>
      {error && <Alert severity="error" onClose={() => setError(null)}>{error}</Alert>}
      <Box sx={{
        maxHeight: 480, minHeight: 320, overflowY: 'auto',
        p: 1.5, border: '1px solid', borderColor: 'divider', borderRadius: 1,
        bgcolor: 'background.default',
      }}>
        {messages.length === 0 ? (
          <Typography color="text.secondary" textAlign="center" py={6}>
            No messages yet — say hi.
          </Typography>
        ) : messages.map(m => (
          <Box key={m.id} my={0.5}
            sx={{ display: 'flex', justifyContent: m.authorId === userId ? 'flex-end' : 'flex-start' }}>
            <Box sx={{
              maxWidth: '75%',
              bgcolor: m.authorId === userId ? 'primary.main' : 'action.hover',
              color: m.authorId === userId ? 'primary.contrastText' : 'text.primary',
              p: 1, px: 1.5, borderRadius: 2,
            }}>
              {m.authorId !== userId && (
                <Typography variant="caption" sx={{ opacity: 0.7, display: 'block' }}>
                  {m.authorDisplayName ?? 'Member'}
                </Typography>
              )}
              <Typography variant="body2" sx={{ whiteSpace: 'pre-wrap' }}>{m.body}</Typography>
              <Typography variant="caption" sx={{ opacity: 0.6, fontSize: 10 }}>
                {new Date(m.sentAt).toLocaleTimeString()}
              </Typography>
            </Box>
          </Box>
        ))}
        <div ref={endRef} />
      </Box>
      <Stack direction="row" spacing={1}>
        <TextField fullWidth size="small" placeholder="Type a message…"
          value={body} onChange={e => setBody(e.target.value)}
          onKeyDown={e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); send(); } }} />
        <IconButton color="primary" onClick={send} disabled={!body.trim()}>
          <Send />
        </IconButton>
      </Stack>
      <Typography variant="caption" color="text.secondary">
        {connected ? 'Live' : 'Connecting…'}
      </Typography>
    </Stack>
  );
}

// ── Members tab ─────────────────────────────────────────────────────────────

function MembersTab({ group, onChanged }: { group: GroupDetail; onChanged: () => void }) {
  const [members, setMembers] = useState<GroupMember[]>([]);
  const [requests, setRequests] = useState<GroupJoinRequestDto[]>([]);
  const [loading, setLoading] = useState(true);

  async function refresh() {
    const m = await api.listGroupMembers(group.id);
    setMembers(m);
    if (group.myRole === 'owner') {
      const r = await api.listJoinRequests(group.id);
      setRequests(r);
    }
  }

  useEffect(() => { refresh().finally(() => setLoading(false)); }, [group.id]);

  async function remove(userId: string) {
    if (!confirm('Remove this member?')) return;
    await api.removeMember(group.id, userId);
    await refresh();
    onChanged();
  }

  async function decide(requestId: string, decision: 'approve' | 'deny') {
    await api.decideJoinRequest(group.id, requestId, decision);
    await refresh();
    onChanged();
  }

  if (loading) return <CircularProgress />;

  return (
    <Stack spacing={2} mt={1}>
      {group.myRole === 'owner' && requests.length > 0 && (
        <Card variant="outlined">
          <CardContent>
            <Typography variant="subtitle1" gutterBottom>
              Pending requests
            </Typography>
            {requests.map(r => (
              <Stack key={r.id} direction="row" alignItems="center" spacing={1} py={1}>
                <Avatar sx={{ width: 28, height: 28 }}>?</Avatar>
                <Box flexGrow={1}>
                  <Typography variant="body2">{r.userId}</Typography>
                  {r.message && <Typography variant="caption" color="text.secondary">{r.message}</Typography>}
                </Box>
                <IconButton size="small" color="success"
                  onClick={() => decide(r.id, 'approve')}><Check /></IconButton>
                <IconButton size="small" color="error"
                  onClick={() => decide(r.id, 'deny')}><Cancel /></IconButton>
              </Stack>
            ))}
          </CardContent>
        </Card>
      )}

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" gutterBottom>Members</Typography>
          {members.map(m => (
            <Stack key={m.userId} direction="row" alignItems="center" spacing={1} py={1}>
              <Avatar sx={{ width: 28, height: 28 }}>
                {(m.displayName ?? '?').charAt(0).toUpperCase()}
              </Avatar>
              <Box flexGrow={1}>
                <Typography variant="body2">{m.displayName ?? m.userId}</Typography>
                <Typography variant="caption" color="text.secondary">
                  {m.role} · joined {new Date(m.joinedAt).toLocaleDateString()}
                </Typography>
              </Box>
              {group.myRole === 'owner' && m.role !== 'owner' && (
                <IconButton size="small" onClick={() => remove(m.userId)}>
                  <Delete fontSize="small" />
                </IconButton>
              )}
            </Stack>
          ))}
        </CardContent>
      </Card>
    </Stack>
  );
}

// ── Report dialog ───────────────────────────────────────────────────────────

function ReportDialog(props: {
  open: boolean; onClose: () => void;
  targetType: 'post' | 'comment' | 'chat' | 'user';
  targetId?: string;
  targetUserId?: string;
  groupId: string;
}) {
  const [reason, setReason] = useState('harassment');
  const [notes, setNotes] = useState('');
  const [busy, setBusy] = useState(false);
  async function submit() {
    setBusy(true);
    try {
      await api.reportInGroup(props.groupId, {
        targetType: props.targetType,
        targetId: props.targetId,
        targetUserId: props.targetUserId,
        reason, notes,
      });
      props.onClose();
    } finally { setBusy(false); }
  }
  return (
    <Dialog open={props.open} onClose={props.onClose} maxWidth="xs" fullWidth>
      <DialogTitle>Report this content</DialogTitle>
      <DialogContent>
        <Stack spacing={2} mt={1}>
          <TextField select label="Reason" value={reason}
            onChange={e => setReason(e.target.value)}>
            <MenuItem value="harassment">Harassment / bullying</MenuItem>
            <MenuItem value="spam">Spam</MenuItem>
            <MenuItem value="self-harm">Self-harm or disordered eating content</MenuItem>
            <MenuItem value="hate">Hateful content</MenuItem>
            <MenuItem value="other">Other</MenuItem>
          </TextField>
          <TextField label="Notes (optional)" multiline minRows={2}
            value={notes} onChange={e => setNotes(e.target.value)} />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>Cancel</Button>
        <Button onClick={submit} variant="contained" disabled={busy}>Submit</Button>
      </DialogActions>
    </Dialog>
  );
}
