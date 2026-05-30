import { NavLink, Outlet, useParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { useAuthStore } from '@arcade/auth/store';
import { gamesApi, schemasApi } from '@arcade/api/endpoints';

export function Shell() {
  const user = useAuthStore((s) => s.user);
  const logout = useAuthStore((s) => s.logout);
  const { gameSlug } = useParams<{ gameSlug?: string }>();

  const games = useQuery({
    queryKey: ['games'],
    queryFn: () => gamesApi.list(),
    staleTime: 60_000,
  });

  const kinds = useQuery({
    queryKey: ['kinds'],
    queryFn: () => schemasApi.kinds(),
    staleTime: Infinity,
  });

  const isAdmin = user?.isAdmin === true;

  return (
    <div className="app-shell">
      <header className="app-header">
        <div className="title" style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <img
            src="/images/OrdinaryGeeksArcade.png"
            alt="OrdinaryGeeks Arcade"
            style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
          />
          <span>ArcadeForge</span>
        </div>
        {isAdmin && <span className="muted">Admin</span>}
        <div className="spacer" />
        {user && <span className="muted">{user.displayName}</span>}
        {user && <button onClick={() => void logout()}>Sign out</button>}
      </header>
      <div className="app-body">
        <aside className="app-sidebar">
          <div className="sidebar-section">
            <h4>Games</h4>
            <NavLink to="/arcade/games" end className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
              All games
            </NavLink>
            {games.data?.map((g) => (
              <NavLink
                key={g.slug}
                to={`/arcade/games/${g.slug}`}
                className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}
              >
                {g.displayName}
              </NavLink>
            ))}
          </div>

          {gameSlug && (
            <div className="sidebar-section">
              <h4>Data files</h4>
              {kinds.data?.map((k) => (
                <NavLink
                  key={k.kind}
                  to={`/arcade/games/${gameSlug}/datafiles/${k.kind}`}
                  className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}
                >
                  {k.kind}
                </NavLink>
              ))}
            </div>
          )}

          <div className="sidebar-section">
            <h4>Social</h4>
            <NavLink to="/arcade/friends" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
              Friends
            </NavLink>
            <NavLink to="/arcade/parties" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
              Parties
            </NavLink>
            <NavLink to="/arcade/guilds" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
              Guilds
            </NavLink>
            <NavLink to="/arcade/leaderboards" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
              Leaderboards
            </NavLink>
          </div>

          <div className="sidebar-section">
            <h4>Play</h4>
            <NavLink to="/arcade/rooms" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
              Rooms
            </NavLink>
            <NavLink to="/arcade/matchmaking" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
              Matchmaking
            </NavLink>
            <NavLink to="/arcade/campaigns" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
              Campaigns
            </NavLink>
            <NavLink to="/arcade/quests" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
              Quests
            </NavLink>
          </div>

          {isAdmin && (
            <div className="sidebar-section admin-section">
              <h4>Admin</h4>
              <NavLink to="/arcade/admin/players" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
                Players
              </NavLink>
              <NavLink to="/arcade/admin/audit" className={({ isActive }) => 'sidebar-link' + (isActive ? ' active' : '')}>
                Audit log
              </NavLink>
            </div>
          )}
        </aside>
        <main className="app-content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
