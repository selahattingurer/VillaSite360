import { useDispatch, useSelector } from 'react-redux';
import type { AppDispatch, RootState } from '../app/store';
import { logout, setUser } from '../app/authSlice';
import { authApi } from '../services/api';
import { ACCESS_TOKEN_KEY, REFRESH_TOKEN_KEY, clearSessionStorage } from '../services/apiClient';
import { useCallback, useEffect, useState } from 'react';

export const useAppDispatch = useDispatch.withTypes<AppDispatch>();
export const useAppSelector = useSelector.withTypes<RootState>();

export function useAuth() {
  const user = useAppSelector((state) => state.auth.user);
  const initialized = useAppSelector((state) => state.auth.initialized);
  const dispatch = useAppDispatch();

  const login = useCallback(async (email: string, password: string, siteCode?: string) => {
    const response = await authApi.login(email, password, siteCode);
    localStorage.setItem(ACCESS_TOKEN_KEY, response.accessToken);
    localStorage.setItem(REFRESH_TOKEN_KEY, response.refreshToken);
    dispatch(setUser(response.user));
    return response.user;
  }, [dispatch]);

  const signOut = useCallback(async () => {
    const refreshToken = localStorage.getItem(REFRESH_TOKEN_KEY);
    try {
      if (refreshToken) await authApi.logout(refreshToken);
    } catch {
      /* çıkışta API hatası yoksayılır */
    }
    clearSessionStorage();
    dispatch(logout());
  }, [dispatch]);

  const hasPermission = useCallback(
    (permission?: string | string[]) => {
      if (!permission) return true;
      if (user?.roles.includes('SuperAdmin')) return true;
      const list = Array.isArray(permission) ? permission : [permission];
      return list.some((p) => user?.permissions.includes(p));
    },
    [user],
  );

  return { user, initialized, login, signOut, hasPermission };
}

/** Uygulama açıldığında localStorage token'ı ile oturumu geri yükler. */
export function useSessionBootstrap() {
  const dispatch = useAppDispatch();
  const initialized = useAppSelector((state) => state.auth.initialized);
  const [bootstrapping, setBootstrapping] = useState(!initialized);

  useEffect(() => {
    let cancelled = false;
    const token = localStorage.getItem(ACCESS_TOKEN_KEY);

    if (!token) {
      dispatch(setUser(null));
      setBootstrapping(false);
      return;
    }

    authApi
      .me()
      .then((session) => {
        if (!cancelled) dispatch(setUser(session));
      })
      .catch(() => {
        clearSessionStorage();
        if (!cancelled) dispatch(setUser(null));
      })
      .finally(() => {
        if (!cancelled) setBootstrapping(false);
      });

    return () => {
      cancelled = true;
    };
  }, [dispatch]);

  return bootstrapping;
}
