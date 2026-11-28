import { useMemo, useState } from 'react';
import { Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  Avatar, Badge, Breadcrumb, Button, Dropdown, Form, Input, Layout, Menu, Modal, Space, Tooltip, Typography, message,
} from 'antd';
import {
  AppstoreOutlined, BellOutlined, BuildOutlined, EnvironmentOutlined, CalendarOutlined, CarryOutOutlined,
  DashboardOutlined, DollarOutlined, FileProtectOutlined, HomeOutlined, LockOutlined,
  LogoutOutlined, MenuFoldOutlined, MenuUnfoldOutlined, MessageOutlined, PieChartOutlined, SettingOutlined,
  TeamOutlined, ToolOutlined, UserOutlined, WalletOutlined,
} from '@ant-design/icons';
import { useAuth } from '../hooks/useAuth';
import { settingsApi } from '../services/api';
import { getErrorMessage } from '../services/apiClient';
import { useBranding } from '../app/ThemeProvider';

const { Sider, Header, Content } = Layout;
const { Text } = Typography;

interface MenuEntry {
  key: string;
  label: string;
  icon?: React.ReactNode;
  permission?: string | string[];
  children?: MenuEntry[];
}

const menuEntries: MenuEntry[] = [
  { key: '/dashboard', label: 'Dashboard', icon: <DashboardOutlined />, permission: 'dashboard.view' },
  {
    key: 'site', label: 'Site Yönetimi', icon: <HomeOutlined />, children: [
      { key: '/site-map', label: 'Site Genel Görünüm', icon: <EnvironmentOutlined />, permission: 'villas.read' },
      { key: '/villas', label: 'Villalar', icon: <HomeOutlined />, permission: 'villas.read' },
      { key: '/owners', label: 'Malikler', icon: <TeamOutlined />, permission: 'owners.read' },
      { key: '/tenants', label: 'Kiracılar', icon: <UserOutlined />, permission: 'tenants.read' },
    ],
  },
  {
    key: 'finance', label: 'Finans', icon: <WalletOutlined />, children: [
      { key: '/dues', label: 'Aidat ve Borçlar', icon: <DollarOutlined />, permission: 'dues.read' },
      { key: '/collections', label: 'Tahsilatlar', icon: <CarryOutOutlined />, permission: 'collections.read' },
      { key: '/finance', label: 'Gelir - Gider', icon: <WalletOutlined />, permission: 'finance.read' },
    ],
  },
  {
    key: 'operations', label: 'Operasyon', icon: <ToolOutlined />, children: [
      { key: '/tickets', label: 'Talepler', icon: <MessageOutlined />, permission: 'tickets.read' },
      { key: '/assets', label: 'Demirbaş ve Bakım', icon: <BuildOutlined />, permission: 'assets.read' },
      { key: '/employees', label: 'Personel', icon: <TeamOutlined />, permission: 'employees.read' },
    ],
  },
  {
    key: 'communication', label: 'İletişim', icon: <BellOutlined />, children: [
      { key: '/announcements', label: 'Duyurular', icon: <BellOutlined />, permission: 'announcements.read' },
      { key: '/documents', label: 'Dokümanlar', icon: <FileProtectOutlined />, permission: 'documents.read' },
    ],
  },
  { key: '/reports', label: 'Raporlar', icon: <PieChartOutlined />, permission: 'reports.view' },
  { key: '/settings', label: 'Ayarlar', icon: <SettingOutlined />, permission: ['settings.manage', 'users.manage'] },
  { key: '/portal', label: 'Sakin Portalı', icon: <AppstoreOutlined />, permission: 'portal.access' },
];

const breadcrumbMap: Record<string, string> = {
  dashboard: 'Dashboard', 'site-map': 'Site Genel Görünüm', villas: 'Villalar', owners: 'Malikler', tenants: 'Kiracılar',
  dues: 'Aidat ve Borçlar', collections: 'Tahsilatlar', finance: 'Gelir - Gider', tickets: 'Talepler',
  assets: 'Demirbaş ve Bakım', employees: 'Personel', announcements: 'Duyurular',
  documents: 'Dokümanlar', reports: 'Raporlar', settings: 'Ayarlar', portal: 'Sakin Portalı',
};

export default function MainLayout() {
  const [collapsed, setCollapsed] = useState(false);
  const [isMobile, setIsMobile] = useState(false);
  const [passwordOpen, setPasswordOpen] = useState(false);
  const [passwordForm] = Form.useForm();
  const { user, hasPermission, signOut } = useAuth();
  const { branding } = useBranding();
  const siteName = branding?.name ?? user?.siteName ?? 'VillaSite360';
  const navigate = useNavigate();
  const location = useLocation();
  const [messageApi, contextHolder] = message.useMessage();

  const portalMenu: MenuEntry[] = [
    { key: '/portal', label: 'Sakin Portalı', icon: <AppstoreOutlined />, permission: 'portal.access' },
    { key: '/announcements', label: 'Duyurular', icon: <BellOutlined />, permission: 'announcements.read' },
    { key: '/tickets', label: 'Taleplerim', icon: <MessageOutlined />, permission: 'tickets.read' },
    { key: '/documents', label: 'Dokümanlar', icon: <FileProtectOutlined />, permission: 'documents.read' },
  ];

  const filteredMenu = useMemo(() => {
    if (user?.villaId) return portalMenu.filter((entry) => hasPermission(entry.permission));
    const filterEntries = (entries: MenuEntry[]): MenuEntry[] =>
      entries
        .map((entry) => {
          if (entry.children) {
            const children = filterEntries(entry.children);
            return children.length > 0 ? { ...entry, children } : null;
          }
          return hasPermission(entry.permission) ? entry : null;
        })
        .filter(Boolean) as MenuEntry[];
    return filterEntries(menuEntries);
  }, [hasPermission, user?.villaId]);

  const selectedKey = useMemo(() => {
    const path = location.pathname;
    if (path.startsWith('/villas')) return '/villas';
    return path;
  }, [location.pathname]);

  const openKeys = useMemo(() => {
    const parent = filteredMenu.find((m) => m.children?.some((c) => selectedKey.startsWith(c.key)));
    return parent ? [parent.key] : [];
  }, [filteredMenu, selectedKey]);

  const breadcrumbItems = useMemo(() => {
    const parts = location.pathname.split('/').filter(Boolean);
    const items = [{ title: <HomeOutlined /> }, { title: siteName }];
    parts.forEach((part, index) => {
      const label = breadcrumbMap[part] ?? (Number.isNaN(Number(part)) ? part : `#${part}`);
      items.push({ title: index === parts.length - 1 ? <Text strong>{label}</Text> : <span>{label}</span> });
    });
    return items;
  }, [location.pathname]);

  const handleChangePassword = async () => {
    try {
      const values = await passwordForm.validateFields();
      await settingsApi.changePassword(values);
      messageApi.success('Parolanız güncellendi.');
      setPasswordOpen(false);
      passwordForm.resetFields();
    } catch (error) {
      if ((error as { errorFields?: unknown }).errorFields) return;
      messageApi.error(getErrorMessage(error));
    }
  };

  const isPortalUser = !hasPermission('villas.read') && hasPermission('portal.access');

  return (
    <Layout style={{ minHeight: '100vh' }}>
      {contextHolder}
      <Sider
        width={248}
        collapsedWidth={isMobile ? 0 : 78}
        collapsible
        collapsed={collapsed}
        trigger={null}
        breakpoint="lg"
        onBreakpoint={(broken) => { setIsMobile(broken); setCollapsed(broken); }}
        style={{ position: 'sticky', top: 0, height: '100vh', overflow: 'auto' }}
      >
        <div className="sidebar-brand">
          {branding?.logoUrl ? (
            <img src={branding.logoUrl} alt={siteName} className="sidebar-logo" />
          ) : (
            <div className="brand-badge" style={{ width: 34, height: 34, fontSize: 12, borderRadius: 10 }}>
              {siteName.split(' ').map((part) => part[0]).slice(0, 2).join('') || 'V360'}
            </div>
          )}
          {!collapsed && (
            <div style={{ minWidth: 0 }}>
              <div style={{ lineHeight: 1.1, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{siteName}</div>
              <div style={{ fontSize: 10, color: '#5eead4', fontWeight: 500 }}>SİTE YÖNETİM PLATFORMU</div>
            </div>
          )}
        </div>
        <Menu
          theme="dark"
          mode="inline"
          selectedKeys={[selectedKey]}
          defaultOpenKeys={openKeys}
          items={filteredMenu as unknown as import("antd").MenuProps["items"]}
          onClick={({ key }) => {
            if (key.startsWith('/')) navigate(key);
          }}
          style={{ borderInlineEnd: 'none', paddingTop: 8 }}
        />
        {!collapsed && (
          <div style={{ padding: 16, marginTop: 8 }}>
            <div style={{
              background: 'rgba(45,212,191,0.08)', border: '1px solid rgba(45,212,191,0.16)',
              borderRadius: 12, padding: 12, color: '#99f6e4', fontSize: 11.5, lineHeight: 1.5,
            }}>
              <CalendarOutlined /> {new Date().toLocaleDateString('tr-TR', { day: '2-digit', month: 'long', year: 'numeric' })}
              <div style={{ color: '#5eead4', marginTop: 4 }}>
                {branding?.villaCount ?? 251} villa · {branding?.blockCount ?? 3} blok · çoklu siteye hazır
              </div>
            </div>
          </div>
        )}
      </Sider>

      <Layout>
        <Header className="app-header" style={{ height: 64 }}>
          <Space size={12}>
            <Button
              type="text"
              icon={collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
              onClick={() => setCollapsed(!collapsed)}
            />
            <span className="hide-mobile"><Breadcrumb items={breadcrumbItems} style={{ fontSize: 13 }} /></span>
          </Space>

          <div className="header-actions">
            <Tooltip title="Duyurular">
              <Badge dot>
                <Button type="text" shape="circle" icon={<BellOutlined />} onClick={() => navigate('/announcements')} />
              </Badge>
            </Tooltip>
            <Tooltip title="Ayarlar">
              <Button type="text" shape="circle" icon={<SettingOutlined />} onClick={() => navigate('/settings')} />
            </Tooltip>
            <Dropdown
              trigger={['click']}
              menu={{
                items: [
                  {
                    key: 'profile', label: (
                      <div style={{ padding: '4px 0' }}>
                        <div style={{ fontWeight: 600 }}>{user?.fullName}</div>
                        <div style={{ fontSize: 12, color: '#64748b' }}>{user?.email}</div>
                        <div style={{ fontSize: 11, color: '#0f766e', marginTop: 2 }}>{user?.roles.join(' · ')}</div>
                      </div>
                    ), disabled: true,
                  },
                  { type: 'divider' },
                  { key: 'password', label: 'Parola değiştir', icon: <LockOutlined /> },
                  { key: 'logout', label: 'Çıkış yap', icon: <LogoutOutlined />, danger: true },
                ],
                onClick: async ({ key }) => {
                  if (key === 'password') setPasswordOpen(true);
                  if (key === 'logout') {
                    await signOut();
                    navigate('/login', { replace: true });
                  }
                },
              }}
            >
              <Button type="text" style={{ height: 42, paddingInline: 8 }}>
                <Space size={8}>
                  <Avatar style={{ background: '#0f766e' }} size={32}>{user?.fullName?.charAt(0) ?? 'V'}</Avatar>
                  <div style={{ textAlign: 'left', lineHeight: 1.15 }} className="hide-on-mobile">
                    <div style={{ fontSize: 13, fontWeight: 600 }}>{user?.fullName}</div>
                    <div style={{ fontSize: 11, color: '#94a3b8' }}>{isPortalUser ? 'Sakin Portalı' : user?.roles[0]}</div>
                  </div>
                </Space>
              </Button>
            </Dropdown>
          </div>
        </Header>

        <Content>
          <div className="content-wrap fade-in">
            <Outlet />
          </div>
        </Content>
      </Layout>

      <Modal
        open={passwordOpen}
        title="Parola Değiştir"
        onCancel={() => setPasswordOpen(false)}
        onOk={handleChangePassword}
        okText="Güncelle"
        cancelText="Vazgeç"
        destroyOnHidden
      >
        <Form form={passwordForm} layout="vertical" style={{ marginTop: 12 }}>
          <Form.Item name="currentPassword" label="Mevcut Parola" rules={[{ required: true, message: 'Mevcut parolanızı girin.' }]}>
            <Input.Password placeholder="••••••••" />
          </Form.Item>
          <Form.Item name="newPassword" label="Yeni Parola" rules={[{ required: true, min: 6, message: 'En az 6 karakter olmalıdır.' }]}>
            <Input.Password placeholder="••••••••" />
          </Form.Item>
        </Form>
      </Modal>
    </Layout>
  );
}
