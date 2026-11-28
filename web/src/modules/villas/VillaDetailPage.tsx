import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, Col, DatePicker, Descriptions, Form, Input, InputNumber, Modal, Row, Select, Space, Spin,
  Table, Tabs, Tag, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  ArrowLeftOutlined, CarOutlined, DollarOutlined, HomeOutlined,
  ReloadOutlined, UserAddOutlined, WalletOutlined,
} from '@ant-design/icons';
import { useNavigate, useParams } from 'react-router-dom';
import dayjs from 'dayjs';
import type { Dayjs } from 'dayjs';
import { dueApi, ownerApi, tenantApi, villaApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { BalanceTag, EmptyBlock, PageHeader, SectionTitle, StatusTag } from '../../components/ui';
import {
  date, dueStatusLabels, money, number, villaStatusLabels,
} from '../../utils/format';
import NewCollectionModal from '../collections/NewCollectionModal';
import type { DueItem, OwnerListItem, TenantListItem, VillaAccount } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function VillaDetailPage() {
  const { id } = useParams();
  const villaId = Number(id);
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();

  const [collectionOpen, setCollectionOpen] = useState(false);
  const [ownerModal, setOwnerModal] = useState(false);
  const [tenantModal, setTenantModal] = useState(false);
  const [dueModal, setDueModal] = useState(false);
  const [ownerSearch, setOwnerSearch] = useState('');
  const [tenantSearch, setTenantSearch] = useState('');
  const [statementRange, setStatementRange] = useState<[Dayjs, Dayjs]>([dayjs().startOf('year'), dayjs()]);
  const [ownerForm] = Form.useForm();
  const [tenantForm] = Form.useForm();
  const [dueForm] = Form.useForm();

  const { data: villa, isLoading, refetch, isFetching } = useQuery({
    queryKey: ['villa', villaId],
    queryFn: () => villaApi.get(villaId),
    enabled: !!villaId,
  });

  const { data: accounts } = useQuery({
    queryKey: ['villa-accounts', villaId],
    queryFn: () => villaApi.accounts(villaId),
    enabled: !!villaId,
  });

  const { data: dues, isLoading: duesLoading } = useQuery({
    queryKey: ['villa-dues', villaId],
    queryFn: () => villaApi.dues(villaId, false),
    enabled: !!villaId,
  });

  const { data: statement, isLoading: statementLoading } = useQuery({
    queryKey: ['villa-statement', villaId, statementRange[0].format('YYYY-MM-DD'), statementRange[1].format('YYYY-MM-DD')],
    queryFn: () => villaApi.statement(villaId, statementRange[0].format('YYYY-MM-DD'), statementRange[1].format('YYYY-MM-DD')),
    enabled: !!villaId,
  });

  const { data: ownerOptions } = useQuery({
    queryKey: ['owner-options', ownerSearch],
    queryFn: () => ownerApi.list({ page: 1, pageSize: 20, search: ownerSearch || undefined, isActive: true }),
    enabled: ownerModal,
  });

  const { data: tenantOptions } = useQuery({
    queryKey: ['tenant-options', tenantSearch],
    queryFn: () => tenantApi.list({ page: 1, pageSize: 20, search: tenantSearch || undefined, isActive: true }),
    enabled: tenantModal,
  });

  const endOwnerMutation = useMutation({
    mutationFn: (villaOwnerId: number) => villaApi.endOwner(villaId, villaOwnerId, dayjs().format('YYYY-MM-DD')),
    onSuccess: () => { messageApi.success('Malik ilişkisi sonlandırıldı.'); queryClient.invalidateQueries({ queryKey: ['villa', villaId] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const endTenantMutation = useMutation({
    mutationFn: (villaTenantId: number) => villaApi.endTenant(villaId, villaTenantId, dayjs().format('YYYY-MM-DD')),
    onSuccess: () => { messageApi.success('Kira ilişkisi sonlandırıldı.'); queryClient.invalidateQueries({ queryKey: ['villa', villaId] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const assignOwnerMutation = useMutation({
    mutationFn: (values: { ownerId: number; shareRatio: number; startDate?: Dayjs }) =>
      villaApi.assignOwner(villaId, {
        ownerId: values.ownerId,
        shareRatio: values.shareRatio,
        startDate: values.startDate?.format('YYYY-MM-DD'),
      }),
    onSuccess: () => {
      messageApi.success('Malik ilişkisi eklendi.');
      setOwnerModal(false);
      ownerForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['villa', villaId] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const assignTenantMutation = useMutation({
    mutationFn: (values: { tenantId: number; startDate?: Dayjs; rentAmount?: number }) =>
      villaApi.assignTenant(villaId, {
        tenantId: values.tenantId,
        startDate: values.startDate?.format('YYYY-MM-DD'),
        rentAmount: values.rentAmount,
      }),
    onSuccess: () => {
      messageApi.success('Kiracı ilişkisi eklendi.');
      setTenantModal(false);
      tenantForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['villa', villaId] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const createDueMutation = useMutation({
    mutationFn: (values: { amount: number; description: string; dueDate?: Dayjs; transactionTypeCode: string }) =>
      dueApi.createManual({
        villaId,
        amount: values.amount,
        description: values.description,
        dueDate: values.dueDate?.format('YYYY-MM-DD'),
        transactionTypeCode: values.transactionTypeCode,
      }),
    onSuccess: () => {
      messageApi.success('Borç kaydı oluşturuldu.');
      setDueModal(false);
      dueForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['villa-dues', villaId] });
      queryClient.invalidateQueries({ queryKey: ['villa', villaId] });
      queryClient.invalidateQueries({ queryKey: ['villa-statement'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const totalShare = useMemo(() => villa?.owners.filter((o) => o.isActive).reduce((sum, o) => sum + o.shareRatio, 0) ?? 0, [villa]);

  if (isLoading || !villa) {
    return <div style={{ padding: 80, textAlign: 'center' }}><Spin size="large" /></div>;
  }

  const accountColumns: ColumnsType<VillaAccount> = [
    { title: 'Hesap No', dataIndex: 'accountNo', render: (v) => <Tag style={{ borderRadius: 6 }}>{v}</Tag> },
    { title: 'Hesap Adı', dataIndex: 'name' },
    { title: 'Tür', dataIndex: 'accountType', width: 110, render: (v: string) => ({ Villa: 'Villa', Owner: 'Malik', Tenant: 'Kiracı', CommonArea: 'Ortak Alan', Other: 'Diğer' }[v] ?? v) },
    { title: 'Bakiye', dataIndex: 'balance', align: 'right', render: (v: number) => <BalanceTag balance={v} /> },
  ];

  const dueColumns: ColumnsType<DueItem> = [
    { title: 'Dönem', dataIndex: 'period', width: 90 },
    { title: 'Açıklama', dataIndex: 'description' },
    { title: 'Vade', dataIndex: 'dueDate', width: 110, render: (v) => date(v) },
    { title: 'Tutar', dataIndex: 'amount', width: 120, align: 'right', render: (v) => money(v) },
    { title: 'Faiz', dataIndex: 'interestAmount', width: 100, align: 'right', render: (v) => v ? money(v) : '-' },
    { title: 'Ödenen', dataIndex: 'paidAmount', width: 120, align: 'right', render: (v) => money(v) },
    {
      title: 'Kalan', dataIndex: 'remainingAmount', width: 130, align: 'right',
      render: (v: number, row) => <b style={{ color: row.status === 'Paid' ? '#15803d' : '#b91c1c' }}>{money(v)}</b>,
    },
    { title: 'Durum', dataIndex: 'status', width: 120, render: (v: string) => <StatusTag status={v} labels={dueStatusLabels} /> },
  ];

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<HomeOutlined />}
        title={`Villa ${villa.villaNo}`}
        subtitle={`${villa.siteName} · ${villa.blockName ?? 'Blok atanmamış'} · ${villa.isOccupied ? 'Dolu' : 'Boş'}`}
        extra={
          <Space wrap>
            <Button icon={<ArrowLeftOutlined />} onClick={() => navigate('/villas')}>Listeye dön</Button>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('collections.write') && (
              <Button type="primary" icon={<WalletOutlined />} onClick={() => setCollectionOpen(true)}>Tahsilat Al</Button>
            )}
            {hasPermission('dues.write') && (
              <Button icon={<DollarOutlined />} onClick={() => {
                dueForm.setFieldsValue({ dueDate: dayjs().add(10, 'day'), transactionTypeCode: 'AIDAT' });
                setDueModal(true);
              }}>Borç Ekle</Button>
            )}
          </Space>
        }
      />

      <Row gutter={[16, 16]}>
        <Col xs={24} md={8}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }}>
            <div style={{ fontSize: 12, color: '#64748b' }}>Cari Bakiye</div>
            <div style={{ fontSize: 26, fontWeight: 750, marginTop: 4, color: (accounts?.reduce((s, a) => s + a.balance, 0) ?? 0) > 0 ? '#b91c1c' : '#15803d' }}>
              {money(accounts?.reduce((s, a) => s + a.balance, 0) ?? 0)}
            </div>
            <div style={{ fontSize: 12, color: '#94a3b8', marginTop: 2 }}>
              {villa.dueSummary.openDueCount} açık borç · {money(villa.dueSummary.totalDebt - villa.dueSummary.totalPaid)} kalan
            </div>
            <div className="soft-divider" />
            <Space size={[6, 6]} wrap>
              <StatusTag status={villa.status} labels={villaStatusLabels} />
              <Tag style={{ borderRadius: 999 }}>Net {number(villa.netArea)} m²</Tag>
              <Tag style={{ borderRadius: 999 }}>Brüt {number(villa.grossArea)} m²</Tag>
            </Space>
          </Card>
        </Col>
        <Col xs={24} md={16}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }}>
            <SectionTitle title="Hızlı Özet" hint="Aktif ilişkiler ve finansal durum" />
            <Row gutter={[16, 12]}>
              <Col span={8}>
                <div className="tiny-label">Malik</div>
                <div style={{ fontWeight: 600, marginTop: 3 }}>{villa.owners.filter((o) => o.isActive).length} kişi</div>
                <div style={{ fontSize: 11.5, color: '#94a3b8' }}>Hisse toplamı %{number(totalShare, 2)}</div>
              </Col>
              <Col span={8}>
                <div className="tiny-label">Kiracı</div>
                <div style={{ fontWeight: 600, marginTop: 3 }}>{villa.tenants.filter((t) => t.isActive).length} kişi</div>
                <div style={{ fontSize: 11.5, color: '#94a3b8' }}>
                  {villa.tenants.find((t) => t.isActive)?.startDate ? `Başlangıç ${date(villa.tenants.find((t) => t.isActive)?.startDate)}` : 'Aktif kira yok'}
                </div>
              </Col>
              <Col span={8}>
                <div className="tiny-label">Araç</div>
                <div style={{ fontWeight: 600, marginTop: 3 }}>{villa.vehicles.length} kayıt</div>
                <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{villa.vehicles.map((v) => v.plate).join(', ') || 'Kayıt yok'}</div>
              </Col>
              <Col span={24}>
                <div style={{ padding: '10px 12px', borderRadius: 12, background: '#f8fbfa', border: '1px solid #e8f1ef', fontSize: 12.5, color: '#47615e' }}>
                  Toplam tahakkuk: <b>{money(villa.dueSummary.totalDebt)}</b> · Tahsil edilen: <b>{money(villa.dueSummary.totalPaid)}</b>
                  {villa.dueSummary.oldestDueDate ? <> · En eski vade: <b>{date(villa.dueSummary.oldestDueDate)}</b></> : null}
                </div>
              </Col>
            </Row>
          </Card>
        </Col>
      </Row>

      <Card variant="borderless" style={{ marginTop: 16 }} styles={{ body: { paddingTop: 4 } }}>
        <Tabs
          defaultActiveKey="general"
          items={[
            {
              key: 'general', label: 'Genel Bilgiler', children: (
                <Row gutter={[24, 16]}>
                  <Col xs={24} lg={12}>
                    <Descriptions column={1} size="small" bordered
                      items={[
                        { key: 'no', label: 'Villa No', children: villa.villaNo },
                        { key: 'block', label: 'Blok', children: villa.blockName ?? '-' },
                        { key: 'addr', label: 'Adres', children: villa.address ?? '-' },
                        { key: 'room', label: 'Oda / Kat', children: `${villa.roomCount ?? '-'} / ${villa.floor ?? '-'}` },
                        { key: 'net', label: 'Net / Brüt Alan', children: `${number(villa.netArea)} / ${number(villa.grossArea)} m²` },
                        { key: 'notes', label: 'Notlar', children: villa.notes ?? '-' },
                      ]}
                    />
                  </Col>
                  <Col xs={24} lg={12}>
                    <SectionTitle title="Cari Hesaplar" hint="Villaya bağlı tüm cari hesaplar" />
                    <Table rowKey="accountId" size="small" pagination={false} dataSource={accounts ?? []} columns={accountColumns} />
                  </Col>
                </Row>
              ),
            },
            {
              key: 'owners', label: `Malikler (${villa.owners.length})`, children: (
                <div>
                  <div style={{ display: 'flex', justifyContent: 'flex-end', marginBottom: 12 }}>
                    {hasPermission('owners.write') && (
                      <Button type="primary" size="small" icon={<UserAddOutlined />} onClick={() => setOwnerModal(true)}>Malik Ekle</Button>
                    )}
                  </div>
                  <Table
                    rowKey="villaOwnerId"
                    size="small"
                    pagination={false}
                    dataSource={villa.owners}
                    columns={[
                      { title: 'Malik', dataIndex: 'fullName', render: (v, row) => <a onClick={() => navigate(`/owners?open=${row.ownerId}`)}>{v}</a> },
                      { title: 'Telefon', dataIndex: 'phone', width: 150 },
                      { title: 'Hisse', dataIndex: 'shareRatio', width: 90, align: 'right', render: (v) => `%${number(v, 2)}` },
                      { title: 'Başlangıç', dataIndex: 'startDate', width: 110, render: (v) => date(v) },
                      { title: 'Bitiş', dataIndex: 'endDate', width: 110, render: (v) => date(v) },
                      { title: 'Durum', dataIndex: 'isActive', width: 100, render: (v) => <Tag color={v ? 'green' : 'default'} style={{ borderRadius: 999 }}>{v ? 'Aktif' : 'Geçmiş'}</Tag> },
                      {
                        title: '', width: 110, align: 'right',
                        render: (_, row) => row.isActive && hasPermission('owners.write') ? (
                          <Button danger size="small" type="link" onClick={() => Modal.confirm({
                            title: 'Malik ilişkisi sonlandırılsın mı?',
                            content: 'Tarihsel sahiplik korunur; ilişki bugün itibarıyla kapatılır.',
                            okText: 'Sonlandır', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                            onOk: () => endOwnerMutation.mutate(row.villaOwnerId),
                          })}>Sonlandır</Button>
                        ) : null,
                      },
                    ]}
                  />
                </div>
              ),
            },
            {
              key: 'tenants', label: `Kiracılar (${villa.tenants.length})`, children: (
                <div>
                  <div style={{ display: 'flex', justifyContent: 'flex-end', marginBottom: 12 }}>
                    {hasPermission('tenants.write') && (
                      <Button type="primary" size="small" icon={<UserAddOutlined />} onClick={() => setTenantModal(true)}>Kiracı Ekle</Button>
                    )}
                  </div>
                  <Table
                    rowKey="villaTenantId"
                    size="small"
                    pagination={false}
                    dataSource={villa.tenants}
                    columns={[
                      { title: 'Kiracı', dataIndex: 'fullName', render: (v, row) => <a onClick={() => navigate(`/tenants?open=${row.tenantId}`)}>{v}</a> },
                      { title: 'Telefon', dataIndex: 'phone', width: 150 },
                      { title: 'Kira', dataIndex: 'rentAmount', width: 130, align: 'right', render: (v) => v ? money(v) : '-' },
                      { title: 'Başlangıç', dataIndex: 'startDate', width: 110, render: (v) => date(v) },
                      { title: 'Bitiş', dataIndex: 'endDate', width: 110, render: (v) => date(v) },
                      { title: 'Durum', dataIndex: 'isActive', width: 100, render: (v) => <Tag color={v ? 'green' : 'default'} style={{ borderRadius: 999 }}>{v ? 'Aktif' : 'Geçmiş'}</Tag> },
                      {
                        title: '', width: 110, align: 'right',
                        render: (_, row) => row.isActive && hasPermission('tenants.write') ? (
                          <Button danger size="small" type="link" onClick={() => Modal.confirm({
                            title: 'Kira ilişkisi sonlandırılsın mı?',
                            content: 'Kiracı çıkış tarihi bugün olarak kaydedilir.',
                            okText: 'Sonlandır', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                            onOk: () => endTenantMutation.mutate(row.villaTenantId),
                          })}>Sonlandır</Button>
                        ) : null,
                      },
                    ]}
                  />
                </div>
              ),
            },
            {
              key: 'statement', label: 'Cari Ekstre', children: (
                <div>
                  <Space style={{ marginBottom: 12 }} wrap>
                    <DatePicker.RangePicker
                      value={statementRange}
                      format="DD.MM.YYYY"
                      onChange={(values) => {
                        if (values?.[0] && values?.[1]) setStatementRange([values[0], values[1]]);
                      }}
                    />
                    <Tag style={{ borderRadius: 999 }}>Açılış: {money(statement?.openingBalance)}</Tag>
                    <Tag color="red" style={{ borderRadius: 999 }}>Borç: {money(statement?.totalDebit)}</Tag>
                    <Tag color="green" style={{ borderRadius: 999 }}>Alacak: {money(statement?.totalCredit)}</Tag>
                    <Tag color="blue" style={{ borderRadius: 999 }}>Kapanış: {money(statement?.closingBalance)}</Tag>
                  </Space>
                  <Table
                    rowKey="id"
                    size="small"
                    loading={statementLoading}
                    dataSource={statement?.lines ?? []}
                    pagination={{ pageSize: 50, showSizeChanger: false, showTotal: (t) => `${t} hareket` }}
                    columns={[
                      { title: 'Tarih', dataIndex: 'date', width: 110, render: (v) => date(v) },
                      { title: 'İşlem', dataIndex: 'typeName', width: 150 },
                      { title: 'Açıklama', dataIndex: 'description' },
                      { title: 'Borç', dataIndex: 'debit', width: 130, align: 'right', render: (v) => v ? <span style={{ color: '#b91c1c' }}>{money(v)}</span> : '-' },
                      { title: 'Alacak', dataIndex: 'credit', width: 130, align: 'right', render: (v) => v ? <span style={{ color: '#15803d' }}>{money(v)}</span> : '-' },
                      { title: 'Bakiye', dataIndex: 'balance', width: 140, align: 'right', render: (v) => <b>{money(v)}</b> },
                    ]}
                    footer={() => (
                      <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 24, fontSize: 13 }}>
                        <span>Açılış: <b>{money(statement?.openingBalance)}</b></span>
                        <span>Kapanış: <b>{money(statement?.closingBalance)}</b></span>
                      </div>
                    )}
                  />
                </div>
              ),
            },
            {
              key: 'dues', label: `Borçlar (${dues?.length ?? 0})`, children: (
                <Table rowKey="dueId" size="small" loading={duesLoading} dataSource={dues ?? []} columns={dueColumns}
                  pagination={{ pageSize: 20, showSizeChanger: false }}
                  rowClassName={(row) => row.isOverdue ? 'table-row-overdue' : ''} />
              ),
            },
            {
              key: 'vehicles', label: `Araçlar (${villa.vehicles.length})`, children: villa.vehicles.length === 0
                ? <EmptyBlock description="Kayıtlı araç bulunmuyor." />
                : (
                  <Row gutter={[12, 12]}>
                    {villa.vehicles.map((vehicle) => (
                      <Col xs={24} md={8} key={vehicle.vehicleId}>
                        <Card size="small" style={{ borderRadius: 12 }}>
                          <Space>
                            <CarOutlined style={{ fontSize: 20, color: '#0f766e' }} />
                            <div>
                              <div style={{ fontWeight: 700 }}>{vehicle.plate}</div>
                              <div style={{ fontSize: 12, color: '#64748b' }}>{vehicle.brand} {vehicle.model} · {vehicle.color}</div>
                            </div>
                          </Space>
                        </Card>
                      </Col>
                    ))}
                  </Row>
                ),
            },
          ]}
        />
      </Card>

      <NewCollectionModal open={collectionOpen} onClose={() => setCollectionOpen(false)} villaId={villaId}
        onCreated={() => {
          queryClient.invalidateQueries({ queryKey: ['villa', villaId] });
          queryClient.invalidateQueries({ queryKey: ['villa-dues', villaId] });
          queryClient.invalidateQueries({ queryKey: ['villa-statement', villaId] });
        }} />

      <Modal
        open={ownerModal}
        title="Villaya Malik Ekle"
        onCancel={() => setOwnerModal(false)}
        onOk={() => ownerForm.submit()}
        okText="Ekle" cancelText="Vazgeç" confirmLoading={assignOwnerMutation.isPending} destroyOnHidden
      >
        <Form form={ownerForm} layout="vertical" onFinish={(values) => assignOwnerMutation.mutate(values)} style={{ marginTop: 12 }}>
          <Form.Item name="ownerId" label="Malik" rules={[{ required: true, message: 'Malik seçin.' }]}>
            <Select
              showSearch filterOption={false} placeholder="Malik ara..."
              onSearch={setOwnerSearch}
              options={(ownerOptions?.items ?? []).map((o: OwnerListItem) => ({ value: o.ownerId, label: `${o.fullName}${o.villaNos ? ` · ${o.villaNos}` : ''}` }))}
            />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="shareRatio" label="Hisse Oranı (%)" initialValue={100} rules={[{ required: true, message: 'Hisse girin.' }]}>
                <InputNumber min={0.01} max={100} precision={2} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="startDate" label="Başlangıç Tarihi" initialValue={dayjs()}>
                <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" />
              </Form.Item>
            </Col>
          </Row>
          <div style={{ fontSize: 12, color: '#64748b' }}>Aktif hisse toplamı %100’ü aşamaz. Mevcut aktif hisse: %{number(totalShare, 2)}</div>
        </Form>
      </Modal>

      <Modal
        open={tenantModal}
        title="Villaya Kiracı Ekle"
        onCancel={() => setTenantModal(false)}
        onOk={() => tenantForm.submit()}
        okText="Ekle" cancelText="Vazgeç" confirmLoading={assignTenantMutation.isPending} destroyOnHidden
      >
        <Form form={tenantForm} layout="vertical" onFinish={(values) => assignTenantMutation.mutate(values)} style={{ marginTop: 12 }}>
          <Form.Item name="tenantId" label="Kiracı" rules={[{ required: true, message: 'Kiracı seçin.' }]}>
            <Select
              showSearch filterOption={false} placeholder="Kiracı ara..."
              onSearch={setTenantSearch}
              options={(tenantOptions?.items ?? []).map((t: TenantListItem) => ({ value: t.tenantId, label: `${t.fullName}${t.villaNos ? ` · ${t.villaNos}` : ''}` }))}
            />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="startDate" label="Kira Başlangıcı" initialValue={dayjs()}>
                <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="rentAmount" label="Aylık Kira (₺)">
                <InputNumber style={{ width: '100%' }} min={0} precision={2} />
              </Form.Item>
            </Col>
          </Row>
          <div style={{ fontSize: 12, color: '#64748b' }}>Mevcut aktif kiracı varsa kira dönemi seçilen tarihte sonlandırılır.</div>
        </Form>
      </Modal>

      <Modal
        open={dueModal}
        title="Manuel Borç Ekle"
        onCancel={() => setDueModal(false)}
        onOk={() => dueForm.submit()}
        okText="Kaydet" cancelText="Vazgeç" confirmLoading={createDueMutation.isPending} destroyOnHidden
      >
        <Form form={dueForm} layout="vertical" onFinish={(values) => createDueMutation.mutate(values)} style={{ marginTop: 12 }}>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="transactionTypeCode" label="Borç Türü" rules={[{ required: true }]}>
                <Select options={[
                  { value: 'AIDAT', label: 'Aidat' },
                  { value: 'EK_AIDAT', label: 'Ek Aidat' },
                  { value: 'CEZA', label: 'Ceza' },
                  { value: 'BORC', label: 'Diğer Borç' },
                ]} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="amount" label="Tutar (₺)" rules={[{ required: true, message: 'Tutar girin.' }]}>
                <InputNumber style={{ width: '100%' }} min={0.01} precision={2} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="description" label="Açıklama" rules={[{ required: true, message: 'Açıklama girin.' }]}>
            <Input placeholder="Örn. Ortak alan hasar bedeli" />
          </Form.Item>
          <Form.Item name="dueDate" label="Vade Tarihi" rules={[{ required: true }]}>
            <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
