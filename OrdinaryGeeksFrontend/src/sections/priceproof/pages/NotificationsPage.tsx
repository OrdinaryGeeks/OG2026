import { useEffect, useState } from 'react';
import { ppApi, type NotificationEvent } from '../api';

export function NotificationsPage() {
  const [events, setEvents] = useState<NotificationEvent[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    ppApi.listNotifications().then(setEvents).catch((e) => setError(e?.message ?? 'Load failed'));
  }, []);

  return (
    <div>
      <h2>Notifications</h2>
      {error && <p className="pp-error">{error}</p>}
      {events.length === 0 && <p className="pp-muted">No notifications.</p>}
      {events.map((ev) => (
        <div key={ev.id} className="pp-card">
          <strong>{ev.kind}</strong> — {ev.itemName}
          <p>{ev.body}</p>
          <small className="pp-muted">{new Date(ev.createdAt).toLocaleString()}</small>
        </div>
      ))}
    </div>
  );
}
