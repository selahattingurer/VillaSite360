import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Alert, Button, Card, Checkbox, Col, Descriptions, Form, Input, InputNumber, Modal, Row, Select, Space, Switch, Table, Tabs, Tag, Tooltip, Upload, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  BgColorsOutlined, DeleteOutlined, EditOutlined, EnvironmentOutlined, KeyOutlined, PictureOutlined, PlusOutlined, ReloadOutlined, SettingOutlined,
  TeamOutlined, UploadOutlined, UserOutlined, UsergroupAddOutlined,
} from '@ant-design/icons';
import { authApi, brandingApi, publicApi, settingsApi, villaApi } from '../../services/api';
import { ACCESS_TOKEN_KEY, REFRESH_TOKEN_KEY, getErrorMessage } from '../../services/apiClient';
import { PageHeader } from '../../components/ui';
import { dateTime, number } from '../../utils/format';
import type { AppUser, BlockDetail, PermissionInfo, RoleInfo } from '../../types';
import { useAppDispatch, useAuth } from '../../hooks/useAuth';
import LocationPicker from '../../components/LocationPicker';
import { TURKEY_PROVINCES } from '../../data/turkey';
import { setUser } from '../../app/authSlice';

export default function SettingsPage() {
  const queryClient = useQueryClient();
  const dispatch = useAppDispatch();
  const { user, hasPermission } = useAuth();
  const canManageUsers = hasPermission('users.manage');
  const isSuperAdmin = !!user?.roles.includes('SuperAdmin');
  const [messageApi, contextHolder] = message.useMessage();
  const [tab, setTab] = useState('site');
  const [blockModal, setBlockModal] = useState(false);
  const [editingBlock, setEditingBlock] = useState<BlockDetail | null>(null);
  const [userModal, setUserModal] = useState(false);
  const [editingUser, setEditingUser] = useState<AppUser | null>(null);
  const [blockForm] = Form.useForm();
  const [userForm] = Form.useForm();
  const [siteForm] = Form.useForm();
  const [brandingForm] = Form.useForm();
  const [locationOpen, setLocationOpen] = useState(false);
  const [roleEditor, setRoleEditor] = useState<{ mode: 'create' | 'edit'; role?: RoleInfo } | null>(null);
  const [roleUsersModal, setRoleUsersModal] = useState<RoleInfo | null>(null);
  const [rolePermissions, setRolePermissions] = useState<string[]>([]);
  const [selectedRoleUserIds, setSelectedRoleUserIds] = useState<number[]>([]);
  const [roleForm] = Form.useForm();

  const { data: site, isLoading: siteLoading } = useQuery({ queryKey: ['settings-site'], queryFn: settingsApi.site });
  const { data: blocks, isLoading: blocksLoading, refetch: refetchBlocks } = useQuery({ queryKey: ['settings-blocks'], queryFn: settingsApi.blocks });
  const { data: users, isLoading: usersLoading, refetch: refetchUsers } = useQuery({
    queryKey: ['settings-users'], queryFn: settingsApi.users, enabled: canManageUsers,
  });
  const { data: roles, isLoading: rolesLoading, refetch: refetchRoles } = useQuery({
    queryKey: ['settings-roles'], queryFn: settingsApi.roles, enabled: canManageUsers,
  });
  const { data: permissions } = useQuery({
    queryKey: ['settings-permissions'], queryFn: settingsApi.permissions, enabled: canManageUsers,
  });
  const { data: villas } = useQuery({ queryKey: ['villa-lookup-all'], queryFn: () => villaApi.lookup() });
  const { data: branding } = useQuery({
    queryKey: ['branding'],
    queryFn: brandingApi.get,
    enabled: hasPermission('settings.manage'),
  });

  useEffect(() => {
    if (site) siteForm.setFieldsValue({ ...site });
  }, [site, siteForm]);

  useEffect(() => {
    if (branding) brandingForm.setFieldsValue({ ...branding });
  }, [branding, brandingForm]);

  const selectedCity = Form.useWatch('city', siteForm);
  const currentLat = Form.useWatch('latitude', siteForm);
  const currentLng = Form.useWatch('longitude', siteForm);
  const selectedProvince = TURKEY_PROVINCES.find((province) => province.name === selectedCity);

  const geocode = useMutation({
    mutationFn: (query: string) => publicApi.geocode(query),
    onSuccess: (data) => {
      if (data) {
        siteForm.setFieldsValue({
          latitude: Number(data.latitude.toFixed(6)),
          longitude: Number(data.longitude.toFixed(6)),
        });
        messageApi.success(`Konum güncellendi: ${data.name ?? data.displayName ?? ''}`);
      } else {
        messageApi.warning('İlçe konumu bulunamadı. Haritadan seçebilirsiniz.');
      }
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const previewPrimary = String(Form.useWatch('primaryColor', brandingForm) ?? branding?.primaryColor ?? '#0f766e');
  const previewAccent = String(Form.useWatch('accentColor', brandingForm) ?? branding?.accentColor ?? '#14b8a6');
  const previewTagline = String(Form.useWatch('tagline', brandingForm) ?? branding?.tagline ?? '');
  const previewTitle = String(Form.useWatch('loginTitle', brandingForm) ?? branding?.loginTitle ?? '');

  const refreshPublicBranding = () => {
    queryClient.invalidateQueries({ queryKey: ['branding'] });
    queryClient.invalidateQueries({ queryKey: ['public-branding'] });
    queryClient.invalidateQueries({ queryKey: ['public-sites'] });
  };

  const saveBranding = useMutation({
    mutationFn: (values: Record<string, unknown>) => brandingApi.update({
      primaryColor: String(values.primaryColor ?? '#0f766e'),
      accentColor: String(values.accentColor ?? '#14b8a6'),
      tagline: values.tagline ? String(values.tagline) : null,
      loginTitle: values.loginTitle ? String(values.loginTitle) : null,
      loginSubtitle: values.loginSubtitle ? String(values.loginSubtitle) : null,
      welcomeText: values.welcomeText ? String(values.welcomeText) : null,
      supportEmail: values.supportEmail ? String(values.supportEmail) : null,
      supportPhone: values.supportPhone ? String(values.supportPhone) : null,
      address: values.address ? String(values.address) : null,
      websiteUrl: values.websiteUrl ? String(values.websiteUrl) : null,
    }),
    onSuccess: (data) => {
      messageApi.success('Marka ayarları güncellendi. Giriş ekranına yansıtıldı.');
      queryClient.setQueryData(['branding'], data);
      refreshPublicBranding();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const uploadBrandingImage = useMutation({
    mutationFn: ({ kind, file }: { kind: 'logo' | 'hero'; file: File }) => brandingApi.upload(kind, file),
    onSuccess: (data, variables) => {
      messageApi.success(variables.kind === 'logo' ? 'Logo yüklendi.' : 'Kapak görseli yüklendi.');
      queryClient.setQueryData(['branding'], data);
      refreshPublicBranding();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteBrandingImage = useMutation({
    mutationFn: (kind: 'logo' | 'hero') => brandingApi.remove(kind),
    onSuccess: (data) => {
      messageApi.success('Görsel kaldırıldı.');
      queryClient.setQueryData(['branding'], data);
      refreshPublicBranding();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const saveSite = useMutation({
    mutationFn: (values: Record<string, unknown>) => settingsApi.updateSite(values),
    onSuccess: () => {
      messageApi.success('Site bilgileri güncellendi.');
      queryClient.invalidateQueries({ queryKey: ['settings-site'] });
      queryClient.invalidateQueries({ queryKey: ['settings-blocks'] });
      queryClient.invalidateQueries({ queryKey: ['public-branding'] });
      queryClient.invalidateQueries({ queryKey: ['public-sites'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-pulse'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const saveBlock = useMutation({
    mutationFn: (values: Record<string, unknown>) => editingBlock ? settingsApi.updateBlock(editingBlock.blockId, values) : settingsApi.createBlock(values),
    onSuccess: () => { messageApi.success(editingBlock ? 'Blok güncellendi.' : 'Blok oluşturuldu.'); setBlockModal(false); setEditingBlock(null); blockForm.resetFields(); refetchBlocks(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteBlock = useMutation({
    mutationFn: (id: number) => settingsApi.deleteBlock(id),
    onSuccess: () => { messageApi.success('Blok silindi.'); refetchBlocks(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const refreshSession = async () => {
    try {
      const refreshToken = localStorage.getItem(REFRESH_TOKEN_KEY);
      if (refreshToken) {
        const response = await authApi.refresh(refreshToken);
        localStorage.setItem(ACCESS_TOKEN_KEY, response.accessToken);
        localStorage.setItem(REFRESH_TOKEN_KEY, response.refreshToken);
        dispatch(setUser(response.user));
      } else {
        const session = await authApi.me();
        dispatch(setUser(session));
      }
    } catch {
      /* oturum bilgisi yenilenemezse mevcut token ile devam */
    }
  };

  const saveUser = useMutation({
    mutationFn: (values: Record<string, unknown>) => editingUser ? settingsApi.updateUser(editingUser.userId, values) : settingsApi.createUser(values),
    onSuccess: async () => {
      messageApi.success(editingUser ? 'Kullanıcı güncellendi.' : 'Kullanıcı oluşturuldu.');
      setUserModal(false);
      setEditingUser(null);
      userForm.resetFields();
      refetchUsers();
      refetchRoles();
      await refreshSession();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteUser = useMutation({
    mutationFn: (id: number) => settingsApi.deleteUser(id),
    onSuccess: async () => {
      messageApi.success('Kullanıcı pasife alındı.');
      refetchUsers();
      refetchRoles();
      await refreshSession();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const saveRole = useMutation({
    mutationFn: (values: { roleName: string; description?: string }) => {
      const payload = {
        roleName: values.roleName,
        description: values.description ?? null,
        permissions: rolePermissions,
      };
      return roleEditor?.mode === 'edit' && roleEditor.role
        ? settingsApi.updateRole(roleEditor.role.roleId, payload)
        : settingsApi.createRole(payload);
    },
    onSuccess: async () => {
      messageApi.success(roleEditor?.mode === 'edit' ? 'Rol güncellendi.' : 'Yeni rol oluşturuldu.');
      setRoleEditor(null);
      roleForm.resetFields();
      refetchRoles();
      await refreshSession();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteRole = useMutation({
    mutationFn: (roleId: number) => settingsApi.deleteRole(roleId),
    onSuccess: () => { messageApi.success('Rol silindi.'); refetchRoles(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const saveRoleUsers = useMutation({
    mutationFn: () => settingsApi.setRoleUsers(roleUsersModal!.roleId, selectedRoleUserIds),
    onSuccess: async () => {
      messageApi.success('Rol atamaları güncellendi.');
      setRoleUsersModal(null);
      refetchRoles();
      refetchUsers();
      await refreshSession();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const permissionGroups = useMemo(() => {
    const map = new Map<string, PermissionInfo[]>();
    (permissions ?? []).forEach((permission) => {
      if (!map.has(permission.group)) map.set(permission.group, []);
      map.get(permission.group)!.push(permission);
    });
    return [...map.entries()];
  }, [permissions]);

  const assignablePermissions = useMemo(
    () => (permissions ?? []).filter((permission) => isSuperAdmin || user?.permissions.includes(permission.code)),
    [permissions, isSuperAdmin, user?.permissions],
  );

  const assignableGroups = useMemo(() => {
    const allowed = new Set(assignablePermissions.map((permission) => permission.code));
    return permissionGroups
      .map(([group, items]) => [group, items.filter((permission) => allowed.has(permission.code))] as [string, PermissionInfo[]])
      .filter(([, items]) => items.length > 0);
  }, [permissionGroups, assignablePermissions]);

  const canEditRole = (role: RoleInfo) => role.isSystem
    ? isSuperAdmin && role.roleName !== 'SuperAdmin'
    : (isSuperAdmin || role.permissions.every((code) => user?.permissions.includes(code)));

  const canAssignRole = (role: RoleInfo) => isSuperAdmin || (role.roleName !== 'SuperAdmin' &&
    role.roleName !== 'SitePresident' && role.permissions.every((code) => user?.permissions.includes(code)));

  const canEditUser = (row: AppUser) => isSuperAdmin || !row.roles.some((role) => ['SuperAdmin', 'SitePresident'].includes(role));

  const blockColumns: ColumnsType<BlockDetail> = [
    { title: 'Blok', dataIndex: 'name', render: (v) => <b>{v}</b> },
    { title: 'Açıklama', dataIndex: 'description', render: (v) => v ?? '-' },
    { title: 'Villa Sayısı', dataIndex: 'villaCount', width: 120, align: 'center' },
    { title: 'Dolu Villa', dataIndex: 'occupiedCount', width: 120, align: 'center', render: (v) => <Tag color="green" style={{ borderRadius: 999 }}>{v}</Tag> },
    {
      title: '', width: 100, align: 'right',
      render: (_, row) => (
        <Space size={2}>
          <Button type="text" size="small" icon={<EditOutlined />} onClick={() => {
            setEditingBlock(row); blockForm.setFieldsValue(row); setBlockModal(true);
          }} />
          <Button type="text" size="small" danger icon={<DeleteOutlined />} onClick={() => Modal.confirm({
            title: `${row.name} silinsin mi?`, content: 'Villa bulunan bloklar silinemez.',
            okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
            onOk: () => deleteBlock.mutate(row.blockId),
          })} />
        </Space>
      ),
    },
  ];

  const userColumns: ColumnsType<AppUser> = [
    { title: 'Kullanıcı', dataIndex: 'fullName', render: (v, row) => (
      <div>
        <div style={{ fontWeight: 600 }}>{v}</div>
        <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{row.email}</div>
      </div>
    ) },
    { title: 'Kullanıcı Adı', dataIndex: 'userName', width: 140 },
    { title: 'Roller', dataIndex: 'roles', render: (v: string[]) => <Space size={4} wrap>{v.map((r) => <Tag key={r} color="blue" style={{ borderRadius: 999 }}>{r}</Tag>)}</Space> },
    { title: 'Villa', dataIndex: 'villaNo', width: 90, render: (v) => v ?? '-' },
    { title: 'Son Giriş', dataIndex: 'lastLoginDate', width: 140, render: (v) => v ? dateTime(v) : '-' },
    { title: 'Durum', dataIndex: 'isActive', width: 90, render: (v) => <Tag color={v ? 'green' : 'default'} style={{ borderRadius: 999 }}>{v ? 'Aktif' : 'Pasif'}</Tag> },
    {
      title: '', width: 100, align: 'right',
      render: (_, row) => canEditUser(row) ? (
        <Space size={2}>
          <Button type="text" size="small" icon={<EditOutlined />} onClick={() => {
            setEditingUser(row);
            userForm.setFieldsValue({ ...row, password: undefined });
            setUserModal(true);
          }} />
          <Button type="text" size="small" danger icon={<DeleteOutlined />} onClick={() => Modal.confirm({
            title: `${row.fullName} silinsin mi?`, okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
            onOk: () => deleteUser.mutate(row.userId),
          })} />
        </Space>
      ) : <Tooltip title="SuperAdmin / SitePresident kullanıcıları yalnızca SuperAdmin düzenleyebilir."><Tag>Kısıtlı</Tag></Tooltip>,
    },
  ];

  const roleCards = (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', gap: 12, flexWrap: 'wrap', marginBottom: 14 }}>
        <Space wrap>
          <Tag icon={<TeamOutlined />} style={{ borderRadius: 999 }}>{number(users?.length)} kullanıcı</Tag>
          <Tag icon={<KeyOutlined />} style={{ borderRadius: 999 }}>{number(permissions?.length)} izin</Tag>
        </Space>
        <Button type="primary" icon={<PlusOutlined />} onClick={() => {
          setRoleEditor({ mode: 'create' });
          setRolePermissions([]);
          roleForm.resetFields();
        }}>
          Yeni Rol
        </Button>
      </div>

      {rolesLoading ? (
        <Card loading variant="borderless" />
      ) : (roles?.length ?? 0) === 0 ? (
        <Alert type="warning" showIcon message="Rol bulunamadı" description="Rol listesini görüntülemek için kullanıcı yönetimi yetkiniz olmalı." />
      ) : (
        <Row gutter={[16, 16]}>
          {(roles ?? []).map((role) => {
            const editable = canEditRole(role);
            const assignable = canAssignRole(role);
            return (
              <Col xs={24} md={12} xl={8} key={role.roleId}>
                <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, marginBottom: 6 }}>
                    <div style={{ display: 'flex', alignItems: 'center', gap: 8, minWidth: 0 }}>
                      <div style={{
                        width: 34, height: 34, borderRadius: 10, display: 'grid', placeItems: 'center',
                        background: role.isSystem ? '#ecfdf5' : '#eff6ff', color: role.isSystem ? '#0f766e' : '#1d4ed8',
                      }}>
                        <KeyOutlined />
                      </div>
                      <div style={{ minWidth: 0 }}>
                        <div style={{ fontWeight: 700, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{role.roleName}</div>
                        <div style={{ fontSize: 11, color: '#94a3b8' }}>{role.isSystem ? 'Sistem rolü' : 'Özel rol'}</div>
                      </div>
                    </div>
                    <Tag color="teal" style={{ borderRadius: 999 }}>{role.userCount} kullanıcı</Tag>
                  </div>

                  <div style={{ fontSize: 12, color: '#64748b', minHeight: 32 }}>{role.description ?? 'Açıklama yok'}</div>

                  <div style={{ marginTop: 8 }}>
                    <div className="tiny-label">KULLANICILAR</div>
                    <Space size={[4, 4]} wrap style={{ marginTop: 4, minHeight: 24 }}>
                      {role.users.slice(0, 4).map((member) => (
                        <Tag key={member.userId} style={{ borderRadius: 999, fontSize: 10.5 }}>{member.fullName}</Tag>
                      ))}
                      {role.users.length > 4 && <Tag style={{ borderRadius: 999, fontSize: 10.5 }}>+{role.users.length - 4}</Tag>}
                      {role.users.length === 0 && <span style={{ fontSize: 11.5, color: '#94a3b8' }}>Henüz kullanıcı atanmamış</span>}
                    </Space>
                  </div>

                  <div style={{ marginTop: 8 }}>
                    <div className="tiny-label">YETKİLER · {role.permissions.length}</div>
                    <div style={{ marginTop: 4, display: 'flex', flexWrap: 'wrap', gap: 4, minHeight: 26 }}>
                      {role.permissions.slice(0, 5).map((permission) => (
                        <Tag key={permission} style={{ fontSize: 10, borderRadius: 6 }}>{permission}</Tag>
                      ))}
                      {role.permissions.length > 5 && <Tag style={{ fontSize: 10, borderRadius: 6 }}>+{role.permissions.length - 5}</Tag>}
                    </div>
                  </div>

                  <Space style={{ marginTop: 14 }} wrap>
                    <Tooltip title={editable ? 'Yetkileri düzenle' : 'Sistem rollerini yalnızca SuperAdmin düzenleyebilir'}>
                      <Button size="small" icon={<KeyOutlined />} disabled={!editable} onClick={() => {
                        setRoleEditor({ mode: 'edit', role });
                        setRolePermissions(role.permissions);
                        roleForm.setFieldsValue({ roleName: role.roleName, description: role.description });
                      }}>
                        Yetkiler
                      </Button>
                    </Tooltip>
                    <Tooltip title={assignable ? 'Kullanıcı ata' : 'Bu rolü atama yetkiniz yok'}>
                      <Button size="small" icon={<UsergroupAddOutlined />} disabled={!assignable} onClick={() => {
                        setRoleUsersModal(role);
                        setSelectedRoleUserIds(role.users.map((member) => member.userId));
                      }}>
                        Kullanıcılar
                      </Button>
                    </Tooltip>
                    {!role.isSystem && (
                      <Button size="small" danger icon={<DeleteOutlined />} disabled={role.userCount > 0}
                        onClick={() => Modal.confirm({
                          title: `${role.roleName} rolü silinsin mi?`,
                          okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                          onOk: () => deleteRole.mutate(role.roleId),
                        })} />
                    )}
                  </Space>
                </Card>
              </Col>
            );
          })}
        </Row>
      )}
    </div>
  );

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<SettingOutlined />}
        title="Sistem Ayarları"
        subtitle="Site bilgileri, bloklar, kullanıcılar ve rol tanımları"
        extra={<Button icon={<ReloadOutlined />} onClick={() => { refetchBlocks(); refetchUsers(); }}>Yenile</Button>}
      />

      <Card variant="borderless" styles={{ body: { padding: 16 } }}>
        <Tabs activeKey={tab} onChange={setTab} items={[
          {
            key: 'site', label: 'Site Bilgileri',
            children: (
              <div>
                <Row gutter={16}>
                  <Col xs={24} lg={8}>
                    <Card size="small" variant="borderless" style={{ background: '#f8fbfa' }} loading={siteLoading}>
                      <Descriptions column={1} size="small" items={[
                        { key: 'name', label: 'Site', children: site?.name },
                        { key: 'code', label: 'Kod', children: <Tag>{site?.code}</Tag> },
                        { key: 'villa', label: 'Villa', children: `${number(site?.villaCount)} villa · ${number(site?.blockCount)} blok` },
                        { key: 'manager', label: 'Yönetici', children: site?.managerName ?? '-' },
                        { key: 'status', label: 'Durum', children: <Tag color={site?.isActive ? 'green' : 'default'}>{site?.isActive ? 'Aktif' : 'Pasif'}</Tag> },
                      ]} />
                    </Card>
                  </Col>
                  <Col xs={24} lg={16}>
                    <Form form={siteForm} layout="vertical" onFinish={(values) => saveSite.mutate(values)}>
                      <Row gutter={12}>
                        <Col span={12}><Form.Item name="name" label="Site Adı" rules={[{ required: true }]}><Input /></Form.Item></Col>
                        <Col span={12}><Form.Item name="managerName" label="Site Yöneticisi"><Input /></Form.Item></Col>
                      </Row>
                      <Row gutter={12}>
                        <Col span={8}>
                          <Form.Item name="city" label="İl" rules={[{ required: true, message: 'İl seçin.' }]}>
                            <Select
                              showSearch
                              optionFilterProp="label"
                              placeholder="İl seçin"
                              options={TURKEY_PROVINCES.map((province) => ({ value: province.name, label: province.name }))}
                              onChange={(value) => {
                                const province = TURKEY_PROVINCES.find((item) => item.name === value);
                                siteForm.setFieldsValue({
                                  city: value,
                                  district: undefined,
                                  latitude: province?.latitude,
                                  longitude: province?.longitude,
                                });
                              }}
                            />
                          </Form.Item>
                        </Col>
                        <Col span={8}>
                          <Form.Item name="district" label="İlçe">
                            <Select
                              showSearch
                              allowClear
                              optionFilterProp="label"
                              placeholder={selectedProvince ? 'İlçe seçin' : 'Önce il seçin'}
                              disabled={!selectedProvince}
                              options={(selectedProvince?.districts ?? []).map((district) => ({ value: district, label: district }))}
                              onChange={(value) => {
                                siteForm.setFieldValue('district', value);
                                if (value && selectedCity) geocode.mutate(`${value}, ${selectedCity}, Türkiye`);
                              }}
                            />
                          </Form.Item>
                        </Col>
                        <Col span={8}><Form.Item name="phone" label="Telefon"><Input /></Form.Item></Col>
                      </Row>
                      <Row gutter={12}>
                        <Col span={8}><Form.Item name="latitude" label="Enlem"><InputNumber min={-90} max={90} step={0.000001} style={{ width: '100%' }} /></Form.Item></Col>
                        <Col span={8}><Form.Item name="longitude" label="Boylam"><InputNumber min={-180} max={180} step={0.000001} style={{ width: '100%' }} /></Form.Item></Col>
                        <Col span={8}>
                          <Button icon={<EnvironmentOutlined />} block style={{ marginTop: 30 }} onClick={() => setLocationOpen(true)}>
                            Haritadan Seç
                          </Button>
                        </Col>
                      </Row>
                      <div style={{ fontSize: 11.5, color: '#94a3b8', marginTop: -8, marginBottom: 12 }}>
                        İl/ilçe seçimi koordinatları otomatik doldurur; hassas konum için haritayı kullanabilirsiniz.
                      </div>
                      <Form.Item name="address" label="Adres"><Input.TextArea rows={2} /></Form.Item>
                      <Row gutter={12}>
                        <Col span={12}><Form.Item name="email" label="E-posta"><Input /></Form.Item></Col>
                        <Col span={12}><Form.Item name="isActive" label="Site Aktif" valuePropName="checked"><Switch /></Form.Item></Col>
                      </Row>
                      {hasPermission('settings.manage') && (
                        <Button type="primary" htmlType="submit" loading={saveSite.isPending}>Kaydet</Button>
                      )}
                    </Form>
                  </Col>
                </Row>
              </div>
            ),
          },
          ...(hasPermission('settings.manage') ? [{
            key: 'branding',
            label: 'Marka / Giriş Ekranı',
            children: (
              <div>
                <Row gutter={[20, 20]}>
                  <Col xs={24} lg={14}>
                    <Form form={brandingForm} layout="vertical" onFinish={(values) => saveBranding.mutate(values)}>
                      <Row gutter={12}>
                        <Col span={12}>
                          <Form.Item name="primaryColor" label="Ana Renk">
                            <Input type="color" style={{ width: '100%', height: 38, padding: 3 }} />
                          </Form.Item>
                        </Col>
                        <Col span={12}>
                          <Form.Item name="accentColor" label="Vurgu Rengi">
                            <Input type="color" style={{ width: '100%', height: 38, padding: 3 }} />
                          </Form.Item>
                        </Col>
                      </Row>
                      <Form.Item name="tagline" label="Slogan">
                        <Input maxLength={250} placeholder="Örn. From Vision to Delivery" />
                      </Form.Item>
                      <Form.Item name="loginTitle" label="Giriş Ekranı Başlığı">
                        <Input maxLength={300} />
                      </Form.Item>
                      <Form.Item name="loginSubtitle" label="Giriş Açıklaması">
                        <Input.TextArea rows={3} maxLength={500} />
                      </Form.Item>
                      <Form.Item name="welcomeText" label="Karşılama Metni">
                        <Input maxLength={500} />
                      </Form.Item>
                      <Row gutter={12}>
                        <Col span={12}><Form.Item name="supportEmail" label="Destek E-posta"><Input /></Form.Item></Col>
                        <Col span={12}><Form.Item name="supportPhone" label="Destek Telefon"><Input /></Form.Item></Col>
                      </Row>
                      <Form.Item name="address" label="Adres"><Input.TextArea rows={2} /></Form.Item>
                      <Form.Item name="websiteUrl" label="Web Sitesi"><Input placeholder="https://..." /></Form.Item>
                      <Button type="primary" htmlType="submit" icon={<BgColorsOutlined />} loading={saveBranding.isPending}>
                        Marka Ayarlarını Kaydet
                      </Button>
                    </Form>

                    <Row gutter={[12, 12]} style={{ marginTop: 18 }}>
                      <Col xs={24} md={12}>
                        <Card size="small" title={<Space size={6}><PictureOutlined />Logo</Space>} styles={{ body: { padding: 14 } }}>
                          <div className="branding-image-box">
                            {branding?.logoUrl ? (
                              <img src={branding.logoUrl} alt="Site logosu" className="branding-logo-preview" />
                            ) : (
                              <div style={{ fontSize: 12, color: '#94a3b8' }}>Logo yüklenmemiş</div>
                            )}
                          </div>
                          <Space style={{ marginTop: 10 }} wrap>
                            <Upload
                              accept="image/png,image/jpeg,image/webp,image/svg+xml"
                              showUploadList={false}
                              beforeUpload={(file) => { uploadBrandingImage.mutate({ kind: 'logo', file }); return false; }}
                            >
                              <Button size="small" icon={<UploadOutlined />} loading={uploadBrandingImage.isPending}>
                                Logo Yükle
                              </Button>
                            </Upload>
                            <Button size="small" danger disabled={!branding?.logoUrl}
                              onClick={() => deleteBrandingImage.mutate('logo')}>
                              Kaldır
                            </Button>
                          </Space>
                        </Card>
                      </Col>
                      <Col xs={24} md={12}>
                        <Card size="small" title={<Space size={6}><PictureOutlined />Kapak Görseli</Space>} styles={{ body: { padding: 14 } }}>
                          <div className="branding-image-box">
                            <img src={branding?.heroUrl ?? '/login-hero.svg'} alt="Giriş kapak görseli" className="branding-hero-preview" />
                          </div>
                          <Space style={{ marginTop: 10 }} wrap>
                            <Upload
                              accept="image/png,image/jpeg,image/webp"
                              showUploadList={false}
                              beforeUpload={(file) => { uploadBrandingImage.mutate({ kind: 'hero', file }); return false; }}
                            >
                              <Button size="small" icon={<UploadOutlined />} loading={uploadBrandingImage.isPending}>
                                Kapak Yükle
                              </Button>
                            </Upload>
                            <Button size="small" danger disabled={!branding?.heroUrl}
                              onClick={() => deleteBrandingImage.mutate('hero')}>
                              Kaldır
                            </Button>
                          </Space>
                        </Card>
                      </Col>
                    </Row>
                  </Col>

                  <Col xs={24} lg={10}>
                    <div className="tiny-label" style={{ marginBottom: 8 }}>GİRİŞ EKRANI ÖNİZLEMESİ</div>
                    <div
                      className="branding-preview"
                      style={{
                        backgroundImage: `linear-gradient(135deg, ${previewPrimary}f2 0%, ${previewPrimary}d9 45%, ${previewAccent}b3 100%), url(${branding?.heroUrl ?? '/login-hero.svg'})`,
                      }}
                    >
                      <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginBottom: 22 }}>
                        {branding?.logoUrl ? (
                          <img src={branding.logoUrl} alt="Logo" className="branding-preview-logo" />
                        ) : (
                          <div className="branding-preview-badge">{(site?.name ?? 'VS').split(' ').map((p) => p[0]).slice(0, 2).join('')}</div>
                        )}
                        <div>
                          <div style={{ fontWeight: 700 }}>{site?.name ?? branding?.name}</div>
                          <div style={{ fontSize: 10, letterSpacing: '0.12em', color: 'rgba(255,255,255,0.85)' }}>
                            {(previewTagline || 'Slogan').toUpperCase()}
                          </div>
                        </div>
                      </div>
                      <div style={{ fontSize: 19, fontWeight: 800, lineHeight: 1.25, maxWidth: 300 }}>
                        {previewTitle || 'Giriş ekranı başlığı'}
                      </div>
                      <div style={{ fontSize: 12, color: 'rgba(255,255,255,0.85)', marginTop: 8, maxWidth: 300 }}>
                        {branding?.loginSubtitle ?? 'Giriş açıklaması burada görünür.'}
                      </div>
                      <div style={{ display: 'flex', gap: 22, marginTop: 24 }}>
                        <div><b style={{ fontSize: 18 }}>{site?.villaCount ?? 0}</b><div style={{ fontSize: 9.5 }}>VİLLA</div></div>
                        <div><b style={{ fontSize: 18 }}>{site?.blockCount ?? 0}</b><div style={{ fontSize: 9.5 }}>BLOK</div></div>
                        <div><b style={{ fontSize: 18 }}>7/24</b><div style={{ fontSize: 9.5 }}>ERİŞİM</div></div>
                      </div>
                      <div style={{ marginTop: 22, background: 'rgba(255,255,255,0.95)', borderRadius: 12, padding: 12, color: '#0f172a', maxWidth: 260 }}>
                        <div style={{ fontSize: 10.5, fontWeight: 700, color: '#64748b' }}>OTURUM AÇIN</div>
                        <div style={{ height: 10, background: '#f1f5f5', borderRadius: 4, marginTop: 8 }} />
                        <div style={{ height: 10, background: '#f1f5f5', borderRadius: 4, marginTop: 6 }} />
                        <div style={{ height: 22, background: previewPrimary, borderRadius: 6, marginTop: 10 }} />
                      </div>
                    </div>

                    <Card size="small" style={{ marginTop: 14, borderRadius: 12, background: '#f8fbfa' }}>
                      <div style={{ fontSize: 12.5, color: '#47615e', lineHeight: 1.7 }}>
                        <b>Parametrik marka:</b> Bu ayarlar yalnızca seçili siteyi etkiler. Her site kendi logosu,
                        kapak görseli, rengi ve giriş metinleriyle yayınlanabilir. Giriş ekranındaki site seçicisi
                        aktif siteleri listeler; alt alan adı (ör. <code>marmara.villasite360.com</code>) veya
                        <code>?site=MARMARA</code> ile de doğrudan açılabilir.
                      </div>
                    </Card>
                  </Col>
                </Row>
              </div>
            ),
          }] : []),
          {
            key: 'blocks', label: 'Bloklar',
            children: (
              <div>
                <div style={{ display: 'flex', justifyContent: 'flex-end', marginBottom: 12 }}>
                  <Button type="primary" icon={<PlusOutlined />} onClick={() => { setEditingBlock(null); blockForm.resetFields(); setBlockModal(true); }}>Yeni Blok</Button>
                </div>
                <Table rowKey="blockId" loading={blocksLoading} dataSource={blocks ?? []} columns={blockColumns} size="middle"
                  pagination={false} />
              </div>
            ),
          },
          {
            key: 'users', label: 'Kullanıcılar',
            children: (
              <div>
                <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 12, gap: 8, flexWrap: 'wrap' }}>
                  <Space>
                    <Tag icon={<TeamOutlined />} style={{ borderRadius: 999 }}>{number(users?.length)} kullanıcı</Tag>
                  </Space>
                  {hasPermission('users.manage') && (
                    <Button type="primary" icon={<UserOutlined />} onClick={() => {
                      setEditingUser(null); userForm.resetFields(); userForm.setFieldsValue({ roles: ['SiteManager'], isActive: true }); setUserModal(true);
                    }}>Yeni Kullanıcı</Button>
                  )}
                </div>
                <Table rowKey="userId" loading={usersLoading} dataSource={users ?? []} columns={userColumns} size="middle"
                  scroll={{ x: 900 }} pagination={{ pageSize: 20, showSizeChanger: false }} />
              </div>
            ),
          },
          { key: 'roles', label: 'Roller ve Yetkiler', children: roleCards },
        ].filter((item) => ['site', 'branding', 'blocks'].includes(String(item.key))
          ? hasPermission('settings.manage')
          : canManageUsers)} />
      </Card>

      <Modal open={blockModal} title={editingBlock ? 'Blok Düzenle' : 'Yeni Blok'} onCancel={() => { setBlockModal(false); setEditingBlock(null); }}
        onOk={() => blockForm.submit()} okText="Kaydet" cancelText="Vazgeç" confirmLoading={saveBlock.isPending} destroyOnHidden>
        <Form form={blockForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => saveBlock.mutate(values)}>
          <Form.Item name="name" label="Blok Adı" rules={[{ required: true, message: 'Blok adı zorunludur.' }]}><Input /></Form.Item>
          <Form.Item name="description" label="Açıklama"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>

      <Modal open={userModal} title={editingUser ? 'Kullanıcı Düzenle' : 'Yeni Kullanıcı'} onCancel={() => { setUserModal(false); setEditingUser(null); }}
        onOk={() => userForm.submit()} okText="Kaydet" cancelText="Vazgeç" confirmLoading={saveUser.isPending} destroyOnHidden width={620}>
        <Form form={userForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => saveUser.mutate(values)}>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="fullName" label="Ad Soyad" rules={[{ required: true }]}><Input /></Form.Item></Col>
            <Col span={12}><Form.Item name="userName" label="Kullanıcı Adı" rules={[{ required: true }]}><Input /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="email" label="E-posta" rules={[{ required: true, type: 'email' }]}><Input /></Form.Item></Col>
            <Col span={12}><Form.Item name="phone" label="Telefon"><Input /></Form.Item></Col>
          </Row>
          {editingUser ? (
            <Form.Item name="password" label="Yeni Parola (opsiyonel)"
              rules={[{ min: 6, message: 'En az 6 karakter.' }]}
              extra="Boş bırakırsanız mevcut parola korunur.">
              <Input.Password placeholder="••••••••" />
            </Form.Item>
          ) : (
            <Form.Item name="password" label="Parola" rules={[{ required: true, min: 6, message: 'En az 6 karakter.' }]}>
              <Input.Password />
            </Form.Item>
          )}
          <Form.Item name="roles" label="Roller" rules={[{ required: true, message: 'En az bir rol seçin.' }]}
            extra="Kullanıcının giriş sonrası göreceği menü ve paneller bu rollere bağlıdır.">
            <Select mode="multiple" options={(roles ?? []).filter(canAssignRole).map((r) => ({ value: r.roleName, label: r.roleName }))} />
          </Form.Item>
          <Form.Item name="villaId" label="Villa (sakin portalı için)">
            <Select allowClear showSearch optionFilterProp="label" options={(villas ?? []).map((v) => ({ value: v.villaId, label: v.villaNo }))} />
          </Form.Item>
          <Form.Item name="isActive" label="Aktif" valuePropName="checked"><Switch /></Form.Item>
        </Form>
      </Modal>

      <Modal
        open={!!roleEditor}
        title={roleEditor?.mode === 'edit' ? `Rol Yetkileri · ${roleEditor.role?.roleName}` : 'Yeni Rol'}
        onCancel={() => setRoleEditor(null)}
        onOk={() => roleForm.submit()}
        okText="Kaydet"
        cancelText="Vazgeç"
        confirmLoading={saveRole.isPending}
        destroyOnHidden
        width={820}
      >
        <Form form={roleForm} layout="vertical" style={{ marginTop: 12 }}
          onFinish={(values) => saveRole.mutate({ roleName: values.roleName, description: values.description })}>
          <Row gutter={12}>
            <Col span={10}>
              <Form.Item name="roleName" label="Rol Adı" rules={[{ required: true, message: 'Rol adı zorunludur.' }]}>
                <Input disabled={roleEditor?.role?.isSystem} />
              </Form.Item>
            </Col>
            <Col span={14}>
              <Form.Item name="description" label="Açıklama">
                <Input placeholder="Bu rolün kapsamı" />
              </Form.Item>
            </Col>
          </Row>

          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 6 }}>
            <b style={{ fontSize: 13 }}>Yetkiler</b>
            <Tag color="teal" style={{ borderRadius: 999 }}>{rolePermissions.length} seçili</Tag>
          </div>
          <Alert
            type="info"
            showIcon
            style={{ marginBottom: 10 }}
            message="Her rol yalnızca işaretlenen menü ve panellere erişir. Değişiklikler kaydedildiğinde oturumunuz yenilenir."
          />

          <div style={{ maxHeight: 420, overflow: 'auto', paddingRight: 4 }}>
            {assignableGroups.map(([group, items]) => {
              const codes = items.map((permission) => permission.code);
              const allSelected = codes.every((code) => rolePermissions.includes(code));
              const someSelected = codes.some((code) => rolePermissions.includes(code));
              return (
                <div className="permission-group" key={group}>
                  <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 6 }}>
                    <Checkbox
                      checked={allSelected}
                      indeterminate={someSelected && !allSelected}
                      onChange={(event) => {
                        setRolePermissions((previous) => {
                          const next = new Set(previous);
                          if (event.target.checked) codes.forEach((code) => next.add(code));
                          else codes.forEach((code) => next.delete(code));
                          return [...next];
                        });
                      }}
                    >
                      <b>{group}</b>
                    </Checkbox>
                    <Tag style={{ borderRadius: 999, fontSize: 10.5 }}>{codes.length}</Tag>
                  </div>
                  <div className="permission-grid">
                    {items.map((permission) => (
                      <Checkbox
                        key={permission.code}
                        checked={rolePermissions.includes(permission.code)}
                        onChange={(event) => {
                          setRolePermissions((previous) => event.target.checked
                            ? [...new Set([...previous, permission.code])]
                            : previous.filter((code) => code !== permission.code));
                        }}
                      >
                        {permission.name}
                      </Checkbox>
                    ))}
                  </div>
                </div>
              );
            })}
          </div>
        </Form>
      </Modal>

      <Modal
        open={!!roleUsersModal}
        title={roleUsersModal ? `${roleUsersModal.roleName} · Kullanıcı Atamaları` : 'Kullanıcı Atamaları'}
        onCancel={() => setRoleUsersModal(null)}
        onOk={() => saveRoleUsers.mutate()}
        okText="Atamaları Kaydet"
        cancelText="Vazgeç"
        confirmLoading={saveRoleUsers.isPending}
        destroyOnHidden
        width={560}
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 12 }}
          message="Bu role atanacak kullanıcıları seçin"
          description="Kullanıcıların giriş sonrası göreceği menü ve paneller, rollerine bağlı izinlerle belirlenir."
        />
        <Checkbox
          checked={(users?.length ?? 0) > 0 && selectedRoleUserIds.length === (users?.length ?? 0)}
          indeterminate={selectedRoleUserIds.length > 0 && selectedRoleUserIds.length < (users?.length ?? 0)}
          onChange={(event) => setSelectedRoleUserIds(event.target.checked ? (users ?? []).map((item) => item.userId) : [])}
        >
          Tüm kullanıcıları seç ({users?.length ?? 0})
        </Checkbox>
        <div style={{ marginTop: 10, maxHeight: 380, overflow: 'auto' }}>
          {(users ?? []).map((item) => (
            <div className="role-user-row" key={item.userId}>
              <Checkbox
                checked={selectedRoleUserIds.includes(item.userId)}
                onChange={(event) => setSelectedRoleUserIds((previous) => event.target.checked
                  ? [...new Set([...previous, item.userId])]
                  : previous.filter((id) => id !== item.userId))}
              >
                <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
                  <b style={{ fontSize: 12.5 }}>{item.fullName}</b>
                  <span style={{ fontSize: 11.5, color: '#94a3b8' }}>{item.email}</span>
                  {item.roles.map((role) => <Tag key={role} style={{ borderRadius: 999, fontSize: 10 }}>{role}</Tag>)}
                </div>
              </Checkbox>
            </div>
          ))}
        </div>
      </Modal>

      <LocationPicker
        open={locationOpen}
        initialLat={typeof currentLat === 'number' ? currentLat : undefined}
        initialLng={typeof currentLng === 'number' ? currentLng : undefined}
        onClose={() => setLocationOpen(false)}
        onApply={(lat, lng) => {
          siteForm.setFieldsValue({
            latitude: Number(lat.toFixed(6)),
            longitude: Number(lng.toFixed(6)),
          });
          setLocationOpen(false);
          messageApi.success('Konum haritadan güncellendi. Kaydetmeyi unutmayın.');
        }}
      />
    </div>
  );
}
