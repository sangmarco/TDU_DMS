import { api } from './client';
import type { RegisterForRoomRequest, Registration, RegistrationPeriod, Result } from '../types';

export async function getOpenPeriod(): Promise<RegistrationPeriod | null> {
  try {
    const { data } = await api.get<Result<RegistrationPeriod>>('/api/registration-periods/open');
    return data.IsSuccess ? (data.Value ?? null) : null;
  } catch {
    return null;
  }
}

export async function getMyRegistrations(): Promise<Registration[]> {
  const { data } = await api.get<Registration[]>('/api/registrations/my');
  return data;
}

export async function submitRegistration(payload: RegisterForRoomRequest): Promise<Registration> {
  const { data } = await api.post<Result<Registration>>('/api/registrations', payload);
  if (!data.IsSuccess || !data.Value) {
    throw new Error(data.Error ?? 'Gửi đăng ký thất bại');
  }
  return data.Value;
}
