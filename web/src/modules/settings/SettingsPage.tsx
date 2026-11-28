import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, Col, Descriptions, Form, Input, InputNumber, Modal, Row, Select, Space, Switch, Table, Tabs, Tag, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { DeleteOutlined, EditOutlined, PlusOutlined, ReloadOutlined, SettingOutlined, TeamOutlined, UserOutlined } from '@ant-design/icons';
import { settingsApi, villaApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader } from '../../components/ui';
import { dateTime, number } from '../../utils/format';
import type { AppUser, BlockDetail } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function SettingsPage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();
  const [tab, setTab] = useState('site');
  const [blockModal, setBlockModal] = useState(false);
  const [editingBlock, setEditingBlock] = useState<BlockDetail | null>(null);
  const [userModal, setUserModal] = useState(false);
  const [editingUser, setEditingUser] = useState<AppUser | null>(null);
  const [blockForm] = Form.useForm();
  const [userForm] = Form.useForm();
  const [siteForm] = Form.useForm();

  const { data: site, isLoading: siteLoading } = useQuery({ queryKey: ['settings-site'], queryFn: settingsApi.site });
  const { data: blocks, isLoading: blocksLoading, refetch: refetchBlocks } = useQuery({ queryKey: ['settings-blocks'], queryFn: settingsApi.blocks });
  const { data: users, isLoading: usersLoading, refetch: refetchUsers } = useQuery({ queryKey: ['settings-users'], queryFn: settingsApi.users });
  const { data: roles } = useQuery({ queryKey: ['settings-roles'], queryFn: settingsApi.roles });
  const { data: villas } = useQuery({ queryKey: ['villa-lookup-all'], queryFn: () => villaApi.lookup() });

  useEffect(() => {
    if (site) siteForm.setFieldsValue({ ...site });
  }, [site, siteForm]);

  const saveSite = useMutation({
    mutationFn: (values: Record<string, unknown>) => settingsApi.updateSite(values),
    onSuccess: () => {
      messageApi.success('Site bilgileri güncellendi.');
      queryClient.invalidateQueries({ queryKey: ['settings-site'] });
      queryClient.invalidateQueries({ queryKey: ['settings-blocks'] });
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

  const saveUser = useMutation({
    mutationFn: (values: Record<string, unknown>) => editingUser ? settingsApi.updateUser(editingUser.userId, values) : settingsApi.createUser(values),
    onSuccess: () => { messageApi.success(editingUser ? 'Kullanıcı güncellendi.' : 'Kullanıcı oluşturuldu.'); setUserModal(false); setEditingUser(null); userForm.resetFields(); refetchUsers(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteUser = useMutation({
    mutationFn: (id: number) => settingsApi.deleteUser(id),
    onSuccess: () => { messageApi.success('Kullanıcı pasife alındı.'); refetchUsers(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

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
      render: (_, row) => (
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
      ),
    },
  ];

  const roleCards = (
    <Row gutter={[16, 16]}>
      {(roles ?? []).map((role) => (
        <Col xs={24} md={12} xl={8} key={role.roleId}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
              <div style={{ fontWeight: 700 }}>{role.roleName}</div>
              <Tag color="teal" style={{ borderRadius: 999 }}>{role.userCount} kullanıcı</Tag>
            </div>
            <div style={{ fontSize: 12, color: '#64748b' }}>{role.permissions.length} izin tanımlı</div>
            <div style={{ marginTop: 10, display: 'flex', flexWrap: 'wrap', gap: 4 }}>
              {role.permissions.slice(0, 6).map((permission) => (
                <Tag key={permission} style={{ fontSize: 10.5, borderRadius: 6 }}>{permission}</Tag>
              ))}
              {role.permissions.length > 6 && <Tag style={{ fontSize: 10.5, borderRadius: 6 }}>+{role.permissions.length - 6}</Tag>}
            </div>
          </Card>
        </Col>
      ))}
    </Row>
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
                        <Col span={8}><Form.Item name="city" label="İl"><Input /></Form.Item></Col>
                        <Col span={8}><Form.Item name="district" label="İlçe"><Input /></Form.Item></Col>
                        <Col span={8}><Form.Item name="phone" label="Telefon"><Input /></Form.Item></Col>
                      </Row>
                      <Row gutter={12}>
                        <Col span={8}><Form.Item name="latitude" label="Enlem (hava durumu)"><InputNumber min={-90} max={90} step={0.0001} style={{ width: '100%' }} /></Form.Item></Col>
                        <Col span={8}><Form.Item name="longitude" label="Boylam"><InputNumber min={-180} max={180} step={0.0001} style={{ width: '100%' }} /></Form.Item></Col>
                        <Col span={8}><div style={{ fontSize: 11.5, color: '#94a3b8', marginTop: 30 }}>Hava durumu bu koordinatlara göre alınır.</div></Col>
                      </Row>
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
        ]} />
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
          {!editingUser && (
            <Form.Item name="password" label="Parola" rules={[{ required: true, min: 6, message: 'En az 6 karakter.' }]}>
              <Input.Password />
            </Form.Item>
          )}
          <Form.Item name="roles" label="Roller" rules={[{ required: true, message: 'En az bir rol seçin.' }]}>
            <Select mode="multiple" options={(roles ?? []).map((r) => ({ value: r.roleName, label: r.roleName }))} />
          </Form.Item>
          <Form.Item name="villaId" label="Villa (sakin portalı için)">
            <Select allowClear showSearch optionFilterProp="label" options={(villas ?? []).map((v) => ({ value: v.villaId, label: v.villaNo }))} />
          </Form.Item>
          <Form.Item name="isActive" label="Aktif" valuePropName="checked"><Switch /></Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
