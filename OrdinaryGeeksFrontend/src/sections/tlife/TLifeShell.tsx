import { Navigate, Route, Routes } from 'react-router-dom';
import { ThemeProvider, createTheme, CssBaseline, StyledEngineProvider, Box, CircularProgress } from '@mui/material';
import { AuthProvider, useAuth } from './contexts/AuthContext';
import { Layout } from './components/Layout';
import { DashboardPage } from './pages/DashboardPage';
import { FoodLibraryPage } from './pages/FoodLibraryPage';
import { GlobalFoodsPage } from './pages/GlobalFoodsPage';
import { WorkoutsPage } from './pages/WorkoutsPage';
import { MealsPage } from './pages/MealsPage';
import { MealPlansPage } from './pages/MealPlansPage';
import { MealPlanDetailPage } from './pages/MealPlanDetailPage';
import { GroceryListsPage } from './pages/GroceryListsPage';
import { GroceryListDetailPage } from './pages/GroceryListDetailPage';
import { GroupsPage } from './pages/GroupsPage';
import { GroupDetailPage } from './pages/GroupDetailPage';
import { SteeplePage } from './pages/SteeplePage';
import { SteepleTraditionPage } from './pages/SteepleTraditionPage';
import { SteepleTrackPage } from './pages/SteepleTrackPage';
import { SteepleLessonPage } from './pages/SteepleLessonPage';
import { MindPage } from './pages/MindPage';
import { WordSearchPage } from './pages/WordSearchPage';
import { WordScramblePage } from './pages/WordScramblePage';
import { BrainTeaserPage } from './pages/BrainTeaserPage';
import { CrosswordsPage } from './pages/CrosswordsPage';
import { CrosswordPlayPage } from './pages/CrosswordPlayPage';
import { AdminCrosswordsPage } from './pages/AdminCrosswordsPage';
import { AdminCrosswordBuilderPage } from './pages/AdminCrosswordBuilderPage';
import { BackupPage } from './pages/BackupPage';
import { ProgressPhotosPage } from './pages/ProgressPhotosPage';
import { DiaryPage } from './pages/DiaryPage';
import { AdminUsersPage } from './pages/AdminUsersPage';
import { AdminUserDetailPage } from './pages/AdminUserDetailPage';

const tlifeTheme = createTheme({
  palette: {
    primary: { main: '#00897B' },
    secondary: { main: '#FFA726' },
  },
  shape: { borderRadius: 10 },
});

function TLifeRoutes() {
  const { auth, loading, isAdmin } = useAuth();
  if (loading) {
    return (
      <Box display="flex" minHeight="50vh" alignItems="center" justifyContent="center">
        <CircularProgress />
      </Box>
    );
  }
  if (!auth) {
    return <Navigate to="/login" replace />;
  }
  return (
    <Layout>
      <Routes>
        <Route index element={<DashboardPage />} />
        <Route path="foods" element={<FoodLibraryPage />} />
        <Route path="global-foods" element={<GlobalFoodsPage />} />
        <Route path="workouts" element={<WorkoutsPage />} />
        <Route path="meals" element={<MealsPage />} />
        <Route path="meal-plans" element={<MealPlansPage />} />
        <Route path="meal-plans/:id" element={<MealPlanDetailPage />} />
        <Route path="grocery-lists" element={<GroceryListsPage />} />
        <Route path="grocery-lists/:id" element={<GroceryListDetailPage />} />
        <Route path="groups" element={<GroupsPage />} />
        <Route path="groups/:id" element={<GroupDetailPage />} />
        <Route path="steeple" element={<SteeplePage />} />
        <Route path="steeple/traditions/:slug" element={<SteepleTraditionPage />} />
        <Route path="steeple/tracks/:id" element={<SteepleTrackPage />} />
        <Route path="steeple/lessons/:id" element={<SteepleLessonPage />} />
        <Route path="mind" element={<MindPage />} />
        <Route path="mind/word-search/:wordListId" element={<WordSearchPage />} />
        <Route path="mind/word-scramble/:wordListId" element={<WordScramblePage />} />
        <Route path="mind/brain-teasers" element={<BrainTeaserPage />} />
        <Route path="mind/crosswords" element={<CrosswordsPage />} />
        <Route path="mind/crosswords/:id" element={<CrosswordPlayPage />} />
        <Route path="photos" element={<ProgressPhotosPage />} />
        <Route path="diary" element={<DiaryPage />} />
        <Route path="backup" element={<BackupPage />} />
        {isAdmin && <Route path="admin/users" element={<AdminUsersPage />} />}
        {isAdmin && <Route path="admin/users/:userId" element={<AdminUserDetailPage />} />}
        {isAdmin && <Route path="admin/crosswords" element={<AdminCrosswordsPage />} />}
        {isAdmin && <Route path="admin/crosswords/new" element={<AdminCrosswordBuilderPage />} />}
        <Route path="*" element={<Navigate to="" replace />} />
      </Routes>
    </Layout>
  );
}

export function TLifeShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={tlifeTheme}>
        <CssBaseline />
        <AuthProvider>
          <TLifeRoutes />
        </AuthProvider>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
