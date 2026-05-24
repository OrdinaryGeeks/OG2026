import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Alert, Box, Button, Chip, CircularProgress, IconButton, List, ListItem, ListItemButton,
  ListItemIcon, ListItemText, Stack, Typography,
} from '@mui/material';
import RefreshIcon from '@mui/icons-material/Refresh';
import LockIcon from '@mui/icons-material/Lock';
import LockOpenIcon from '@mui/icons-material/LockOpen';
import DescriptionIcon from '@mui/icons-material/Description';
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf';
import ImageIcon from '@mui/icons-material/Image';
import AddIcon from '@mui/icons-material/Add';
import SettingsIcon from '@mui/icons-material/Settings';
import { importantDocsApi, type DocumentSummary } from '../api';

export function DocumentsListPage() {
  const [docs, setDocs] = useState<DocumentSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const refresh = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setDocs(await importantDocsApi.list());
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { refresh(); }, [refresh]);

  return (
    <Box>
      <Stack direction="row" alignItems="center" justifyContent="space-between" mb={2}>
        <Typography variant="h5">Documents</Typography>
        <Stack direction="row" spacing={1}>
          <IconButton onClick={refresh} title="Refresh"><RefreshIcon /></IconButton>
          <IconButton component={Link} to="settings" title="Settings"><SettingsIcon /></IconButton>
          <Button component={Link} to="upload" variant="contained" startIcon={<AddIcon />}>Add</Button>
        </Stack>
      </Stack>

      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

      {loading ? (
        <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>
      ) : docs.length === 0 ? (
        <Box textAlign="center" py={6}>
          <DescriptionIcon sx={{ fontSize: 64, color: 'text.disabled' }} />
          <Typography variant="h6" mt={1}>No documents yet</Typography>
          <Typography variant="body2" color="text.secondary">
            Scan a receipt or upload a contract — they'll show up here.
          </Typography>
        </Box>
      ) : (
        <List disablePadding>
          {docs.map((d) => <DocTile key={d.id} doc={d} />)}
        </List>
      )}
    </Box>
  );
}

function DocTile({ doc }: { doc: DocumentSummary }) {
  const created = new Date(doc.createdAt);
  const Icon = doc.contentType.startsWith('image/')
    ? ImageIcon
    : doc.contentType === 'application/pdf'
      ? PictureAsPdfIcon
      : DescriptionIcon;
  return (
    <ListItem
      disablePadding
      secondaryAction={
        <Chip
          icon={doc.hasPassword ? <LockIcon /> : <LockOpenIcon />}
          label={doc.hasPassword ? 'Protected' : 'Open'}
          color={doc.hasPassword ? 'warning' : 'default'}
          size="small"
          variant={doc.hasPassword ? 'filled' : 'outlined'}
        />
      }
      divider
    >
      <ListItemButton component={Link} to={`${doc.id}`}>
        <ListItemIcon><Icon /></ListItemIcon>
        <ListItemText
          primary={doc.description}
          secondary={`${created.toLocaleString()} · ${formatSize(doc.sizeBytes)}`}
          primaryTypographyProps={{ noWrap: true }}
        />
      </ListItemButton>
    </ListItem>
  );
}

function formatSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / 1024 / 1024).toFixed(1)} MB`;
}
