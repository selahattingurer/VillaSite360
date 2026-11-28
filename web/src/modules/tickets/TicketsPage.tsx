import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, Col, Descriptions, Drawer, Form, Input, Modal, Row, Select, Space, Table, Tag,
  Timeline, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  CheckCircleOutlined, ClockCircleOutlined, CloseCircleOutlined, MessageOutlined, PlusOutlined, ReloadOutlined, StarOutlined,
  ToolOutlined, UserSwitchOutlined,
} from '@ant-design/icons';
import { ticketApi, hrApi, villaApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader, StatusTag } from '../../components/ui';
import { date, dateTime, number, statusColor, ticketPriorityLabels, ticketStatusLabels } from '../../utils/format';
import type { TicketItem } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function TicketsPage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();

  const [filters, setFilters] = useState<{ search?: string; status?: string; priority?: string; categoryId?: number }>({});
  const [pagination, setPagination] = useState({ page: 1, pageSize: 20 });
  const [detailId, setDetailId] = useState<number | null>(null);
  const [createOpen, setCreateOpen] = useState(false);
  const [assignOpen, setAssignOpen] = useState(false);
  const [createForm] = Form.useForm();
  const [assignForm] = Form.useForm();
  const [statusNote, setStatusNote] = useState('');

  const params = { page: pagination.page, pageSize: pagination.pageSize, ...filters };
  const { data, isLoading, isFetching, refetch } = useQuery({ queryKey: ['tickets', params], queryFn: () => ticketApi.list(params) });
  const { data: stats } = useQuery({ queryKey: ['ticket-stats'], queryFn: ticketApi.stats });
  const { data: categories } = useQuery({ queryKey: ['ticket-categories'], queryFn: ticketApi.categories });
  const { data: employees } = useQuery({ queryKey: ['employees-lite'], queryFn: () => hrApi.employees({ page: 1, pageSize: 100 }) });
  const { data: villas } = useQuery({ queryKey: ['villa-lookup-all'], queryFn: () => villaApi.lookup() });
  const { data: detail, isLoading: detailLoading } = useQuery({
    queryKey: ['ticket', detailId], queryFn: () => ticketApi.get(detailId!), enabled: !!detailId,
  });

  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: ['tickets'] });
    queryClient.invalidateQueries({ queryKey: ['ticket'] });
    queryClient.invalidateQueries({ queryKey: ['ticket-stats'] });
    queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
  };

  const createMutation = useMutation({
    mutationFn: (values: Record<string, unknown>) => ticketApi.create(values),
    onSuccess: (ticket) => {
      messageApi.success(`Talep oluşturuldu: ${ticket.ticketNo}`);
      setCreateOpen(false); createForm.resetFields(); invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const assignMutation = useMutation({
    mutationFn: ({ employeeId, note }: { employeeId: number; note?: string }) => ticketApi.assign(detailId!, employeeId, note),
    onSuccess: () => { messageApi.success('Talep atandı.'); setAssignOpen(false); assignForm.resetFields(); invalidate(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const statusMutation = useMutation({
    mutationFn: ({ status, note }: { status: string; note?: string }) => ticketApi.changeStatus(detailId!, status, note),
    onSuccess: () => { messageApi.success('Talep durumu güncellendi.'); setStatusNote(''); invalidate(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const rateMutation = useMutation({
    mutationFn: ({ rating, comment }: { rating: number; comment?: string }) => ticketApi.rate(detailId!, rating, comment),
    onSuccess: () => { messageApi.success('Değerlendirme kaydedildi.'); invalidate(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const columns: ColumnsType<TicketItem> = [
    {
      title: 'Talep', dataIndex: 'title',
      render: (v, row) => (
        <div>
          <Button type="link" style={{ padding: 0, fontWeight: 600 }} onClick={() => setDetailId(row.ticketId)}>{v}</Button>
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{row.ticketNo} · {row.categoryName} · {row.villaNo ?? 'Ortak alan'}</div>
        </div>
      ),
    },
    { title: 'Durum', dataIndex: 'status', width: 130, render: (v: string) => <StatusTag status={v} labels={ticketStatusLabels} /> },
    {
      title: 'Öncelik', dataIndex: 'priority', width: 100,
      render: (v: string) => <Tag color={statusColor(v)} style={{ borderRadius: 999 }}>{ticketPriorityLabels[v] ?? v}</Tag>,
    },
    { title: 'Atanan', dataIndex: 'assignedEmployee', width: 170, render: (v) => v ?? <span className="muted">Atanmamış</span> },
    { title: 'Açılış', dataIndex: 'openDate', width: 120, render: (v) => date(v) },
    { title: 'Yaş', dataIndex: 'ageDays', width: 70, align: 'center', render: (v) => `${v} gün` },
    {
      title: '', width: 60, align: 'right',
      render: (_, row) => <Button type="text" size="small" icon={<CheckCircleOutlined />} onClick={() => setDetailId(row.ticketId)} />,
    },
  ];

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<MessageOutlined />}
        title="Talep ve Arıza Yönetimi"
        subtitle="Sakin talepleri, atama, durum akışı ve memnuniyet değerlendirmesi"
        extra={
          <Space>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('tickets.write') && (
              <Button type="primary" icon={<PlusOutlined />} onClick={() => {
                createForm.resetFields(); createForm.setFieldsValue({ priority: 'Normal' }); setCreateOpen(true);
              }}>Yeni Talep</Button>
            )}
          </Space>
        }
      />

      <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
        {[
          { label: 'Açık', value: stats?.open ?? 0, color: '#0ea5e9', icon: <ClockCircleOutlined /> },
          { label: 'Atandı', value: stats?.assigned ?? 0, color: '#0891b2', icon: <UserSwitchOutlined /> },
          { label: 'İşlemde', value: stats?.inProgress ?? 0, color: '#f59e0b', icon: <ToolOutlined /> },
          { label: 'Tamamlandı', value: stats?.completed ?? 0, color: '#16a34a', icon: <CheckCircleOutlined /> },
          { label: 'İptal', value: stats?.cancelled ?? 0, color: '#dc2626', icon: <CloseCircleOutlined /> },
          { label: 'Toplam', value: stats?.total ?? 0, color: '#6366f1', icon: <MessageOutlined /> },
        ].map((item) => (
          <Col xs={12} md={8} lg={4} flex="1" key={item.label}>
            <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 14 } }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <div>
                  <div style={{ fontSize: 11.5, color: '#64748b' }}>{item.label}</div>
                  <div style={{ fontSize: 21, fontWeight: 700 }}>{number(item.value)}</div>
                </div>
                <div style={{ width: 34, height: 34, borderRadius: 10, background: `${item.color}14`, color: item.color, display: 'grid', placeItems: 'center' }}>
                  {item.icon}
                </div>
              </div>
            </Card>
          </Col>
        ))}
      </Row>

      <Card variant="borderless" style={{ marginBottom: 16 }} styles={{ body: { padding: 16 } }}>
        <Space wrap>
          <Input.Search allowClear placeholder="Başlık, talep no veya villa..." style={{ width: 260 }}
            onSearch={(value) => { setFilters((prev) => ({ ...prev, search: value || undefined })); setPagination((p) => ({ ...p, page: 1 })); }} />
          <Select allowClear placeholder="Durum" style={{ width: 150 }}
            options={Object.entries(ticketStatusLabels).map(([value, label]) => ({ value, label }))}
            value={filters.status} onChange={(value) => { setFilters((prev) => ({ ...prev, status: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
          <Select allowClear placeholder="Öncelik" style={{ width: 130 }}
            options={Object.entries(ticketPriorityLabels).map(([value, label]) => ({ value, label }))}
            value={filters.priority} onChange={(value) => { setFilters((prev) => ({ ...prev, priority: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
          <Select allowClear placeholder="Kategori" style={{ width: 150 }}
            options={(categories ?? []).map((c) => ({ value: c.ticketCategoryId, label: c.name }))}
            value={filters.categoryId} onChange={(value) => { setFilters((prev) => ({ ...prev, categoryId: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
        </Space>
      </Card>

      <Card variant="borderless" styles={{ body: { padding: 0 } }}>
        <Table rowKey="ticketId" loading={isLoading} dataSource={data?.items ?? []} columns={columns} size="middle"
          scroll={{ x: 900 }}
          pagination={{
            current: data?.page ?? 1, pageSize: data?.pageSize ?? 20, total: data?.totalCount ?? 0,
            showSizeChanger: true, showTotal: (total) => `${number(total)} talep`,
            onChange: (page, pageSize) => setPagination({ page, pageSize }),
          }} />
      </Card>

      <Drawer open={!!detailId} onClose={() => setDetailId(null)} title="Talep Detayı" width={680} loading={detailLoading}>
        {detail && (
          <div>
            <div style={{ display: 'flex', justifyContent: 'space-between', gap: 12, marginBottom: 12 }}>
              <div>
                <div style={{ fontSize: 18, fontWeight: 700 }}>{detail.title}</div>
                <div style={{ fontSize: 12, color: '#94a3b8' }}>{detail.ticketNo} · {detail.categoryName} · {detail.villaNo ?? 'Ortak alan'}</div>
              </div>
              <Space direction="vertical" align="end" size={4}>
                <StatusTag status={detail.status} labels={ticketStatusLabels} />
                <Tag color={statusColor(detail.priority)} style={{ borderRadius: 999 }}>{ticketPriorityLabels[detail.priority]}</Tag>
              </Space>
            </div>

            <Card size="small" style={{ borderRadius: 12, marginBottom: 16, background: '#f8fbfa' }}>
              <div style={{ fontSize: 13, lineHeight: 1.7 }}>{detail.description}</div>
            </Card>

            <Descriptions column={2} size="small" items={[
              { key: 'open', label: 'Açılış', children: dateTime(detail.openDate) },
              { key: 'closed', label: 'Kapanış', children: detail.closedDate ? dateTime(detail.closedDate) : '-' },
              { key: 'assignee', label: 'Atanan Personel', children: detail.assignedEmployeeName ?? 'Atanmamış' },
              { key: 'rating', label: 'Memnuniyet', children: detail.satisfactionRating ? `${detail.satisfactionRating} / 5` : '-' },
            ]} />

            {hasPermission('tickets.write') && detail.status !== 'Completed' && detail.status !== 'Cancelled' && (
              <Card size="small" style={{ marginTop: 16, borderRadius: 12 }}>
                <div style={{ fontWeight: 600, marginBottom: 8 }}>İşlemler</div>
                <Space direction="vertical" style={{ width: '100%' }}>
                  <Input.TextArea rows={2} placeholder="İşlem notu (opsiyonel)" value={statusNote} onChange={(e) => setStatusNote(e.target.value)} />
                  <Space wrap>
                    <Button icon={<UserSwitchOutlined />} onClick={() => { assignForm.resetFields(); setAssignOpen(true); }}>Personel Ata</Button>
                    {detail.status !== 'InProgress' && (
                      <Button onClick={() => statusMutation.mutate({ status: 'InProgress', note: statusNote })}>İşleme Al</Button>
                    )}
                    <Button type="primary" icon={<CheckCircleOutlined />} onClick={() => statusMutation.mutate({ status: 'Completed', note: statusNote })}>
                      Tamamla
                    </Button>
                    <Button danger onClick={() => statusMutation.mutate({ status: 'Cancelled', note: statusNote })}>İptal Et</Button>
                  </Space>
                </Space>
              </Card>
            )}

            {detail.status === 'Completed' && !detail.satisfactionRating && (
              <Card size="small" style={{ marginTop: 16, borderRadius: 12 }}>
                <div style={{ fontWeight: 600, marginBottom: 8 }}><StarOutlined /> Memnuniyet Değerlendirmesi</div>
                <Space>
                  {[1, 2, 3, 4, 5].map((rating) => (
                    <Button key={rating} size="small" onClick={() => rateMutation.mutate({ rating, comment: 'Sakin değerlendirmesi' })}>
                      {rating} <StarOutlined />
                    </Button>
                  ))}
                </Space>
              </Card>
            )}

            <div style={{ marginTop: 20, fontWeight: 700 }}>İşlem Geçmişi</div>
            <Timeline
              style={{ marginTop: 12 }}
              items={detail.history.map((item) => ({
                color: item.newStatus === 'Completed' ? 'green' : item.newStatus === 'Cancelled' ? 'red' : 'blue',
                children: (
                  <div>
                    <div style={{ fontWeight: 600, fontSize: 13 }}>{item.action}</div>
                    <div style={{ fontSize: 12, color: '#64748b' }}>
                      {item.oldStatus && `${ticketStatusLabels[item.oldStatus] ?? item.oldStatus} → `}
                      {item.newStatus && (ticketStatusLabels[item.newStatus] ?? item.newStatus)}
                    </div>
                    {item.note && <div style={{ fontSize: 12, color: '#94a3b8' }}>{item.note}</div>}
                    <div style={{ fontSize: 11, color: '#cbd5e1' }}>{dateTime(item.createdDate)}</div>
                  </div>
                ),
              }))}
            />
          </div>
        )}
      </Drawer>

      <Modal open={createOpen} title="Yeni Talep" onCancel={() => setCreateOpen(false)} onOk={() => createForm.submit()}
        okText="Oluştur" cancelText="Vazgeç" confirmLoading={createMutation.isPending} destroyOnHidden width={600}>
        <Form form={createForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createMutation.mutate(values)}>
          <Form.Item name="title" label="Başlık" rules={[{ required: true, message: 'Başlık zorunludur.' }]}>
            <Input placeholder="Örn. Havuz suyu bulanık" />
          </Form.Item>
          <Form.Item name="description" label="Açıklama" rules={[{ required: true, message: 'Açıklama zorunludur.' }]}>
            <Input.TextArea rows={3} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={8}>
              <Form.Item name="ticketCategoryId" label="Kategori" rules={[{ required: true, message: 'Kategori seçin.' }]}>
                <Select options={(categories ?? []).map((c) => ({ value: c.ticketCategoryId, label: c.name }))} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="priority" label="Öncelik">
                <Select options={Object.entries(ticketPriorityLabels).map(([value, label]) => ({ value, label }))} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="villaId" label="Villa">
                <Select allowClear showSearch optionFilterProp="label"
                  options={(villas ?? []).map((v) => ({ value: v.villaId, label: v.villaNo }))} />
              </Form.Item>
            </Col>
          </Row>
        </Form>
      </Modal>

      <Modal open={assignOpen} title="Personele Ata" onCancel={() => setAssignOpen(false)} onOk={() => assignForm.submit()}
        okText="Ata" cancelText="Vazgeç" confirmLoading={assignMutation.isPending} destroyOnHidden>
        <Form form={assignForm} layout="vertical" style={{ marginTop: 12 }}
          onFinish={(values) => assignMutation.mutate(values)}>
          <Form.Item name="employeeId" label="Personel" rules={[{ required: true, message: 'Personel seçin.' }]}>
            <Select options={(employees?.items ?? []).map((e) => ({ value: e.employeeId, label: `${e.fullName} · ${e.position ?? ''}` }))} />
          </Form.Item>
          <Form.Item name="note" label="Not"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
