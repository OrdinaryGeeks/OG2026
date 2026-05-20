import { type ReactNode } from 'react';
import { Navigate } from 'react-router-dom';
import { useAuthStore } from '../auth/authStore';

interface Props {
  children: ReactNode;
  role?: string;
}

export function ProtectedRoute({ children, role }: Props) {
  const { status, user } = useAuthStore();
  if (status === 'loading' || status === 'idle') {
    return <div>Loading…</div>;
  }
  if (status !== 'authenticated' || !user) {
    return <Navigate to="/login" replace />;
  }
  if (role && !user.roles.includes(role)) {
    return <div>Forbidden — role <code>{role}</code> required.</div>;
  }
  return <>{children}</>;
}
