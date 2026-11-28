import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Alert, Button, Card, Col, DatePicker, Drawer, Empty, Form, Input, Modal, Row, Select, Space,
  Statistic, Table, Tabs, Tag, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  BellOutlined, DollarOutlined, FileTextOutlined, HomeOutlined, PlusOutlined, SendOutlined, WalletOutlined,
} from '@ant-design/icons';
import dayjs, { type Dayjs } from 'dayjs';
import { announcementApi, ticketApi, villaApi, collectionApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { EmptyBlock, PageHeader, StatusTag } from '../../components/ui';
import {
  announcementTypeLabels, date, dateTime, dueStatusLabels, money, ticketPriorityLabels,
  ticketStatusLabels, villaStatusLabels,
} from '../../utils/format';
import type { AnnouncementItem, DueItem, TicketItem } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function PortalPage() {
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const [messageApi, contextHolder] = message.useMessage();
  const [activeTab, setActiveTab] = useState('dues');
  const [range, setRange] = useState<[Dayjs, Dayjs]>([dayjs().startOf('year'), dayjs()]);
  const [announcementId, setAnnouncementId] = useState<number | null>(null);
  const [ticketModal, setTicketModal] = useState(false);
  const [ticketForm] = Form.useForm();

  const villaId = user?.villaId ?? 0;

  const { data: villa } = useQuery({ queryKey: ['portal-villa', villaId], queryFn: () => villaApi.get(villaId), enabled: !!villaId });
  const { data: dues, isLoading: duesLoading } = useQuery({ queryKey: ['portal-dues', villaId], queryFn: () => villaApi.dues(villaId, false), enabled: !!villaId });
  const { data: statement, isLoading: statementLoading } = useQuery({
    queryKey: ['portal-statement', villaId, range[0].format('YYYY-MM-DD'), range[1].format('YYYY-MM-DD')],
    queryFn: () => villaApi.statement(villaId, range[0].format('YYYY-MM-DD'), range[1].format('YYYY-MM-DD')),
    enabled: !!villaId,
  });
  const { data: announcements, isLoading: announcementsLoading } = useQuery({ queryKey: ['portal-announcements'], queryFn: announcementApi.portal });
  const { data: announcementDetail, isLoading: announcementLoading } = useQuery({
    queryKey: ['portal-announcement', announcementId], queryFn: () => announcementApi.get(announcementId!), enabled: !!announcementId,
  });
  const { data: tickets } = useQuery({ queryKey: ['portal-tickets'], queryFn: () => ticketApi.list({ page: 1, pageSize: 50 }) });
  const { data: categories } = useQuery({ queryKey: ['ticket-categories'], queryFn: ticketApi.categories });
  const { data: collections } = useQuery({
    queryKey: ['portal-collections', villaId], queryFn: () => collectionApi.list({ page: 1, pageSize: 50 }), enabled: !!villaId,
  });

  const createTicket = useMutation({
    mutationFn: (values: Record<string, unknown>) => ticketApi.create({ ...values, villaId }),
    onSuccess: () => {
      messageApi.success('Talebiniz oluşturuldu. Yönetim en kısa sürede dönüş yapacak.');
      setTicketModal(false); ticketForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['portal-tickets'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const openDues = (dues ?? []).filter((d) => d.status === 'Open' || d.status === 'PartiallyPaid');
  const totalOpen = openDues.reduce((sum, d) => sum + d.remainingAmount, 0);
  const totalPaid = (dues ?? []).reduce((sum, d) => sum + d.paidAmount, 0);
  const balance = (villa?.accounts ?? []).reduce((sum, a) => sum + a.balance, 0);

  if (!villaId) {
    return (
      <div>
        {contextHolder}
        <PageHeader icon={<HomeOutlined />} title="Sakin Portalı" subtitle="Malik / kiracı self-servis alanı" />
        <Alert type="info" showIcon message="Portal hesabınıza bir villa tanımlanmamış."
          description="Yönetim panelinden kullanıcıya villa bağlanması gerekiyor. Site yönetimi ile iletişime geçin." />
      </div>
    );
  }

  const dueColumns: ColumnsType<DueItem> = [
    { title: 'Dönem', dataIndex: 'period', width: 100 },
    { title: 'Açıklama', dataIndex: 'description' },
    { title: 'Vade', dataIndex: 'dueDate', width: 120, render: (v, row) => <span style={{ color: row.isOverdue ? '#dc2626' : undefined }}>{date(v)}</span> },
    { title: 'Tutar', dataIndex: 'amount', width: 120, align: 'right', render: (v) => money(v) },
    { title: 'Ödenen', dataIndex: 'paidAmount', width: 120, align: 'right', render: (v) => money(v) },
    { title: 'Kalan', dataIndex: 'remainingAmount', width: 130, align: 'right', render: (v) => <b style={{ color: v > 0 ? '#b91c1c' : '#15803d' }}>{money(v)}</b> },
    { title: 'Durum', dataIndex: 'status', width: 130, render: (v: string) => <StatusTag status={v} labels={dueStatusLabels} /> },
  ];

  return (
    <div>
      {contextHolder}
      <div className="portal-hero" style={{ marginBottom: 20 }}>
        <Row gutter={[20, 16]} align="middle">
          <Col xs={24} md={10}>
            <div style={{ fontSize: 11.5, letterSpacing: '0.14em', color: '#5eead4', fontWeight: 700 }}>SAKİN PORTALI</div>
            <div style={{ fontSize: 26, fontWeight: 800, marginTop: 4 }}>Villa {villa?.villaNo ?? '-'}</div>
            <div style={{ opacity: 0.85, fontSize: 13 }}>
              {villa?.blockName} · {villa?.siteName} {villa ? `· ${villaStatusLabels[villa.status] ?? villa.status}` : ''}
            </div>
            <div style={{ marginTop: 14, fontSize: 13, opacity: 0.9 }}>Sayın {user?.fullName}</div>
          </Col>
          <Col xs={24} md={6}>
            <div style={{ fontSize: 11.5, color: '#99f6e4' }}>GÜNCEL BAKİYE</div>
            <div style={{ fontSize: 30, fontWeight: 800, marginTop: 2 }}>{money(balance)}</div>
            <div style={{ fontSize: 12, color: '#a7f3d0' }}>{openDues.length} açık borç</div>
          </Col>
          <Col xs={24} md={8}>
            <Space direction="vertical" style={{ width: '100%' }}>
              <Button ghost block icon={<FileTextOutlined />} onClick={() => setActiveTab('statement')} style={{ borderColor: 'rgba(255,255,255,0.4)', color: '#fff' }}>
                Cari Ekstrem
              </Button>
              <Button block icon={<SendOutlined />} onClick={() => { ticketForm.resetFields(); setTicketModal(true); }}
                style={{ background: '#ecfdf5', color: '#0f766e', borderColor: 'transparent', fontWeight: 600 }}>
                Talep / Arıza Bildir
              </Button>
            </Space>
          </Col>
        </Row>
      </div>

      <div className="stat-grid" style={{ marginBottom: 16 }}>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Açık Borç" value={totalOpen} precision={2} prefix="₺" valueStyle={{ color: '#b91c1c', fontWeight: 700 }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{openDues.length} kayıt</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Toplam Ödenen" value={totalPaid} precision={2} prefix="₺" valueStyle={{ color: '#15803d', fontWeight: 700 }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>aidat geçmişi</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Taleplerim" value={tickets?.items.length ?? 0} valueStyle={{ fontWeight: 700 }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{(tickets?.items ?? []).filter((t) => t.status !== 'Completed' && t.status !== 'Cancelled').length} açık talep</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Son Tahsilatım" value={collections?.items[0]?.amount ?? 0} precision={2} prefix="₺" valueStyle={{ fontWeight: 700 }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{collections?.items[0] ? date(collections.items[0].collectionDate) : 'Kayıt yok'}</div>
        </Card>
      </div>

      <Card variant="borderless" styles={{ body: { padding: 16 } }}>
        <Tabs activeKey={activeTab} onChange={setActiveTab} items={[
          {
            key: 'dues', label: <span><DollarOutlined /> Borçlarım</span>,
            children: (
              <Table rowKey="dueId" loading={duesLoading} dataSource={dues ?? []} columns={dueColumns} size="middle"
                scroll={{ x: 900 }} pagination={{ pageSize: 20, showSizeChanger: false }}
                summary={() => (
                  <Table.Summary.Row>
                    <Table.Summary.Cell index={0} colSpan={5}><b>Toplam Kalan</b></Table.Summary.Cell>
                    <Table.Summary.Cell index={1} align="right"><b style={{ color: '#b91c1c' }}>{money(totalOpen)}</b></Table.Summary.Cell>
                    <Table.Summary.Cell index={2} />
                  </Table.Summary.Row>
                )} />
            ),
          },
          {
            key: 'statement', label: <span><WalletOutlined /> Cari Ekstre</span>,
            children: (
              <div>
                <Space wrap style={{ marginBottom: 12 }}>
                  <DatePicker.RangePicker value={range} format="DD.MM.YYYY"
                    onChange={(values) => { if (values?.[0] && values?.[1]) setRange([values[0], values[1]]); }} />
                  <Tag style={{ borderRadius: 999 }}>Açılış: {money(statement?.openingBalance)}</Tag>
                  <Tag color="blue" style={{ borderRadius: 999 }}>Kapanış: {money(statement?.closingBalance)}</Tag>
                </Space>
                <Table rowKey="id" size="small" loading={statementLoading} dataSource={statement?.lines ?? []}
                  pagination={{ pageSize: 25, showSizeChanger: false }}
                  columns={[
                    { title: 'Tarih', dataIndex: 'date', width: 110, render: (v) => date(v) },
                    { title: 'İşlem', dataIndex: 'typeName', width: 150 },
                    { title: 'Açıklama', dataIndex: 'description' },
                    { title: 'Borç', dataIndex: 'debit', width: 130, align: 'right', render: (v) => v ? <span style={{ color: '#b91c1c' }}>{money(v)}</span> : '-' },
                    { title: 'Alacak', dataIndex: 'credit', width: 130, align: 'right', render: (v) => v ? <span style={{ color: '#15803d' }}>{money(v)}</span> : '-' },
                    { title: 'Bakiye', dataIndex: 'balance', width: 130, align: 'right', render: (v) => <b>{money(v)}</b> },
                  ]} />
              </div>
            ),
          },
          {
            key: 'announcements', label: <span><BellOutlined /> Duyurular</span>,
            children: announcementsLoading ? <Card loading variant="borderless" /> : (announcements?.length ?? 0) === 0
              ? <EmptyBlock description="Yayınlanmış duyuru yok." />
              : (
                <Row gutter={[16, 16]}>
                  {(announcements ?? []).map((item: AnnouncementItem) => (
                    <Col xs={24} md={12} key={item.announcementId}>
                      <Card className="announcement-card" variant="borderless" styles={{ body: { padding: 18 } }}
                        onClick={() => { setAnnouncementId(item.announcementId); announcementApi.markRead(item.announcementId).catch(() => undefined); }}>
                        <Space size={4} wrap style={{ marginBottom: 8 }}>
                          <Tag color="blue" style={{ borderRadius: 999 }}>{announcementTypeLabels[item.type]}</Tag>
                          {item.isPinned && <Tag color="red" style={{ borderRadius: 999 }}>Sabit</Tag>}
                        </Space>
                        <div style={{ fontWeight: 700, fontSize: 15 }}>{item.title}</div>
                        <div style={{ fontSize: 12, color: '#94a3b8', marginTop: 6 }}>{date(item.publishDate)} · {item.readCount} okunma</div>
                      </Card>
                    </Col>
                  ))}
                </Row>
              ),
          },
          {
            key: 'tickets', label: <span><SendOutlined /> Taleplerim</span>,
            children: (
              <div>
                <div style={{ display: 'flex', justifyContent: 'flex-end', marginBottom: 12 }}>
                  <Button type="primary" icon={<PlusOutlined />} onClick={() => { ticketForm.resetFields(); setTicketModal(true); }}>Yeni Talep</Button>
                </div>
                {(tickets?.items.length ?? 0) === 0 ? <Empty description="Henüz talep oluşturmadınız." /> : (
                  <Row gutter={[12, 12]}>
                    {(tickets?.items ?? []).map((ticket: TicketItem) => (
                      <Col xs={24} md={12} key={ticket.ticketId}>
                        <Card size="small" style={{ borderRadius: 12 }}>
                          <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
                            <div>
                              <div style={{ fontWeight: 600 }}>{ticket.title}</div>
                              <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{ticket.ticketNo} · {date(ticket.openDate)}</div>
                            </div>
                            <Space direction="vertical" align="end" size={2}>
                              <StatusTag status={ticket.status} labels={ticketStatusLabels} />
                              <Tag style={{ borderRadius: 999 }}>{ticketPriorityLabels[ticket.priority]}</Tag>
                            </Space>
                          </div>
                        </Card>
                      </Col>
                    ))}
                  </Row>
                )}
              </div>
            ),
          },
        ]} />
      </Card>

      <Drawer open={!!announcementId} onClose={() => setAnnouncementId(null)} title="Duyuru" width={560} loading={announcementLoading}>
        {announcementDetail && (
          <div>
            <Space size={4} wrap style={{ marginBottom: 10 }}>
              <Tag color="blue" style={{ borderRadius: 999 }}>{announcementTypeLabels[announcementDetail.type]}</Tag>
              <Tag style={{ borderRadius: 999 }}>{dateTime(announcementDetail.publishDate)}</Tag>
            </Space>
            <div style={{ fontSize: 20, fontWeight: 750, marginBottom: 12 }}>{announcementDetail.title}</div>
            <div style={{ fontSize: 14, lineHeight: 1.8, whiteSpace: 'pre-wrap' }}>{announcementDetail.content}</div>
          </div>
        )}
      </Drawer>

      <Modal open={ticketModal} title="Talep / Arıza Bildirimi" onCancel={() => setTicketModal(false)}
        onOk={() => ticketForm.submit()} okText="Gönder" cancelText="Vazgeç" confirmLoading={createTicket.isPending} destroyOnHidden>
        <Form form={ticketForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createTicket.mutate(values)}>
          <Form.Item name="title" label="Konu" rules={[{ required: true, message: 'Konu girin.' }]}><Input placeholder="Örn. Havuz suyu bulanık" /></Form.Item>
          <Form.Item name="description" label="Açıklama" rules={[{ required: true, message: 'Açıklama girin.' }]}>
            <Input.TextArea rows={4} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="ticketCategoryId" label="Kategori" rules={[{ required: true, message: 'Kategori seçin.' }]}>
                <Select options={(categories ?? []).map((c) => ({ value: c.ticketCategoryId, label: c.name }))} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="priority" label="Öncelik" initialValue="Normal">
                <Select options={[
                  { value: 'Low', label: 'Düşük' }, { value: 'Normal', label: 'Normal' },
                  { value: 'High', label: 'Yüksek' }, { value: 'Urgent', label: 'Acil' },
                ]} />
              </Form.Item>
            </Col>
          </Row>
        </Form>
      </Modal>
    </div>
  );
}
