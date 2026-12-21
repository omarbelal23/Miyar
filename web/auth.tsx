import React, { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { api, clearToken, getToken, onUnauthorized, setToken } from './client';
import type { SessionUser } from './types';

interface AuthContextValue {
  user: SessionUser | null;
  /** False while a stored token is being checked against /api/auth/me. */
  ready: boolean;
  isAdmin: boolean;
  signIn: (email: string, password: string) => Promise<void>;
  signOut: () => void;
  /** Replace the cached user (and optionally the token) after the API returns a fresh session. */
  applySession: (me: SessionUser, accessToken?: string | null) => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<SessionUser | null>(null);
  const [ready, setReady] = useState(false);

  // A 401 from any request drops the session; the router then shows the login screen.
  useEffect(() => {
    onUnauthorized(() => setUser(null));
    return () => onUnauthorized(null);
  }, []);

  // A stored token is not trusted on its own: it is checked against the API on every load,
  // which also refreshes the role and department in case an admin changed them.
  useEffect(() => {
    let cancelled = false;

    if (!getToken()) {
      setReady(true);
      return;
    }

    api
      .me()
      .then((me) => {
        if (!cancelled) setUser(me);
      })
      .catch(() => {
        clearToken();
      })
      .finally(() => {
        if (!cancelled) setReady(true);
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const signIn = useCallback(async (email: string, password: string) => {
    const response = await api.login(email, password);
    setToken(response.accessToken);
    setUser({
      userId: response.userId,
      fullName: response.fullName,
      username: response.username,
      email: response.email,
      role: response.role,
      roleAr: response.roleAr,
      roleEn: response.roleEn,
      departmentId: response.departmentId,
      departmentNameAr: response.departmentNameAr,
      departmentNameEn: response.departmentNameEn
    });
  }, []);

  const signOut = useCallback(() => {
    clearToken();
    setUser(null);
  }, []);

  const applySession = useCallback((me: SessionUser, accessToken?: string | null) => {
    if (accessToken) setToken(accessToken);
    setUser(me);
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({ user, ready, isAdmin: user?.role === 'Admin', signIn, signOut, applySession }),
    [user, ready, signIn, signOut, applySession]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside AuthProvider');
  return context;
}
