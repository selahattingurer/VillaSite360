import React from 'react';
import ReactDOM from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import { Provider } from 'react-redux';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { App as AntApp, ConfigProvider } from 'antd';
import trTR from 'antd/locale/tr_TR';
import { store } from './app/store';
import App from './App';
import './index.css';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      refetchOnWindowFocus: false,
      retry: 1,
      staleTime: 30_000,
    },
  },
});

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <Provider store={store}>
      <QueryClientProvider client={queryClient}>
        <ConfigProvider
          locale={trTR}
          theme={{
            token: {
              colorPrimary: '#0f766e',
              colorInfo: '#0ea5e9',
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
                darkItemSelectedBg: '#0f766e',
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
          <AntApp>
            <BrowserRouter>
              <App />
            </BrowserRouter>
          </AntApp>
        </ConfigProvider>
      </QueryClientProvider>
    </Provider>
  </React.StrictMode>,
);
