import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Alert, Button, Card, Col, DatePicker, Form, Input, InputNumber, Modal, Row, Segmented, Select, Space, Statistic, Switch,
  Table, Tag, Tooltip, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  CalculatorOutlined, CheckCircleOutlined, DeleteOutlined, DollarOutlined, EditOutlined, PlusOutlined,
  ReloadOutlined, RocketOutlined, ThunderboltOutlined,
} from '@ant-design/icons';
import dayjs, { type Dayjs } from 'dayjs';
import { dueApi, dueDefinitionApi, villaApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader, StatusTag } from '../../components/ui';
import { date, dueStatusLabels, money, monthLabel, number } from '../../utils/format';
import type { DueDefinition, DueItem, DuePreview, GenerateResult } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function DuesPage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();

  const [activeTab, setActiveTab] = useState<'dues' | 'definitions'>('dues');
  const [filters, setFilters] = useState<{ search?: string; period?: string; status?: string; onlyOverdue?: boolean }>({});
  const [pagination, setPagination] = useState({ page: 1, pageSize: 20 });
  const [searchText, setSearchText] = useState('');

  const [definitionModal, setDefinitionModal] = useState(false);
  const [editingDefinition, setEditingDefinition] = useState<DueDefinition | null>(null);
  const [definitionForm] = Form.useForm();
  const scope = Form.useWatch('scope', definitionForm);

  const [previewDefinition, setPreviewDefinition] = useState<DueDefinition | null>(null);
  const [preview, setPreview] = useState<DuePreview | null>(null);
  const [previewLoading, setPreviewLoading] = useState(false);
  const [generateResult, setGenerateResult] = useState<GenerateResult | null>(null);

  const [manualModal, setManualModal] = useState(false);
  const [manualForm] = Form.useForm();

  const dueParams = {
    page: pagination.page, pageSize: pagination.pageSize,
    search: filters.search, period: filters.period, status: filters.status, onlyOverdue: filters.onlyOverdue,
  };

  const { data: dues, isLoading, isFetching, refetch } = useQuery({
    queryKey: ['dues', dueParams], queryFn: () => dueApi.list(dueParams),
  });

  const { data: definitions, isLoading: definitionsLoading, refetch: refetchDefinitions } = useQuery({
    queryKey: ['due-definitions'], queryFn: dueDefinitionApi.list,
  });

  const { data: blocks } = useQuery({ queryKey: ['blocks'], queryFn: villaApi.blocks });
  const { data: villaOptions } = useQuery({ queryKey: ['villa-lookup-all'], queryFn: () => villaApi.lookup() });

  const saveDefinitionMutation = useMutation({
    mutationFn: (values: Record<string, unknown>) =>
      editingDefinition ? dueDefinitionApi.update(editingDefinition.dueDefinitionId, values) : dueDefinitionApi.create(values),
    onSuccess: () => {
      messageApi.success(editingDefinition ? 'Aidat tanımı güncellendi.' : 'Aidat tanımı oluşturuldu.');
      setDefinitionModal(false);
      setEditingDefinition(null);
      definitionForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['due-definitions'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteDefinitionMutation = useMutation({
    mutationFn: (id: number) => dueDefinitionApi.remove(id),
    onSuccess: () => { messageApi.success('Tanım silindi.'); queryClient.invalidateQueries({ queryKey: ['due-definitions'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const generateMutation = useMutation({
    mutationFn: (id: number) => dueDefinitionApi.generate(id),
    onSuccess: (result) => {
      setGenerateResult(result);
      queryClient.invalidateQueries({ queryKey: ['dues'] });
      queryClient.invalidateQueries({ queryKey: ['due-definitions'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const interestMutation = useMutation({
    mutationFn: () => dueApi.applyInterest(),
    onSuccess: (result) => {
      messageApi.success(`${result.affectedCount} borç için ${money(result.totalInterest)} faiz uygulandı.`);
      queryClient.invalidateQueries({ queryKey: ['dues'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const manualDueMutation = useMutation({
    mutationFn: (values: Record<string, unknown>) => dueApi.createManual(values),
    onSuccess: () => {
      messageApi.success('Borç kaydı oluşturuldu.');
      setManualModal(false);
      manualForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['dues'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const openPreview = async (definition: DueDefinition) => {
    setPreviewDefinition(definition);
    setGenerateResult(null);
    setPreviewLoading(true);
    try {
      setPreview(await dueDefinitionApi.preview(definition.dueDefinitionId));
    } catch (error) {
      messageApi.error(getErrorMessage(error));
      setPreviewDefinition(null);
    } finally {
      setPreviewLoading(false);
    }
  };

  const dueColumns: ColumnsType<DueItem> = [
    { title: 'Villa', dataIndex: 'villaNo', width: 90, render: (v) => <Tag style={{ borderRadius: 6 }}>{v}</Tag> },
    { title: 'Açıklama', dataIndex: 'description', ellipsis: true },
    { title: 'Dönem', dataIndex: 'period', width: 110, render: (v) => monthLabel(v) },
    { title: 'Vade', dataIndex: 'dueDate', width: 110, render: (v, row) => (
      <span style={{ color: row.isOverdue ? '#dc2626' : undefined }}>
        {date(v)} {row.isOverdue && <Tooltip title="Vadesi geçmiş"><ThunderboltOutlined /></Tooltip>}
      </span>
    ) },
    { title: 'Tutar', dataIndex: 'amount', width: 120, align: 'right', render: (v) => money(v) },
    { title: 'Faiz', dataIndex: 'interestAmount', width: 100, align: 'right', render: (v) => v ? money(v) : '-' },
    { title: 'Ödenen', dataIndex: 'paidAmount', width: 120, align: 'right', render: (v) => money(v) },
    { title: 'Kalan', dataIndex: 'remainingAmount', width: 130, align: 'right', render: (v: number) => <b style={{ color: v > 0 ? '#b91c1c' : '#15803d' }}>{money(v)}</b> },
    { title: 'Durum', dataIndex: 'status', width: 120, render: (v: string) => <StatusTag status={v} labels={dueStatusLabels} /> },
  ];

  const definitionColumns: ColumnsType<DueDefinition> = [
    {
      title: 'Tanım', dataIndex: 'name',
      render: (v, row) => (
        <div>
          <div style={{ fontWeight: 600 }}>{v}</div>
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{monthLabel(row.period)} · vade {date(row.dueDate)}</div>
        </div>
      ),
    },
    { title: 'Tutar', dataIndex: 'amount', width: 130, align: 'right', render: (v) => money(v) },
    {
      title: 'Kapsam', dataIndex: 'scope', width: 150,
      render: (v: string) => <Tag style={{ borderRadius: 999 }}>{v === 'AllVillas' ? 'Tüm Villalar' : v === 'Block' ? 'Blok' : 'Seçili Villalar'}</Tag>,
    },
    { title: 'Üretilen', dataIndex: 'generatedDueCount', width: 110, align: 'right', render: (v) => number(v) },
    { title: 'Toplam', dataIndex: 'generatedTotal', width: 150, align: 'right', render: (v) => money(v) },
    {
      title: 'Durum', dataIndex: 'isGenerated', width: 120,
      render: (v) => <Tag color={v ? 'green' : 'gold'} style={{ borderRadius: 999 }}>{v ? 'Üretildi' : 'Bekliyor'}</Tag>,
    },
    {
      title: '', width: 190, align: 'right',
      render: (_, row) => (
        <Space size={2}>
          {hasPermission('dues.write') && (
            <>
              <Tooltip title="Borç üret">
                <Button size="small" type="primary" ghost icon={<RocketOutlined />} onClick={() => openPreview(row)}>
                  Üret
                </Button>
              </Tooltip>
              {!row.isGenerated && (
                <Tooltip title="Düzenle">
                  <Button size="small" type="text" icon={<EditOutlined />} onClick={() => {
                    setEditingDefinition(row);
                    definitionForm.setFieldsValue({
                      ...row,
                      period: dayjs(`${row.period}-01`),
                      dueDate: dayjs(row.dueDate),
                      blockIds: row.blockIds ? row.blockIds.split(',').map(Number) : undefined,
                      villaIds: row.villaIds ? row.villaIds.split(',').map(Number) : undefined,
                    });
                    setDefinitionModal(true);
                  }} />
                </Tooltip>
              )}
              <Tooltip title="Sil">
                <Button size="small" type="text" danger icon={<DeleteOutlined />} onClick={() => Modal.confirm({
                  title: 'Tanım silinsin mi?', content: 'Üretilmiş borcu bulunan tanımlar silinemez.',
                  okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                  onOk: () => deleteDefinitionMutation.mutate(row.dueDefinitionId),
                })} />
              </Tooltip>
            </>
          )}
        </Space>
      ),
    },
  ];

  const periods = Array.from({ length: 18 }).map((_, i) => {
    const value = dayjs().subtract(i, 'month').format('YYYY-MM');
    return { value, label: monthLabel(value) };
  });

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<DollarOutlined />}
        title="Aidat ve Borç Yönetimi"
        subtitle="Dönemsel aidat tanımları, toplu borç üretimi ve gecikme faizi"
        extra={
          <Space wrap>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => { refetch(); refetchDefinitions(); }}>Yenile</Button>
            {hasPermission('dues.write') && (
              <>
                <Button icon={<CalculatorOutlined />} loading={interestMutation.isPending} onClick={() => interestMutation.mutate()}>
                  Gecikme Faizi Uygula
                </Button>
                <Button icon={<PlusOutlined />} onClick={() => {
                  manualForm.setFieldsValue({ dueDate: dayjs().add(10, 'day'), transactionTypeCode: 'EK_AIDAT' });
                  setManualModal(true);
                }}>Manuel Borç</Button>
                <Button type="primary" icon={<PlusOutlined />} onClick={() => {
                  setEditingDefinition(null);
                  definitionForm.resetFields();
                  definitionForm.setFieldsValue({ scope: 'AllVillas', period: dayjs(), dueDate: dayjs().add(10, 'day') });
                  setDefinitionModal(true);
                }}>Yeni Aidat Tanımı</Button>
              </>
            )}
          </Space>
        }
      />

      <Card variant="borderless" styles={{ body: { paddingTop: 4 } }}>
        <Segmented
          value={activeTab}
          onChange={(value) => setActiveTab(value as 'dues' | 'definitions')}
          options={[
            { value: 'dues', label: 'Borç Listesi' },
            { value: 'definitions', label: 'Aidat Tanımları' },
          ]}
          style={{ marginBottom: 14 }}
        />

        {activeTab === 'dues' ? (
          <div>
            <Space wrap style={{ marginBottom: 14 }}>
              <Input.Search allowClear placeholder="Villa no veya açıklama ara..." style={{ width: 280 }}
                value={searchText} onChange={(e) => setSearchText(e.target.value)}
                onSearch={(value) => { setFilters((prev) => ({ ...prev, search: value || undefined })); setPagination((p) => ({ ...p, page: 1 })); }} />
              <Select allowClear placeholder="Dönem" style={{ width: 150 }} options={periods}
                value={filters.period} onChange={(value) => { setFilters((prev) => ({ ...prev, period: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
              <Select allowClear placeholder="Durum" style={{ width: 160 }}
                options={Object.entries(dueStatusLabels).map(([value, label]) => ({ value, label }))}
                value={filters.status} onChange={(value) => { setFilters((prev) => ({ ...prev, status: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
              <Space size={6}>
                <Switch size="small" checked={filters.onlyOverdue} onChange={(checked) => {
                  setFilters((prev) => ({ ...prev, onlyOverdue: checked || undefined }));
                  setPagination((p) => ({ ...p, page: 1 }));
                }} />
                <span style={{ fontSize: 13, color: '#64748b' }}>Sadece gecikmişler</span>
              </Space>
            </Space>

            <Table rowKey="dueId" loading={isLoading} dataSource={dues?.items ?? []} columns={dueColumns} size="middle"
              scroll={{ x: 1100 }}
              pagination={{
                current: dues?.page ?? 1, pageSize: dues?.pageSize ?? 20, total: dues?.totalCount ?? 0,
                showSizeChanger: true, showTotal: (total) => `${number(total)} borç`,
                onChange: (page, pageSize) => setPagination({ page, pageSize }),
              }} />
          </div>
        ) : (
          <Table rowKey="dueDefinitionId" loading={definitionsLoading} dataSource={definitions ?? []} columns={definitionColumns}
            size="middle" pagination={{ pageSize: 20, showSizeChanger: false }} />
        )}
      </Card>

      {/* Tanım formu */}
      <Modal
        open={definitionModal}
        title={editingDefinition ? 'Aidat Tanımı Düzenle' : 'Yeni Aidat Tanımı'}
        onCancel={() => { setDefinitionModal(false); setEditingDefinition(null); }}
        onOk={() => definitionForm.submit()}
        okText={editingDefinition ? 'Güncelle' : 'Oluştur'}
        cancelText="Vazgeç" confirmLoading={saveDefinitionMutation.isPending} destroyOnHidden width={620}
      >
        <Form form={definitionForm} layout="vertical" style={{ marginTop: 12 }}
          onFinish={(values) => {
            const payload = {
              name: values.name,
              amount: values.amount,
              period: (values.period as Dayjs).format('YYYY-MM'),
              dueDate: (values.dueDate as Dayjs).format('YYYY-MM-DD'),
              scope: values.scope,
              blockIds: Array.isArray(values.blockIds) ? values.blockIds.join(',') : null,
              villaIds: Array.isArray(values.villaIds) ? values.villaIds.join(',') : null,
              description: values.description,
            };
            saveDefinitionMutation.mutate(payload);
          }}>
          <Form.Item name="name" label="Tanım Adı" rules={[{ required: true, message: 'Tanım adı zorunludur.' }]}>
            <Input placeholder="Örn. Aylık Aidat" />
          </Form.Item>
          <Row gutter={12}>
            <Col span={8}>
              <Form.Item name="amount" label="Kişi Başı Tutar (₺)" rules={[{ required: true, message: 'Tutar girin.' }]}>
                <InputNumber style={{ width: '100%' }} min={0.01} precision={2} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="period" label="Dönem" rules={[{ required: true, message: 'Dönem seçin.' }]}>
                <DatePicker picker="month" style={{ width: '100%' }} format="MMMM YYYY" />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="dueDate" label="Vade Tarihi" rules={[{ required: true, message: 'Vade tarihi seçin.' }]}>
                <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="scope" label="Kapsam" rules={[{ required: true }]}>
            <Select options={[
              { value: 'AllVillas', label: 'Tüm aktif villalar (251)' },
              { value: 'Block', label: 'Seçili bloklar' },
              { value: 'SelectedVillas', label: 'Seçili villalar' },
            ]} />
          </Form.Item>
          {scope === 'Block' && (
            <Form.Item name="blockIds" label="Bloklar" rules={[{ required: true, message: 'Blok seçin.' }]}>
              <Select mode="multiple" options={(blocks ?? []).map((b) => ({ value: b.blockId, label: b.name }))} />
            </Form.Item>
          )}
          {scope === 'SelectedVillas' && (
            <Form.Item name="villaIds" label="Villalar" rules={[{ required: true, message: 'Villa seçin.' }]}>
              <Select mode="multiple" showSearch optionFilterProp="label"
                options={(villaOptions ?? []).map((v) => ({ value: v.villaId, label: v.villaNo }))} />
            </Form.Item>
          )}
          <Form.Item name="description" label="Açıklama"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>

      {/* Üretim önizleme */}
      <Modal
        open={!!previewDefinition}
        title="Toplu Borç Üretimi"
        onCancel={() => { setPreviewDefinition(null); setPreview(null); setGenerateResult(null); }}
        width={860}
        destroyOnHidden
        footer={generateResult ? [
          <Button key="close" type="primary" onClick={() => { setPreviewDefinition(null); setPreview(null); setGenerateResult(null); }}>Tamam</Button>,
        ] : [
          <Button key="cancel" onClick={() => { setPreviewDefinition(null); setPreview(null); }}>Vazgeç</Button>,
          <Button key="generate" type="primary" loading={generateMutation.isPending}
            disabled={!preview || preview.targetCount === preview.alreadyGeneratedCount}
            onClick={() => previewDefinition && generateMutation.mutate(previewDefinition.dueDefinitionId)}>
            {preview ? `${number(preview.targetCount - preview.alreadyGeneratedCount)} villa için üret` : 'Üret'}
          </Button>,
        ]}
      >
        {previewLoading && <div style={{ padding: 30, textAlign: 'center' }}>Önizleme hazırlanıyor...</div>}

        {preview && !generateResult && (
          <div>
            <Row gutter={16} style={{ marginBottom: 16 }}>
              <Col span={6}><Statistic title="Hedef Villa" value={preview.targetCount} /></Col>
              <Col span={6}><Statistic title="Zaten Üretilmiş" value={preview.alreadyGeneratedCount} valueStyle={{ color: '#f59e0b' }} /></Col>
              <Col span={12}><Statistic title="Üretilecek Toplam" value={preview.totalAmount} precision={2} prefix="₺" valueStyle={{ color: '#0f766e' }} /></Col>
            </Row>
            <Alert type="info" showIcon style={{ marginBottom: 12 }}
              message="Mükerrer kontrolü"
              description="Aynı villa, tanım ve dönem için daha önce borç üretilmiş kayıtlar atlanır. İşlem sonunda sonuç raporu gösterilir." />
            <Table
              rowKey="villaId" size="small" dataSource={preview.items} pagination={{ pageSize: 10, showSizeChanger: false }}
              columns={[
                { title: 'Villa', dataIndex: 'villaNo', width: 100 },
                { title: 'Blok', dataIndex: 'blockName', width: 100 },
                { title: 'Tutar', dataIndex: 'amount', align: 'right', render: (v) => money(v) },
                {
                  title: 'Durum', dataIndex: 'alreadyGenerated', width: 160,
                  render: (v) => v ? <Tag color="orange" style={{ borderRadius: 999 }}>Mükerrer - atlanacak</Tag>
                    : <Tag color="green" style={{ borderRadius: 999 }}>Yeni</Tag>,
                },
              ]}
            />
          </div>
        )}

        {generateResult && (
          <div>
            <Alert type="success" showIcon icon={<CheckCircleOutlined />} style={{ marginBottom: 16 }}
              message="Borç üretimi tamamlandı"
              description={`${generateResult.createdCount} villa için borç oluşturuldu, ${generateResult.skippedCount} kayıt atlandı.`} />
            <Row gutter={16}>
              <Col span={8}><Statistic title="Oluşturulan" value={generateResult.createdCount} /></Col>
              <Col span={8}><Statistic title="Atlanan" value={generateResult.skippedCount} /></Col>
              <Col span={8}><Statistic title="Toplam Tutar" value={generateResult.totalAmount} precision={2} prefix="₺" /></Col>
            </Row>
            {generateResult.errors.length > 0 && (
              <Alert type="warning" style={{ marginTop: 16 }} message="Uyarılar"
                description={<ul style={{ margin: 0, paddingLeft: 18 }}>{generateResult.errors.map((e) => <li key={e}>{e}</li>)}</ul>} />
            )}
          </div>
        )}
      </Modal>

      {/* Manuel borç */}
      <Modal open={manualModal} title="Manuel Borç Ekle" onCancel={() => setManualModal(false)}
        onOk={() => manualForm.submit()} okText="Kaydet" cancelText="Vazgeç"
        confirmLoading={manualDueMutation.isPending} destroyOnHidden>
        <Form form={manualForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => manualDueMutation.mutate({
          villaId: values.villaId, amount: values.amount, description: values.description,
          dueDate: (values.dueDate as Dayjs)?.format('YYYY-MM-DD'), transactionTypeCode: values.transactionTypeCode,
        })}>
          <Form.Item name="villaId" label="Villa" rules={[{ required: true, message: 'Villa seçin.' }]}>
            <Select showSearch optionFilterProp="label" placeholder="Villa ara..."
              options={(villaOptions ?? []).map((v) => ({ value: v.villaId, label: `${v.villaNo} · ${v.blockName ?? ''}` }))} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={8}>
              <Form.Item name="transactionTypeCode" label="Tür" rules={[{ required: true }]}>
                <Select options={[
                  { value: 'AIDAT', label: 'Aidat' }, { value: 'EK_AIDAT', label: 'Ek Aidat' },
                  { value: 'CEZA', label: 'Ceza' }, { value: 'BORC', label: 'Diğer' },
                ]} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="amount" label="Tutar (₺)" rules={[{ required: true, message: 'Tutar girin.' }]}>
                <InputNumber style={{ width: '100%' }} min={0.01} precision={2} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="dueDate" label="Vade" rules={[{ required: true }]}>
                <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="description" label="Açıklama" rules={[{ required: true, message: 'Açıklama girin.' }]}>
            <Input placeholder="Borç açıklaması" />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
