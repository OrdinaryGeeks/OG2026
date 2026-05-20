import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Box, Card, CardContent, CircularProgress, Stack, TextField, Typography } from '@mui/material';
import { atApi, type Vendor } from '../api';

export function VendorDirectoryPage() {
  const [vendors, setVendors] = useState<Vendor[]>([]);
  const [craft, setCraft] = useState('');
  const [busy, setBusy] = useState(true);

  useEffect(() => {
    setBusy(true);
    atApi.listVendors(craft || undefined).then(setVendors).finally(() => setBusy(false));
  }, [craft]);

  return (
    <Box>
      <Typography variant="h4" gutterBottom>Vendors</Typography>
      <TextField label="Filter by craft" value={craft} onChange={(e) => setCraft(e.target.value)} fullWidth sx={{ mb: 3 }} />
      {busy ? <CircularProgress /> : (
        <Stack spacing={2}>
          {vendors.map((v) => (
            <Card key={v.id} component={Link} to={v.handle} style={{ textDecoration: 'none' }}>
              <CardContent>
                <Typography variant="h6">{v.name}</Typography>
                <Typography color="text.secondary">{v.craft} · {v.location}</Typography>
                <Typography variant="body2" mt={1}>{v.bio}</Typography>
              </CardContent>
            </Card>
          ))}
        </Stack>
      )}
    </Box>
  );
}
