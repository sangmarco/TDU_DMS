import { api } from './client';
import type { NotificationItem, PagedResult, Result, UnreadCount } from '../types';

export async function getNotifications(page = 1, pageSize = 8): Promise<PagedResult<NotificationItem>> {
  const { data } = await api.get<PagedResult<NotificationItem>>('/api/notifications', {
    params: { page, pageSize },
  });
  return data;
}

export async function getUnreadCount(): Promise<number> {
  const { data } = await api.get<UnreadCount>('/api/notifications/unread-count');
  return data.Unread;
}

export async function markRead(id: number): Promise<void> {
  await api.put<Result<null>>(`/api/notifications/${id}/read`);
}

export async function markAllRead(): Promise<void> {
  await api.put<Result<null>>('/api/notifications/read-all');
}
