import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { Box, Button, Card, CardContent, CircularProgress, Stack, Typography } from '@mui/material';
import { atApi, type Vendor } from '../api';

export function VendorProfilePage() {
  const { handle } = useParams<{ handle: string }>();
  const [vendor, setVendor] = useState<Vendor | null>(null);

  useEffect(() => {
    if (handle) atApi.getVendor(handle).then(setVendor).catch(() => setVendor(null));
  }, [handle]);

  if (!vendor) return <CircularProgress />;

  return (
    <Box>
      <Typography variant="h4">{vendor.name}</Typography>
      <Typography color="text.secondary">{vendor.craft} · {vendor.location}</Typography>
      <Typography mt={2}>{vendor.bio}</Typography>

      <Button variant="contained" component={Link} to="book" sx={{ mt: 3 }}>Book a service</Button>

      <Typography variant="h5" mt={4}>Services</Typography>
      <Stack spacing={2} mt={2}>
        {vendor.services.map((s) => (
          <Card key={s.id}>
            <CardContent>
              <Typography variant="h6">{s.name}</Typography>
              <Typography color="text.secondary">{s.durationMinutes} min · ${(s.priceCents / 100).toFixed(2)}</Typography>
            </CardContent>
          </Card>
        ))}
      </Stack>
    </Box>
  );
}
