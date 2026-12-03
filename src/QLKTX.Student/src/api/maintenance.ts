import { api } from './client';
import type {
  CreateMaintenanceRequest,
  MaintenanceFilter,
  MaintenanceRequest,
  PagedResult,
  RateMaintenanceRequest,
  Result,
} from '../types';

export async function getMyMaintenance(filter: MaintenanceFilter = {}): Promise<PagedResult<MaintenanceRequest>> {
  const { data } = await api.get<PagedResult<MaintenanceRequest>>('/api/maintenance/my', {
    params: { Page: 1, PageSize: 50, ...filter },
  });
  return data;
}

export async function submitMaintenance(request: CreateMaintenanceRequest): Promise<MaintenanceRequest> {
  const { data } = await api.post<Result<MaintenanceRequest>>('/api/maintenance', request);
  if (!data.IsSuccess || !data.Value) {
    throw new Error(data.Error ?? 'Không thể gửi yêu cầu sửa chữa');
  }
  return data.Value;
}

export async function cancelMaintenance(id: number): Promise<MaintenanceRequest> {
  const { data } = await api.post<Result<MaintenanceRequest>>(`/api/maintenance/${id}/cancel`);
  if (!data.IsSuccess || !data.Value) {
    throw new Error(data.Error ?? 'Không thể hủy yêu cầu');
  }
  return data.Value;
}

export async function rateMaintenance(id: number, request: RateMaintenanceRequest): Promise<MaintenanceRequest> {
  const { data } = await api.post<Result<MaintenanceRequest>>(`/api/maintenance/${id}/rate`, request);
  if (!data.IsSuccess || !data.Value) {
    throw new Error(data.Error ?? 'Không thể gửi đánh giá');
  }
  return data.Value;
}
