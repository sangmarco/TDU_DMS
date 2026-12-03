import { api } from './client';
import type { LoginResponse, Result, User } from '../types';

export async function login(userName: string, password: string): Promise<LoginResponse> {
  const { data } = await api.post<Result<LoginResponse>>('/api/auth/login', { UserName: userName, Password: password });
  if (!data.IsSuccess || !data.Value) {
    throw new Error(data.Error ?? 'Đăng nhập thất bại');
  }
  return data.Value;
}

export async function register(payload: {
  Email: string;
  Password: string;
  FullName: string;
  PhoneNumber?: string;
  StudentCode?: string;
  Department?: string;
  ClassName?: string;
}): Promise<void> {
  const { data } = await api.post<Result<null>>('/api/auth/register', payload);
  if (!data.IsSuccess) {
    throw new Error(data.Error ?? 'Đăng ký thất bại');
  }
}

export async function forgotPassword(email: string): Promise<void> {
  const { data } = await api.post<Result<null>>('/api/auth/forgot-password', { Email: email });
  if (!data.IsSuccess) {
    throw new Error(data.Error ?? 'Không gửi được yêu cầu đặt lại mật khẩu');
  }
}

export async function resetPassword(token: string, newPassword: string): Promise<void> {
  const { data } = await api.post<Result<null>>('/api/auth/reset-password', { Token: token, NewPassword: newPassword });
  if (!data.IsSuccess) {
    throw new Error(data.Error ?? 'Đặt lại mật khẩu thất bại');
  }
}

export async function changePassword(currentPassword: string, newPassword: string): Promise<void> {
  const { data } = await api.post<Result<null>>('/api/auth/change-password', {
    CurrentPassword: currentPassword,
    NewPassword: newPassword,
  });
  if (!data.IsSuccess) {
    throw new Error(data.Error ?? 'Đổi mật khẩu thất bại');
  }
}

export async function logout(refreshToken: string): Promise<void> {
  await api.post('/api/auth/logout', { RefreshToken: refreshToken });
}

export async function getMe(): Promise<User> {
  const { data } = await api.get<Result<User>>('/api/auth/me');
  if (!data.IsSuccess || !data.Value) {
    throw new Error(data.Error ?? 'Không tải được thông tin người dùng');
  }
  return data.Value;
}
