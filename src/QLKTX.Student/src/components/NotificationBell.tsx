import { useEffect, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { HubConnectionBuilder } from '@microsoft/signalr';
import { tokenStore } from '../api/client';
import { getNotifications, getUnreadCount, markAllRead, markRead } from '../api/notifications';

function formatTime(value: string): string {
  return new Date(value).toLocaleString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function NotificationBell() {
  const queryClient = useQueryClient();
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);

  const { data: unread = 0 } = useQuery({
    queryKey: ['notifications', 'unread'],
    queryFn: getUnreadCount,
    refetchInterval: 60000,
  });

  const { data: notifications } = useQuery({
    queryKey: ['notifications', 'list'],
    queryFn: () => getNotifications(1, 8),
  });

  const markOneMutation = useMutation({
    mutationFn: markRead,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  const markAllMutation = useMutation({
    mutationFn: markAllRead,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  useEffect(() => {
    const connection = new HubConnectionBuilder()
      .withUrl('/hubs/notifications', { accessTokenFactory: () => tokenStore.getAccess() ?? '' })
      .withAutomaticReconnect()
      .build();

    connection.on('notification', () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
    });

    connection.start().catch(() => undefined);
    return () => {
      connection.stop().catch(() => undefined);
    };
  }, [queryClient]);

  useEffect(() => {
    function handleClickOutside(event: MouseEvent) {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setOpen(false);
      }
    }
    document.addEventListener('mousedown', handleClickOutside);
    return () => document.removeEventListener('mousedown', handleClickOutside);
  }, []);

  const items = notifications?.Items ?? [];

  return (
    <div className="notification" ref={containerRef}>
      <button type="button" className="icon-button" onClick={() => setOpen((value) => !value)} aria-label="Thông báo">
        <span aria-hidden="true">🔔</span>
        {unread > 0 && <span className="notification-badge">{unread > 99 ? '99+' : unread}</span>}
      </button>

      {open && (
        <div className="notification-panel">
          <div className="notification-header">
            <strong>Thông báo</strong>
            {unread > 0 && (
              <button
                type="button"
                className="link-button"
                onClick={() => markAllMutation.mutate()}
                disabled={markAllMutation.isPending}
              >
                Đọc tất cả
              </button>
            )}
          </div>

          {items.length === 0 ? (
            <p className="empty-state small">Chưa có thông báo nào</p>
          ) : (
            <ul className="notification-list">
              {items.map((item) => (
                <li key={item.Id} className={item.IsRead ? 'notification-item' : 'notification-item unread'}>
                  <button
                    type="button"
                    className="notification-item-button"
                    onClick={() => {
                      if (!item.IsRead) {
                        markOneMutation.mutate(item.Id);
                      }
                    }}
                  >
                    <span className="notification-title">{item.Title}</span>
                    <span className="notification-message">{item.Message}</span>
                    <span className="notification-time">{formatTime(item.CreatedAt)}</span>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </div>
  );
}
