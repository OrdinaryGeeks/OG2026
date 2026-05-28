import { useEffect, useRef, useState } from 'react';
import {
  Alert,
  Avatar,
  Box,
  Button,
  Chip,
  Stack,
  TextField,
  Typography,
} from '@mui/material';
import { PlayerProfile, vcApi } from '../api';

export function VcProfilePage() {
  const [profile, setProfile] = useState<PlayerProfile | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const fileRef = useRef<HTMLInputElement>(null);

  const reload = async () => {
    try {
      setProfile(await vcApi.getMe());
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed.');
    }
  };

  useEffect(() => {
    reload();
  }, []);

  const save = async () => {
    if (!profile) return;
    setBusy(true);
    try {
      const updated = await vcApi.updateMe({
        displayName: profile.displayName,
        bio: profile.bio ?? null,
        homeLatitude: profile.homeLatitude ?? null,
        homeLongitude: profile.homeLongitude ?? null,
      });
      setProfile(updated);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed.');
    } finally {
      setBusy(false);
    }
  };

  // Avatar upload uses the same three-step R2 pattern as the rest of OG:
  // 1) ask the API for a presigned URL; 2) PUT bytes directly to R2;
  // 3) PUT the returned object key on the profile so future reads resolve
  // through the AvatarUrlResolver.
  const onPickFile = async (file: File) => {
    setBusy(true);
    setError(null);
    try {
      const ext = file.name.includes('.') ? file.name.slice(file.name.lastIndexOf('.') + 1) : undefined;
      const presign = await vcApi.requestAvatarUploadUrl(file.type, ext);
      const res = await fetch(presign.uploadUrl, {
        method: presign.uploadMethod || 'PUT',
        headers: { 'Content-Type': file.type },
        body: file,
      });
      if (!res.ok) throw new Error(`R2 upload failed: ${res.status}`);
      const updated = await vcApi.setAvatar(presign.objectKey);
      setProfile(updated);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Upload failed.');
    } finally {
      setBusy(false);
    }
  };

  if (!profile) return <Typography>Loading…</Typography>;

  return (
    <Box maxWidth={600}>
      <Typography variant="h5" mb={2}>
        Profile
      </Typography>
      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {error}
        </Alert>
      )}
      <Stack direction="row" spacing={3} alignItems="center" mb={3}>
        <Avatar src={profile.avatarUrl ?? undefined} sx={{ width: 96, height: 96 }}>
          {profile.displayName.charAt(0)}
        </Avatar>
        <Stack>
          <Typography variant="h6">{profile.displayName}</Typography>
          <Stack direction="row" spacing={1} mt={0.5} flexWrap="wrap">
            <Chip size="small" label={`Reliability ${profile.avgReliability.toFixed(1)}/5`} />
            <Chip size="small" label={`Fun ${profile.avgFun.toFixed(1)}/5`} />
            <Chip size="small" label={`${profile.ratingCount} ratings`} />
            <Chip size="small" label={`${profile.eventsHosted} hosted`} />
            <Chip size="small" label={`${profile.eventsAttended} attended`} />
          </Stack>
        </Stack>
      </Stack>

      <Stack spacing={2} mb={3}>
        <Button variant="outlined" onClick={() => fileRef.current?.click()} disabled={busy}>
          {busy ? 'Working…' : 'Change avatar'}
        </Button>
        <input
          ref={fileRef}
          type="file"
          accept="image/*"
          hidden
          onChange={(e) => {
            const f = e.target.files?.[0];
            if (f) onPickFile(f);
            e.target.value = '';
          }}
        />
        <TextField label="Display name" value={profile.displayName} onChange={(e) => setProfile({ ...profile, displayName: e.target.value })} />
        <TextField label="Bio" value={profile.bio ?? ''} onChange={(e) => setProfile({ ...profile, bio: e.target.value })} multiline minRows={3} />
        <Stack direction="row" spacing={2}>
          <TextField
            label="Home latitude"
            value={profile.homeLatitude ?? ''}
            onChange={(e) => setProfile({ ...profile, homeLatitude: e.target.value ? Number(e.target.value) : null })}
            type="number"
          />
          <TextField
            label="Home longitude"
            value={profile.homeLongitude ?? ''}
            onChange={(e) => setProfile({ ...profile, homeLongitude: e.target.value ? Number(e.target.value) : null })}
            type="number"
          />
        </Stack>
        <Button variant="contained" disabled={busy} onClick={save}>
          {busy ? 'Saving…' : 'Save'}
        </Button>
      </Stack>
    </Box>
  );
}
