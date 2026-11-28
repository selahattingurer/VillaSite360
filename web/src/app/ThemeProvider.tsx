import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { useQuery } from '@tanstack/react-query';
import { App as AntApp, ConfigProvider } from 'antd';
import trTR from 'antd/locale/tr_TR';
import { publicApi } from '../services/api';
import { useAppSelector } from '../hooks/useAuth';
import type { PublicSiteSummary, SiteBranding } from '../types';

const STORAGE_KEY = 'vs360_site';

interface BrandingContextValue {
  branding?: SiteBranding;
  sites: PublicSiteSummary[];
  siteCode?: string;
  setSite: (code: string) => void;
  loading: boolean;
  refresh: () => void;
}

const BrandingContext = createContext<BrandingContextValue>({
  sites: [],
  setSite: () => undefined,
  loading: true,
  refresh: () => undefined,
});

export const useBranding = () => useContext(BrandingContext);

export default function ThemeProvider({ children }: { children: ReactNode }) {
  const user = useAppSelector((state) => state.auth.user);
  const [siteCode, setSiteCode] = useState<string | undefined>(() => {
    const fromUrl = new URLSearchParams(window.location.search).get('site') ?? undefined;
    const stored = localStorage.getItem(STORAGE_KEY) ?? undefined;
    return fromUrl ?? stored;
  });

  useEffect(() => {
    if (user?.siteCode) {
      setSiteCode(user.siteCode);
      localStorage.setItem(STORAGE_KEY, user.siteCode);
    }
  }, [user?.siteCode]);

  const { data: sites = [] } = useQuery({
    queryKey: ['public-sites'],
    queryFn: publicApi.sites,
    staleTime: 5 * 60 * 1000,
  });

  const { data: branding, isLoading, refetch } = useQuery({
    queryKey: ['public-branding', siteCode],
    queryFn: () => publicApi.branding(siteCode),
    staleTime: 5 * 60 * 1000,
  });

  useEffect(() => {
    if (!siteCode && branding?.code) {
      setSiteCode(branding.code);
      localStorage.setItem(STORAGE_KEY, branding.code);
    }
  }, [branding?.code, siteCode]);

  const setSite = (code: string) => {
    localStorage.setItem(STORAGE_KEY, code);
    setSiteCode(code);
    const url = new URL(window.location.href);
    url.searchParams.set('site', code);
    window.history.replaceState({}, '', url);
  };

  const primary = branding?.primaryColor ?? '#0f766e';
  const accent = branding?.accentColor ?? '#14b8a6';

  useEffect(() => {
    document.documentElement.style.setProperty('--brand-primary', primary);
    document.documentElement.style.setProperty('--brand-accent', accent);
  }, [primary, accent]);

  const value = useMemo<BrandingContextValue>(() => ({
    branding, sites, siteCode, setSite, loading: isLoading, refresh: () => { void refetch(); },
  }), [branding, sites, siteCode, isLoading, refetch]);

  return (
    <BrandingContext.Provider value={value}>
      <ConfigProvider
        locale={trTR}
        theme={{
          token: {
            colorPrimary: primary,
            colorInfo: accent,
            colorSuccess: '#16a34a',
            colorWarning: '#f59e0b',
            colorError: '#dc2626',
            borderRadius: 10,
            fontFamily:
              "'Inter', 'Segoe UI', system-ui, -apple-system, 'Helvetica Neue', Arial, sans-serif",
            colorBgLayout: '#f3f6f5',
            controlHeight: 38,
          },
          components: {
            Layout: { headerBg: '#ffffff', siderBg: '#0b2b2a' },
            Menu: {
              darkItemBg: '#0b2b2a',
              darkSubMenuItemBg: '#082120',
              darkItemSelectedBg: primary,
              darkItemHoverBg: '#113a38',
              darkItemColor: '#a7c4c2',
              darkItemSelectedColor: '#ffffff',
            },
            Card: { borderRadiusLG: 14 },
            Table: { headerBg: '#f6f9f8', headerColor: '#475569' },
            Button: { primaryShadow: 'none' },
          },
        }}
      >
        <AntApp>{children}</AntApp>
      </ConfigProvider>
    </BrandingContext.Provider>
  );
}
