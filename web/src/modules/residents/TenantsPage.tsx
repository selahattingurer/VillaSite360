import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Button, Card, Col, Descriptions, Drawer, Form, Input, Modal, Row, Space, Switch, Table, Tag, Tooltip, message } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { DeleteOutlined, EditOutlined, EyeOutlined, PlusOutlined, ReloadOutlined, UserOutlined } from '@ant-design/icons';
import { useSearchParams } from 'react-router-dom';
import { tenantApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { BalanceTag, PageHeader } from '../../components/ui';
import { date, money, number } from '../../utils/format';
import type { TenantListItem } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function TenantsPage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();
  const [searchParams, setSearchParams] = useSearchParams();

  const [search, setSearch] = useState('');
  const [onlyActive, setOnlyActive] = useState<boolean | undefined>(true);
  const [pagination, setPagination] = useState({ page: 1, pageSize: 20 });
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<TenantListItem | null>(null);
  const [detailId, setDetailId] = useState<number | null>(searchParams.get('open') ? Number(searchParams.get('open')) : null);
  const [form] = Form.useForm();

  useEffect(() => {
    const open = searchParams.get('open');
    if (open) setDetailId(Number(open));
  }, [searchParams]);

  const params = { page: pagination.page, pageSize: pagination.pageSize, search: search || undefined, isActive: onlyActive };
  const { data, isLoading, isFetching, refetch } = useQuery({ queryKey: ['tenants', params], queryFn: () => tenantApi.list(params) });

  const { data: detail, isLoading: detailLoading } = useQuery({
    queryKey: ['tenant', detailId], queryFn: () => tenantApi.get(detailId!), enabled: !!detailId,
  });

  const saveMutation = useMutation({
    mutationFn: (values: Record<string, unknown>) => editing ? tenantApi.update(editing.tenantId, values) : tenantApi.create(values),
    onSuccess: () => {
      messageApi.success(editing ? 'Kiracı güncellendi.' : 'Kiracı oluşturuldu.');
      setModalOpen(false); setEditing(null); form.resetFields();
      queryClient.invalidateQueries({ queryKey: ['tenants'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => tenantApi.remove(id),
    onSuccess: () => { messageApi.success('Kiracı silindi.'); queryClient.invalidateQueries({ queryKey: ['tenants'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const columns: ColumnsType<TenantListItem> = [
    {
      title: 'Kiracı', dataIndex: 'fullName',
      render: (v, row) => (
        <div>
          <Button type="link" style={{ padding: 0, fontWeight: 600 }} onClick={() => setDetailId(row.tenantId)}>{v}</Button>
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{row.email ?? '-'}</div>
        </div>
      ),
    },
    { title: 'Telefon', dataIndex: 'phone', width: 150 },
    {
      title: 'Villalar', dataIndex: 'villaNos', width: 170,
      render: (v: string) => v ? v.split(', ').map((no) => <Tag key={no} style={{ borderRadius: 6, marginBottom: 2 }}>{no}</Tag>) : <span className="muted">-</span>,
    },
    { title: 'Aktif Kira Başlangıcı', dataIndex: 'activeSince', width: 150, render: (v) => date(v) },
    { title: 'Bakiye', dataIndex: 'balance', width: 150, align: 'right', render: (v: number) => <BalanceTag balance={v} /> },
    { title: 'Durum', dataIndex: 'isActive', width: 90, align: 'center', render: (v: boolean) => <Tag color={v ? 'green' : 'default'} style={{ borderRadius: 999 }}>{v ? 'Aktif' : 'Pasif'}</Tag> },
    {
      title: '', width: 100, align: 'right',
      render: (_, row) => (
        <Space size={2}>
          <Tooltip title="Detay"><Button size="small" type="text" icon={<EyeOutlined />} onClick={() => setDetailId(row.tenantId)} /></Tooltip>
          {hasPermission('tenants.write') && (
            <>
              <Tooltip title="Düzenle"><Button size="small" type="text" icon={<EditOutlined />} onClick={() => {
                setEditing(row); form.setFieldsValue({ ...row }); setModalOpen(true);
              }} /></Tooltip>
              <Tooltip title="Sil"><Button size="small" type="text" danger icon={<DeleteOutlined />} onClick={() => Modal.confirm({
                title: `${row.fullName} silinsin mi?`,
                content: 'Aktif kira ilişkisi bulunan kiracılar silinemez.',
                okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                onOk: () => deleteMutation.mutate(row.tenantId),
              })} /></Tooltip>
            </>
          )}
        </Space>
      ),
    },
  ];

  return (
    <div>
      {contextHolder}
      <PageHeader icon={<UserOutlined />} title="Kiracı Yönetimi" subtitle={`${number(data?.totalCount)} kiracı kaydı`}
        extra={
          <Space>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('tenants.write') && (
              <Button type="primary" icon={<PlusOutlined />} onClick={() => { setEditing(null); form.resetFields(); setModalOpen(true); }}>Yeni Kiracı</Button>
            )}
          </Space>
        } />

      <Card variant="borderless" style={{ marginBottom: 16 }} styles={{ body: { padding: 16 } }}>
        <Space wrap>
          <Input.Search allowClear placeholder="Ad, telefon veya villa no ara..." style={{ width: 340 }}
            value={search} onChange={(e) => setSearch(e.target.value)}
            onSearch={(value) => { setSearch(value); setPagination((p) => ({ ...p, page: 1 })); }} />
          <Space size={6}>
            <Switch size="small" checked={onlyActive !== false}
              onChange={(checked) => { setOnlyActive(checked ? true : undefined); setPagination((p) => ({ ...p, page: 1 })); }} />
            <span style={{ fontSize: 13, color: '#64748b' }}>Sadece aktifler</span>
          </Space>
        </Space>
      </Card>

      <Card variant="borderless" styles={{ body: { padding: 0 } }}>
        <Table rowKey="tenantId" loading={isLoading} dataSource={data?.items ?? []} columns={columns} size="middle"
          scroll={{ x: 950 }}
          pagination={{
            current: data?.page ?? 1, pageSize: data?.pageSize ?? 20, total: data?.totalCount ?? 0,
            showSizeChanger: true, showTotal: (total) => `${number(total)} kayıt`,
            onChange: (page, pageSize) => setPagination({ page, pageSize }),
          }} />
      </Card>

      <Drawer open={!!detailId} onClose={() => { setDetailId(null); const next = new URLSearchParams(searchParams); next.delete('open'); setSearchParams(next); }}
        title="Kiracı Kartı" width={600} loading={detailLoading}>
        {detail && (
          <div>
            <Space style={{ marginBottom: 16 }}>
              <div style={{ width: 52, height: 52, borderRadius: 16, background: '#e0f2fe', color: '#0369a1', display: 'grid', placeItems: 'center', fontWeight: 800 }}>
                {String(detail.fullName ?? '').split(' ').map((p) => p[0]).slice(0, 2).join('')}
              </div>
              <div>
                <div style={{ fontSize: 18, fontWeight: 700 }}>{String(detail.fullName ?? '')}</div>
                <Tag color={detail.isActive ? 'green' : 'default'} style={{ borderRadius: 999 }}>{detail.isActive ? 'Aktif' : 'Pasif'}</Tag>
              </div>
            </Space>

            <Row gutter={16} style={{ marginBottom: 16 }}>
              <Col span={24}>
                <Card size="small" style={{ borderRadius: 12 }}>
                  <div className="tiny-label">Cari Bakiye</div>
                  <div style={{ fontSize: 20, fontWeight: 700, color: Number(detail.balance) > 0 ? '#b91c1c' : '#15803d' }}>{money(Number(detail.balance))}</div>
                </Card>
              </Col>
            </Row>

            <Descriptions column={1} size="small" bordered
              items={[
                { key: 'phone', label: 'Telefon', children: String(detail.phone ?? '-') },
                { key: 'email', label: 'E-posta', children: String(detail.email ?? '-') },
                { key: 'tc', label: 'Kimlik No', children: String(detail.identityNumber ?? '-') },
                { key: 'notes', label: 'Notlar', children: String(detail.notes ?? '-') },
              ]} />

            <div style={{ marginTop: 20, marginBottom: 8, fontWeight: 700 }}>Kira Dönemleri</div>
            <Table
              rowKey="villaTenantId"
              size="small"
              pagination={false}
              dataSource={(detail.villas as { villaTenantId: number; villaNo: string; blockName?: string; rentAmount?: number; startDate: string; endDate?: string; isActive: boolean }[]) ?? []}
              columns={[
                { title: 'Villa', dataIndex: 'villaNo' },
                { title: 'Blok', dataIndex: 'blockName' },
                { title: 'Kira', dataIndex: 'rentAmount', align: 'right', render: (v) => v ? money(Number(v)) : '-' },
                { title: 'Dönem', render: (_, row) => `${date(row.startDate)} - ${row.endDate ? date(row.endDate) : 'devam'}` },
                { title: 'Durum', dataIndex: 'isActive', render: (v) => <Tag color={v ? 'green' : 'default'} style={{ borderRadius: 999 }}>{v ? 'Aktif' : 'Geçmiş'}</Tag> },
              ]}
            />
          </div>
        )}
      </Drawer>

      <Modal open={modalOpen} title={editing ? 'Kiracı Düzenle' : 'Yeni Kiracı'}
        onCancel={() => { setModalOpen(false); setEditing(null); }} onOk={() => form.submit()}
        okText={editing ? 'Güncelle' : 'Oluştur'} cancelText="Vazgeç" confirmLoading={saveMutation.isPending} destroyOnHidden width={560}>
        <Form form={form} layout="vertical" onFinish={(values) => saveMutation.mutate(values)} style={{ marginTop: 12 }}>
          <Form.Item name="fullName" label="Ad Soyad" rules={[{ required: true, message: 'Ad soyad zorunludur.' }]}><Input /></Form.Item>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="phone" label="Telefon"><Input /></Form.Item></Col>
            <Col span={12}><Form.Item name="email" label="E-posta"><Input /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="identityNumber" label="Kimlik No"><Input /></Form.Item></Col>
            <Col span={12}><Form.Item name="kvkkApproved" label="KVKK Onayı" valuePropName="checked" initialValue={false}><Switch /></Form.Item></Col>
          </Row>
          <Form.Item name="notes" label="Notlar"><Input.TextArea rows={2} /></Form.Item>
          <Form.Item name="isActive" label="Aktif" valuePropName="checked" initialValue={true}><Switch /></Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
