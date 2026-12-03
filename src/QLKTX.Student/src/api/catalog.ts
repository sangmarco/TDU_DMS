import { api } from './client';
import type { Area, PagedResult, RoomType } from '../types';

export async function getAreas(): Promise<Area[]> {
  const { data } = await api.get<PagedResult<Area>>('/api/areas', { params: { page: 1, pageSize: 100 } });
  return data.Items.filter((area) => area.IsActive);
}

export async function getRoomTypes(): Promise<RoomType[]> {
  const { data } = await api.get<PagedResult<RoomType>>('/api/room-types', { params: { page: 1, pageSize: 100 } });
  return data.Items.filter((roomType) => roomType.IsActive);
}
