import { Navigate, Route, Routes } from 'react-router-dom';
import { Spin } from 'antd';
import { useSessionBootstrap, useAuth } from './hooks/useAuth';
import MainLayout from './layouts/MainLayout';
import LoginPage from './modules/auth/LoginPage';
import DashboardPage from './modules/dashboard/DashboardPage';
import VillaListPage from './modules/villas/VillaListPage';
import VillaDetailPage from './modules/villas/VillaDetailPage';
import SiteMapPage from './modules/sitemap/SiteMapPage';
import OwnersPage from './modules/residents/OwnersPage';
import TenantsPage from './modules/residents/TenantsPage';
import DuesPage from './modules/dues/DuesPage';
import CollectionsPage from './modules/collections/CollectionsPage';
import FinancePage from './modules/finance/FinancePage';
import TicketsPage from './modules/tickets/TicketsPage';
import AssetsPage from './modules/assets/AssetsPage';
import EmployeesPage from './modules/hr/EmployeesPage';
import AnnouncementsPage from './modules/announcements/AnnouncementsPage';
import DocumentsPage from './modules/documents/DocumentsPage';
import ReportsPage from './modules/reports/ReportsPage';
import SettingsPage from './modules/settings/SettingsPage';
import PortalPage from './modules/portal/PortalPage';
import NotFoundPage from './modules/NotFoundPage';

function FullScreenLoader() {
  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', background: '#f3f6f5' }}>
      <div style={{ textAlign: 'center' }}>
        <div className="brand-badge" style={{ margin: '0 auto 14px' }}>V360</div>
        <Spin />
        <div style={{ marginTop: 12, color: '#64748b', fontSize: 13 }}>Oturum hazırlanıyor...</div>
      </div>
    </div>
  );
}

function Protected({ children }: { children: React.ReactNode }) {
  const { user } = useAuth();
  if (!user) return <Navigate to="/login" replace />;
  return <>{children}</>;
}

export default function App() {
  const bootstrapping = useSessionBootstrap();
  const { user, initialized } = useAuth();

  if (bootstrapping || !initialized) return <FullScreenLoader />;

  const portalHome = user?.villaId ? '/portal' : '/dashboard';

  return (
    <Routes>
      <Route path="/login" element={user ? <Navigate to={portalHome} replace /> : <LoginPage />} />

      <Route
        element={
          <Protected>
            <MainLayout />
          </Protected>
        }
      >
        <Route index element={<Navigate to={portalHome} replace />} />
        <Route path="/dashboard" element={user?.villaId ? <Navigate to="/portal" replace /> : <DashboardPage />} />
        <Route path="/villas" element={<VillaListPage />} />
        <Route path="/site-map" element={<SiteMapPage />} />
        <Route path="/villas/:id" element={<VillaDetailPage />} />
        <Route path="/owners" element={<OwnersPage />} />
        <Route path="/tenants" element={<TenantsPage />} />
        <Route path="/dues" element={<DuesPage />} />
        <Route path="/collections" element={<CollectionsPage />} />
        <Route path="/finance" element={<FinancePage />} />
        <Route path="/tickets" element={<TicketsPage />} />
        <Route path="/assets" element={<AssetsPage />} />
        <Route path="/employees" element={<EmployeesPage />} />
        <Route path="/announcements" element={<AnnouncementsPage />} />
        <Route path="/documents" element={<DocumentsPage />} />
        <Route path="/reports" element={<ReportsPage />} />
        <Route path="/settings" element={<SettingsPage />} />
        <Route path="/portal" element={<PortalPage />} />
      </Route>

      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}
