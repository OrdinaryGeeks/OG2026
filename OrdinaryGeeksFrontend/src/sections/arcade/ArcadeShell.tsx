import { useEffect, useState, type ReactNode } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { useAuthStore as useArcadeStore } from '@arcade/auth/store';
import { Shell } from '@arcade/components/Shell';
import '@arcade/styles/global.css';
import { GamesListPage } from '@arcade/pages/GamesListPage';
import { GameDetailPage } from '@arcade/pages/GameDetailPage';
import { NewGamePage } from '@arcade/pages/NewGamePage';
import { DataFileListPage } from '@arcade/pages/DataFileListPage';
import { DataFileEditPage } from '@arcade/pages/DataFileEditPage';
import { AdminPlayersPage } from '@arcade/pages/AdminPlayersPage';
import { AdminAuditPage } from '@arcade/pages/AdminAuditPage';
import { PartiesPage } from '@arcade/pages/PartiesPage';
import { FriendsPage } from '@arcade/pages/FriendsPage';
import { LeaderboardsPage } from '@arcade/pages/LeaderboardsPage';
import { GuildsPage } from '@arcade/pages/GuildsPage';
import { GuildDetailPage } from '@arcade/pages/GuildDetailPage';
import { RoomsPage } from '@arcade/pages/RoomsPage';
import { MatchmakingPage } from '@arcade/pages/MatchmakingPage';
import { CampaignsPage } from '@arcade/pages/CampaignsPage';
import { QuestsPage } from '@arcade/pages/QuestsPage';

function AdminOnly({ children }: { children: ReactNode }) {
  const user = useArcadeStore((s) => s.user);
  if (!user?.isAdmin) {
    return <Navigate to="/arcade/games" replace />;
  }
  return <>{children}</>;
}

export function ArcadeShell() {
  const status = useArcadeStore((s) => s.status);
  const refreshMe = useArcadeStore((s) => s.refreshMe);
  const [queryClient] = useState(() => new QueryClient());

  useEffect(() => {
    if (status === 'loading') {
      void refreshMe();
    }
  }, [status, refreshMe]);

  if (status === 'loading') {
    return <div style={{ padding: 32 }}>Loading ArcadeForge…</div>;
  }

  return (
    <QueryClientProvider client={queryClient}>
      <div className="arcade-shell">
        <Routes>
          <Route element={<Shell />}>
            <Route index element={<Navigate to="games" replace />} />
            <Route path="games" element={<GamesListPage />} />
            <Route path="games/new" element={<AdminOnly><NewGamePage /></AdminOnly>} />
            <Route path="games/:gameSlug" element={<GameDetailPage />} />
            <Route path="games/:gameSlug/datafiles/:kind" element={<DataFileListPage />} />
            <Route path="games/:gameSlug/datafiles/:kind/new" element={<DataFileEditPage mode="create" />} />
            <Route path="games/:gameSlug/datafiles/:kind/:envelopeId" element={<DataFileEditPage mode="edit" />} />
            <Route path="friends" element={<FriendsPage />} />
            <Route path="parties" element={<PartiesPage />} />
            <Route path="leaderboards" element={<LeaderboardsPage />} />
            <Route path="guilds" element={<GuildsPage />} />
            <Route path="guilds/:id" element={<GuildDetailPage />} />
            <Route path="rooms" element={<RoomsPage />} />
            <Route path="matchmaking" element={<MatchmakingPage />} />
            <Route path="campaigns" element={<CampaignsPage />} />
            <Route path="quests" element={<QuestsPage />} />
            <Route path="admin/players" element={<AdminOnly><AdminPlayersPage /></AdminOnly>} />
            <Route path="admin/audit" element={<AdminOnly><AdminAuditPage /></AdminOnly>} />
            <Route path="*" element={<Navigate to="games" replace />} />
          </Route>
        </Routes>
      </div>
    </QueryClientProvider>
  );
}
