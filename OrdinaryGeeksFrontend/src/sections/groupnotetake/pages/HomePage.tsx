import { Box, Card, CardActionArea, CardContent, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { GroupPicker } from '../components/GroupPicker';

const tiles = [
  { to: '/groupnotetake/notes',       title: 'Notes',              blurb: 'Share class notes with the group.' },
  { to: '/groupnotetake/questions',   title: 'Questions',          blurb: 'Ask the group anything.' },
  { to: '/groupnotetake/quiz-alerts', title: 'Quiz Alerts',        blurb: 'Heads-ups for surprise quizzes.' },
  { to: '/groupnotetake/assignments', title: 'Assignment Updates', blurb: 'Due-date / scope changes.' },
  { to: '/groupnotetake/groups',      title: 'Groups',             blurb: 'Create, join, or leave groups.' },
];

export function HomePage() {
  return (
    <Box>
      <Typography variant="h5" sx={{ mb: 1 }}>GroupNoteTake</Typography>
      <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
        Share notes, ask questions, warn each other about pop quizzes, and
        keep everyone in sync on assignment changes.
      </Typography>
      <GroupPicker />
      <Box
        sx={{
          mt: 1,
          display: 'grid',
          gap: 2,
          gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', md: 'repeat(3, 1fr)' },
        }}
      >
        {tiles.map((t) => (
          <Card key={t.to} variant="outlined">
            <CardActionArea component={RouterLink} to={t.to}>
              <CardContent>
                <Typography variant="h6">{t.title}</Typography>
                <Typography variant="body2" color="text.secondary">{t.blurb}</Typography>
              </CardContent>
            </CardActionArea>
          </Card>
        ))}
      </Box>
    </Box>
  );
}
