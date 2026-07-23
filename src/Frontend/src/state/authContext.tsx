import { createContext, useContext, useState, useCallback, type ReactNode } from 'react';
import { auth as authApi, setAuthToken } from '../api/client';

interface AuthState {
  token: string | null;
  isAuthenticated: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
  error: string | null;
}

const AuthContext = createContext<AuthState | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('session_token'));
  const [error, setError] = useState<string | null>(null);

  // Initialize auth token from stored state
  if (token) setAuthToken(token);

  const login = useCallback(async (email: string, password: string) => {
    try {
      setError(null);
      const result = await authApi.login(email, password);
      setToken(result.token);
      setAuthToken(result.token);
      localStorage.setItem('session_token', result.token);
    } catch (e: any) {
      setError(e.message || 'Login failed');
      throw e;
    }
  }, []);

  const register = useCallback(async (email: string, password: string) => {
    try {
      setError(null);
      await authApi.register(email, password);
    } catch (e: any) {
      setError(e.message || 'Registration failed');
      throw e;
    }
  }, []);

  const logout = useCallback(async () => {
    try {
      await authApi.logout();
    } finally {
      setToken(null);
      setAuthToken(null);
      localStorage.removeItem('session_token');
    }
  }, []);

  return (
    <AuthContext.Provider value={{ token, isAuthenticated: !!token, login, register, logout, error }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
