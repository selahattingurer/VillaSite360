import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, Col, Descriptions, Drawer, Form, Input, Modal, Row, Space, Switch, Table, Tag, Tooltip, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { DeleteOutlined, EditOutlined, EyeOutlined, PlusOutlined, ReloadOutlined, TeamOutlined } from '@ant-design/icons';
import { useSearchParams } from 'react-router-dom';
import { ownerApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { BalanceTag, PageHeader } from '../../components/ui';
import { date, money, number } from '../../utils/format';
import type { OwnerListItem } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function OwnersPage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();
  const [searchParams, setSearchParams] = useSearchParams();

  const [search, setSearch] = useState('');
  const [onlyActive, setOnlyActive] = useState<boolean | undefined>(true);
  const [pagination, setPagination] = useState({ page: 1, pageSize: 20 });
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<OwnerListItem | null>(null);
  const [detailId, setDetailId] = useState<number | null>(searchParams.get('open') ? Number(searchParams.get('open')) : null);
  const [form] = Form.useForm();

  useEffect(() => {
    const open = searchParams.get('open');
    if (open) setDetailId(Number(open));
  }, [searchParams]);

  const params = { page: pagination.page, pageSize: pagination.pageSize, search: search || undefined, isActive: onlyActive };
  const { data, isLoading, isFetching, refetch } = useQuery({
    queryKey: ['owners', params],
    queryFn: () => ownerApi.list(params),
  });

  const { data: detail, isLoading: detailLoading } = useQuery({
    queryKey: ['owner', detailId],
    queryFn: () => ownerApi.get(detailId!),
    enabled: !!detailId,
  });

  const saveMutation = useMutation({
    mutationFn: (values: Record<string, unknown>) =>
      editing ? ownerApi.update(editing.ownerId, values) : ownerApi.create(values),
    onSuccess: () => {
      messageApi.success(editing ? 'Malik güncellendi.' : 'Malik oluşturuldu.');
      setModalOpen(false);
      setEditing(null);
      form.resetFields();
      queryClient.invalidateQueries({ queryKey: ['owners'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => ownerApi.remove(id),
    onSuccess: () => {
      messageApi.success('Malik silindi.');
      queryClient.invalidateQueries({ queryKey: ['owners'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const columns: ColumnsType<OwnerListItem> = [
    {
      title: 'Malik', dataIndex: 'fullName',
      render: (v, row) => (
        <div>
          <Button type="link" style={{ padding: 0, fontWeight: 600 }} onClick={() => setDetailId(row.ownerId)}>{v}</Button>
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{row.email ?? '-'}</div>
        </div>
      ),
    },
    { title: 'Telefon', dataIndex: 'phone', width: 150 },
    {
      title: 'Villalar', dataIndex: 'villaNos', width: 180,
      render: (v: string) => v ? v.split(', ').map((no) => <Tag key={no} style={{ borderRadius: 6, marginBottom: 2 }}>{no}</Tag>) : <span className="muted">-</span>,
    },
    {
      title: 'Aktif Hisse', dataIndex: 'totalShare', width: 110, align: 'right',
      render: (v: number) => <span>%{number(v, 2)}</span>,
    },
    { title: 'Bakiye', dataIndex: 'balance', width: 150, align: 'right', render: (v: number) => <BalanceTag balance={v} /> },
    { title: 'KVKK', dataIndex: 'kvkkApproved', width: 90, align: 'center', render: (v: boolean) => <Tag color={v ? 'green' : 'orange'} style={{ borderRadius: 999 }}>{v ? 'Onaylı' : 'Bekliyor'}</Tag> },
    { title: 'Durum', dataIndex: 'isActive', width: 90, align: 'center', render: (v: boolean) => <Tag color={v ? 'green' : 'default'} style={{ borderRadius: 999 }}>{v ? 'Aktif' : 'Pasif'}</Tag> },
    {
      title: '', width: 100, align: 'right',
      render: (_, row) => (
        <Space size={2}>
          <Tooltip title="Detay"><Button size="small" type="text" icon={<EyeOutlined />} onClick={() => setDetailId(row.ownerId)} /></Tooltip>
          {hasPermission('owners.write') && (
            <>
              <Tooltip title="Düzenle">
                <Button size="small" type="text" icon={<EditOutlined />} onClick={() => {
                  setEditing(row);
                  form.setFieldsValue({ ...row, kvkkApproved: row.kvkkApproved });
                  setModalOpen(true);
                }} />
              </Tooltip>
              <Tooltip title="Sil">
                <Button size="small" type="text" danger icon={<DeleteOutlined />} onClick={() => Modal.confirm({
                  title: `${row.fullName} silinsin mi?`,
                  content: 'Aktif villa ilişkisi bulunan malikler silinemez.',
                  okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                  onOk: () => deleteMutation.mutate(row.ownerId),
                })} />
              </Tooltip>
            </>
          )}
        </Space>
      ),
    },
  ];

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<TeamOutlined />}
        title="Malik Yönetimi"
        subtitle={`${number(data?.totalCount)} malik kaydı`}
        extra={
          <Space>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('owners.write') && (
              <Button type="primary" icon={<PlusOutlined />} onClick={() => {
                setEditing(null); form.resetFields(); setModalOpen(true);
              }}>Yeni Malik</Button>
            )}
          </Space>
        }
      />

      <Card variant="borderless" style={{ marginBottom: 16 }} styles={{ body: { padding: 16 } }}>
        <Space wrap>
          <Input.Search allowClear placeholder="Ad, telefon, e-posta veya villa no ara..." style={{ width: 340 }}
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
        <Table rowKey="ownerId" loading={isLoading} dataSource={data?.items ?? []} columns={columns} size="middle"
          scroll={{ x: 1050 }}
          pagination={{
            current: data?.page ?? 1, pageSize: data?.pageSize ?? 20, total: data?.totalCount ?? 0,
            showSizeChanger: true, showTotal: (total) => `${number(total)} kayıt`,
            onChange: (page, pageSize) => setPagination({ page, pageSize }),
          }} />
      </Card>

      <Drawer
        open={!!detailId}
        onClose={() => { setDetailId(null); const next = new URLSearchParams(searchParams); next.delete('open'); setSearchParams(next); }}
        title="Malik Kartı"
        width={640}
        loading={detailLoading}
      >
        {detail && (
          <div>
            <Space style={{ marginBottom: 16 }}>
              <div style={{ width: 52, height: 52, borderRadius: 16, background: '#ccfbf1', color: '#0f766e', display: 'grid', placeItems: 'center', fontWeight: 800 }}>
                {detail.fullName.split(' ').map((p) => p[0]).slice(0, 2).join('')}
              </div>
              <div>
                <div style={{ fontSize: 18, fontWeight: 700 }}>{detail.fullName}</div>
                <Space size={6}>
                  <Tag color={detail.isActive ? 'green' : 'default'} style={{ borderRadius: 999 }}>{detail.isActive ? 'Aktif' : 'Pasif'}</Tag>
                  <Tag color={detail.kvkkApproved ? 'green' : 'orange'} style={{ borderRadius: 999 }}>KVKK {detail.kvkkApproved ? 'onaylı' : 'bekliyor'}</Tag>
                </Space>
              </div>
            </Space>

            <Row gutter={16} style={{ marginBottom: 16 }}>
              <Col span={12}>
                <Card size="small" style={{ borderRadius: 12 }}>
                  <div className="tiny-label">Cari Bakiye</div>
                  <div style={{ fontSize: 20, fontWeight: 700, color: detail.balance > 0 ? '#b91c1c' : '#15803d' }}>{money(detail.balance)}</div>
                </Card>
              </Col>
              <Col span={12}>
                <Card size="small" style={{ borderRadius: 12 }}>
                  <div className="tiny-label">Açık Villa Borcu</div>
                  <div style={{ fontSize: 20, fontWeight: 700, color: '#b45309' }}>{money(detail.totalDebt)}</div>
                </Card>
              </Col>
            </Row>

            <Descriptions column={1} size="small" bordered
              items={[
                { key: 'phone', label: 'Telefon', children: detail.phone ?? '-' },
                { key: 'email', label: 'E-posta', children: detail.email ?? '-' },
                { key: 'tc', label: 'Kimlik No', children: detail.identityNumber ?? '-' },
                { key: 'addr', label: 'Adres', children: detail.address ?? '-' },
                { key: 'kvkk', label: 'KVKK Onay Tarihi', children: date(detail.kvkkApprovedDate) },
              ]} />

            <div style={{ marginTop: 20, marginBottom: 8, fontWeight: 700 }}>Villa İlişkileri</div>
            <Table
              rowKey="villaOwnerId"
              size="small"
              pagination={false}
              dataSource={detail.villas}
              columns={[
                { title: 'Villa', dataIndex: 'villaNo' },
                { title: 'Blok', dataIndex: 'blockName' },
                { title: 'Hisse', dataIndex: 'shareRatio', align: 'right', render: (v) => `%${number(v, 2)}` },
                { title: 'Dönem', render: (_, row) => `${date(row.startDate)} - ${row.endDate ? date(row.endDate) : 'devam'}` },
                { title: 'Durum', dataIndex: 'isActive', render: (v) => <Tag color={v ? 'green' : 'default'} style={{ borderRadius: 999 }}>{v ? 'Aktif' : 'Geçmiş'}</Tag> },
              ]}
            />
          </div>
        )}
      </Drawer>

      <Modal
        open={modalOpen}
        title={editing ? 'Malik Düzenle' : 'Yeni Malik'}
        onCancel={() => { setModalOpen(false); setEditing(null); }}
        onOk={() => form.submit()}
        okText={editing ? 'Güncelle' : 'Oluştur'} cancelText="Vazgeç"
        confirmLoading={saveMutation.isPending} destroyOnHidden width={600}
      >
        <Form form={form} layout="vertical" onFinish={(values) => saveMutation.mutate(values)} style={{ marginTop: 12 }}>
          <Form.Item name="fullName" label="Ad Soyad" rules={[{ required: true, message: 'Ad soyad zorunludur.' }]}>
            <Input placeholder="Ad Soyad" />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="phone" label="Telefon"><Input placeholder="05xx xxx xx xx" /></Form.Item></Col>
            <Col span={12}><Form.Item name="email" label="E-posta"><Input placeholder="ornek@mail.com" /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="identityNumber" label="Kimlik No"><Input /></Form.Item></Col>
            <Col span={12}>
              <Form.Item name="kvkkApproved" label="KVKK Onayı" valuePropName="checked" initialValue={false}>
                <Switch />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="address" label="Adres"><Input.TextArea rows={2} /></Form.Item>
          <Form.Item name="notes" label="Notlar"><Input.TextArea rows={2} /></Form.Item>
          <Form.Item name="isActive" label="Aktif" valuePropName="checked" initialValue={true}><Switch /></Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
