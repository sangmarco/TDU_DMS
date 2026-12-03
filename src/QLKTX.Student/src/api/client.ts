import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import type { RefreshTokenResponse, User } from '../types';

const ACCESS_KEY = 'qlktx.accessToken';
const REFRESH_KEY = 'qlktx.refreshToken';
const USER_KEY = 'qlktx.user';

export const SESSION_EXPIRED_EVENT = 'qlktx:session-expired';

export const tokenStore = {
  getAccess: (): string | null => localStorage.getItem(ACCESS_KEY),
  getRefresh: (): string | null => localStorage.getItem(REFRESH_KEY),
  getUser: (): User | null => {
    const raw = localStorage.getItem(USER_KEY);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as User;
    } catch {
      return null;
    }
  },
  setSession: (accessToken: string, refreshToken: string, user: User): void => {
    localStorage.setItem(ACCESS_KEY, accessToken);
    localStorage.setItem(REFRESH_KEY, refreshToken);
    localStorage.setItem(USER_KEY, JSON.stringify(user));
  },
  setTokens: (accessToken: string, refreshToken: string): void => {
    localStorage.setItem(ACCESS_KEY, accessToken);
    localStorage.setItem(REFRESH_KEY, refreshToken);
  },
  setUser: (user: User): void => {
    localStorage.setItem(USER_KEY, JSON.stringify(user));
  },
  clear: (): void => {
    localStorage.removeItem(ACCESS_KEY);
    localStorage.removeItem(REFRESH_KEY);
    localStorage.removeItem(USER_KEY);
  },
};

export const api = axios.create({
  baseURL: '/',
  timeout: 15000,
});

api.interceptors.request.use((config) => {
  const token = tokenStore.getAccess();
  if (token) {
    config.headers.set('Authorization', `Bearer ${token}`);
  }
  return config;
});

interface RetryConfig extends InternalAxiosRequestConfig {
  _retry?: boolean;
}

let refreshPromise: Promise<string | null> | null = null;

async function refreshAccessToken(): Promise<string | null> {
  const refreshToken = tokenStore.getRefresh();
  if (!refreshToken) return null;

  refreshPromise ??= axios
    .post<{ Value?: RefreshTokenResponse }>('/api/auth/refresh', { refreshToken })
    .then((response) => {
      const value = response.data.Value;
      if (!value?.AccessToken) return null;
      tokenStore.setTokens(value.AccessToken, value.RefreshToken);
      return value.AccessToken;
    })
    .catch(() => null)
    .finally(() => {
      refreshPromise = null;
    });

  return refreshPromise;
}

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const original = error.config as RetryConfig | undefined;
    const isAuthEndpoint = original?.url?.startsWith('/api/auth/') ?? false;

    if (error.response?.status === 401 && original && !original._retry && !isAuthEndpoint) {
      original._retry = true;
      const token = await refreshAccessToken();
      if (token) {
        original.headers.set('Authorization', `Bearer ${token}`);
        return api(original);
      }

      tokenStore.clear();
      window.dispatchEvent(new Event(SESSION_EXPIRED_EVENT));
    }

    throw error;
  },
);

export function getErrorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as { Error?: string } | undefined;
    if (data?.Error) return data.Error;
    if (error.response?.status === 401) {
      return 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại';
    }
    if (error.code === 'ERR_NETWORK') {
      return 'Không kết nối được tới máy chủ. Vui lòng kiểm tra API đang chạy.';
    }
    return error.message;
  }

  return error instanceof Error ? error.message : 'Đã có lỗi xảy ra';
}
