import type { AuthResponse } from './types';

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? '/api/v1';
const tokenKey = 'netnotion.auth';

export function getAuth(): AuthResponse | null {
  const raw = localStorage.getItem(tokenKey);
  return raw ? JSON.parse(raw) as AuthResponse : null;
}

export function setAuth(auth: AuthResponse | null) {
  if (auth) localStorage.setItem(tokenKey, JSON.stringify(auth));
  else localStorage.removeItem(tokenKey);
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const auth = getAuth();
  const response = await fetch(`${API_BASE}${path}`, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...(auth?.accessToken ? { Authorization: `Bearer ${auth.accessToken}` } : {}),
      ...init.headers
    }
  });

  if (!response.ok) {
    const problem = await response.json().catch(() => ({ title: 'Request failed' }));
    throw new Error(problem.detail ?? problem.title ?? 'Request failed');
  }

  if (response.status === 204) return undefined as T;
  return response.json() as Promise<T>;
}
