import { Outlet } from 'react-router-dom';
import { NavBar } from './NavBar';

export function Shell() {
  return (
    <>
      <NavBar />
      <main className="og-shell-main">


        <Outlet />
      </main>
    </>
  );
}
