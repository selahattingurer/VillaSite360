import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, Col, DatePicker, Descriptions, Drawer, Form, Input, InputNumber, Modal, Row, Select, Space, Table, Tabs, Tag, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { BuildOutlined, CheckCircleOutlined, PlusOutlined, ReloadOutlined, ToolOutlined, WarningOutlined } from '@ant-design/icons';
import dayjs, { type Dayjs } from 'dayjs';
import { assetApi, hrApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader, StatusTag } from '../../components/ui';
import { assetStatusLabels, date, money, number } from '../../utils/format';
import type { AssetItem, MaintenancePlan } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function AssetsPage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();

  const [tab, setTab] = useState('assets');
  const [filters, setFilters] = useState<{ search?: string; categoryId?: number; status?: string }>({});
  const [pagination, setPagination] = useState({ page: 1, pageSize: 20 });
  const [assetModal, setAssetModal] = useState(false);
  const [editingAsset, setEditingAsset] = useState<AssetItem | null>(null);
  const [detailId, setDetailId] = useState<number | null>(null);
  const [planModal, setPlanModal] = useState(false);
  const [recordModal, setRecordModal] = useState(false);
  const [assetForm] = Form.useForm();
  const [planForm] = Form.useForm();
  const [recordForm] = Form.useForm();

  const params = { page: pagination.page, pageSize: pagination.pageSize, ...filters };
  const { data: assets, isLoading, isFetching, refetch } = useQuery({ queryKey: ['assets', params], queryFn: () => assetApi.list(params) });
  const { data: categories } = useQuery({ queryKey: ['asset-categories'], queryFn: assetApi.categories });
  const { data: plans, isLoading: plansLoading } = useQuery({ queryKey: ['maintenance-plans'], queryFn: () => assetApi.plans() });
  const { data: records, isLoading: recordsLoading } = useQuery({ queryKey: ['maintenance-records'], queryFn: () => assetApi.records() });
  const { data: employees } = useQuery({ queryKey: ['employees-lite'], queryFn: () => hrApi.employees({ page: 1, pageSize: 100 }) });
  const { data: assetOptions } = useQuery({ queryKey: ['asset-options'], queryFn: () => assetApi.list({ page: 1, pageSize: 200 }) });
  const { data: detail } = useQuery({ queryKey: ['asset', detailId], queryFn: () => assetApi.get(detailId!), enabled: !!detailId });

  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: ['assets'] });
    queryClient.invalidateQueries({ queryKey: ['asset'] });
    queryClient.invalidateQueries({ queryKey: ['maintenance-plans'] });
    queryClient.invalidateQueries({ queryKey: ['maintenance-records'] });
  };

  const saveAsset = useMutation({
    mutationFn: (values: Record<string, unknown>) => editingAsset ? assetApi.update(editingAsset.assetId, values) : assetApi.create(values),
    onSuccess: () => { messageApi.success(editingAsset ? 'Demirbaş güncellendi.' : 'Demirbaş oluşturuldu.'); setAssetModal(false); setEditingAsset(null); assetForm.resetFields(); invalidate(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  // Demirbaş kaydı pasife alınabilir
  const deleteAsset = useMutation({
    mutationFn: (id: number) => assetApi.remove(id),
    onSuccess: () => { messageApi.success('Demirbaş hizmet dışı bırakıldı.'); invalidate(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const createPlan = useMutation({
    mutationFn: (values: Record<string, unknown>) => assetApi.createPlan(values),
    onSuccess: () => { messageApi.success('Bakım planı oluşturuldu.'); setPlanModal(false); planForm.resetFields(); invalidate(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const createRecord = useMutation({
    mutationFn: (values: Record<string, unknown>) => assetApi.createRecord(values),
    onSuccess: () => { messageApi.success('Bakım kaydı eklendi.'); setRecordModal(false); recordForm.resetFields(); invalidate(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const columns: ColumnsType<AssetItem> = [
    {
      title: 'Demirbaş', dataIndex: 'assetName',
      render: (v, row) => (
        <div>
          <Button type="link" style={{ padding: 0, fontWeight: 600 }} onClick={() => setDetailId(row.assetId)}>{v}</Button>
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{row.assetCode} · {row.location ?? 'Konum yok'}</div>
        </div>
      ),
    },
    { title: 'Kategori', dataIndex: 'categoryName', width: 160, render: (v) => <Tag style={{ borderRadius: 999 }}>{v}</Tag> },
    { title: 'Zimmetli Personel', dataIndex: 'assignedEmployee', width: 180, render: (v) => v ?? '-' },
    {
      title: 'Sonraki Bakım', dataIndex: 'nextMaintenance', width: 140,
      render: (v) => v ? (
        <span style={{ color: dayjs(v).isBefore(dayjs()) ? '#dc2626' : undefined }}>{date(v)}</span>
      ) : '-',
    },
    { title: 'Alım Bedeli', dataIndex: 'purchaseAmount', width: 140, align: 'right', render: (v) => v ? money(v) : '-' },
    { title: 'Durum', dataIndex: 'status', width: 110, render: (v: string) => <StatusTag status={v} labels={assetStatusLabels} /> },
    {
      title: '', width: 80, align: 'right',
      render: (_, row) => hasPermission('assets.write') ? (
        <Space size={2}>
          <Button type="text" size="small" onClick={() => {
            setEditingAsset(row);
            assetForm.setFieldsValue({ ...row });
            setAssetModal(true);
          }}>Düzenle</Button>
          <Button type="text" size="small" danger onClick={() => Modal.confirm({
            title: 'Demirbaş hizmet dışı bırakılsın mı?',
            okText: 'Hizmet dışı', cancelText: 'Vazgeç', okButtonProps: { danger: true },
            onOk: () => deleteAsset.mutate(row.assetId),
          })}>Kaldır</Button>
        </Space>
      ) : null,
    },
  ];

  const planColumns: ColumnsType<MaintenancePlan> = [
    { title: 'Bakım Planı', dataIndex: 'title', render: (v, row) => (
      <div>
        <div style={{ fontWeight: 600 }}>{v}</div>
        <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{row.assetName} · {row.periodicityDays} günde bir</div>
      </div>
    ) },
    {
      title: 'Son Bakım', dataIndex: 'lastMaintenanceDate', width: 120, render: (v) => date(v),
    },
    {
      title: 'Sonraki Bakım', dataIndex: 'nextMaintenanceDate', width: 160,
      render: (v, row) => (
        <Space size={6}>
          <span style={{ color: row.isOverdue ? '#dc2626' : row.isDueSoon ? '#b45309' : undefined }}>{date(v)}</span>
          {row.isOverdue && <Tag color="red" icon={<WarningOutlined />} style={{ borderRadius: 999 }}>Gecikti</Tag>}
          {row.isDueSoon && !row.isOverdue && <Tag color="orange" style={{ borderRadius: 999 }}>Yaklaşıyor</Tag>}
        </Space>
      ),
    },
    { title: 'Tedarikçi', dataIndex: 'vendor', width: 160, render: (v) => v ?? '-' },
    { title: 'Tahmini Bedel', dataIndex: 'estimatedCost', width: 130, align: 'right', render: (v) => v ? money(v) : '-' },
  ];

  const recordColumns: ColumnsType<{ maintenanceRecordId: number; assetName: string; planTitle?: string | null; maintenanceDate: string; description: string; cost?: number | null; vendor?: string | null; performedBy?: string | null }> = [
    { title: 'Tarih', dataIndex: 'maintenanceDate', width: 110, render: (v) => date(v) },
    { title: 'Demirbaş', dataIndex: 'assetName', width: 200 },
    { title: 'Plan', dataIndex: 'planTitle', width: 180, render: (v) => v ?? '-' },
    { title: 'Açıklama', dataIndex: 'description', ellipsis: true },
    { title: 'Yapan', dataIndex: 'performedBy', width: 140, render: (v) => v ?? '-' },
    { title: 'Bedel', dataIndex: 'cost', width: 120, align: 'right', render: (v) => v ? money(v) : '-' },
  ];

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<BuildOutlined />}
        title="Demirbaş ve Bakım Yönetimi"
        subtitle="Varlık takibi, zimmet, periyodik bakım planları ve bakım geçmişi"
        extra={
          <Space wrap>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('assets.write') && (
              <>
                <Button icon={<CheckCircleOutlined />} onClick={() => { recordForm.resetFields(); recordForm.setFieldsValue({ maintenanceDate: dayjs() }); setRecordModal(true); }}>
                  Bakım Kaydı
                </Button>
                <Button icon={<ToolOutlined />} onClick={() => { planForm.resetFields(); planForm.setFieldsValue({ periodicityDays: 90, startDate: dayjs() }); setPlanModal(true); }}>
                  Bakım Planı
                </Button>
                <Button type="primary" icon={<PlusOutlined />} onClick={() => {
                  setEditingAsset(null); assetForm.resetFields(); assetForm.setFieldsValue({ status: 'Active' }); setAssetModal(true);
                }}>Yeni Demirbaş</Button>
              </>
            )}
          </Space>
        }
      />

      <div className="stat-grid" style={{ marginBottom: 16 }}>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <div style={{ fontSize: 12, color: '#64748b' }}>Toplam Demirbaş</div>
          <div style={{ fontSize: 22, fontWeight: 700 }}>{number(assets?.totalCount)}</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <div style={{ fontSize: 12, color: '#64748b' }}>Aktif Bakım Planı</div>
          <div style={{ fontSize: 22, fontWeight: 700 }}>{number(plans?.filter((p) => p.isActive).length)}</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <div style={{ fontSize: 12, color: '#64748b' }}>Geciken Bakım</div>
          <div style={{ fontSize: 22, fontWeight: 700, color: '#b91c1c' }}>{number(plans?.filter((p) => p.isOverdue).length)}</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <div style={{ fontSize: 12, color: '#64748b' }}>Yaklaşan (7 gün)</div>
          <div style={{ fontSize: 22, fontWeight: 700, color: '#b45309' }}>{number(plans?.filter((p) => p.isDueSoon).length)}</div>
        </Card>
      </div>

      <Card variant="borderless" styles={{ body: { padding: 16 } }}>
        <Tabs activeKey={tab} onChange={setTab} items={[
          {
            key: 'assets', label: 'Demirbaşlar',
            children: (
              <div>
                <Space wrap style={{ marginBottom: 14 }}>
                  <Input.Search allowClear placeholder="Demirbaş adı, kodu veya konum..." style={{ width: 280 }}
                    onSearch={(value) => { setFilters((prev) => ({ ...prev, search: value || undefined })); setPagination((p) => ({ ...p, page: 1 })); }} />
                  <Select allowClear placeholder="Kategori" style={{ width: 170 }}
                    options={(categories ?? []).map((c) => ({ value: c.assetCategoryId, label: c.categoryName }))}
                    value={filters.categoryId}
                    onChange={(value) => { setFilters((prev) => ({ ...prev, categoryId: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
                  <Select allowClear placeholder="Durum" style={{ width: 150 }}
                    options={Object.entries(assetStatusLabels).map(([value, label]) => ({ value, label }))}
                    value={filters.status}
                    onChange={(value) => { setFilters((prev) => ({ ...prev, status: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
                </Space>
                <Table rowKey="assetId" loading={isLoading} dataSource={assets?.items ?? []} columns={columns} size="middle"
                  scroll={{ x: 1050 }}
                  pagination={{
                    current: assets?.page ?? 1, pageSize: assets?.pageSize ?? 20, total: assets?.totalCount ?? 0,
                    showSizeChanger: true, onChange: (page, pageSize) => setPagination({ page, pageSize }),
                  }} />
              </div>
            ),
          },
          {
            key: 'plans', label: `Bakım Planları (${plans?.length ?? 0})`,
            children: <Table rowKey="maintenancePlanId" loading={plansLoading} dataSource={plans ?? []} columns={planColumns}
              size="middle" pagination={{ pageSize: 20, showSizeChanger: false }} />,
          },
          {
            key: 'records', label: `Bakım Geçmişi (${records?.length ?? 0})`,
            children: <Table rowKey="maintenanceRecordId" loading={recordsLoading} dataSource={records ?? []} columns={recordColumns}
              size="middle" pagination={{ pageSize: 20, showSizeChanger: false }} />,
          },
        ]} />
      </Card>

      <Drawer open={!!detailId} onClose={() => setDetailId(null)} title="Demirbaş Kartı" width={680}>
        {detail && (
          <div>
            <div style={{ fontSize: 18, fontWeight: 700 }}>{detail.assetName}</div>
            <div style={{ fontSize: 12, color: '#94a3b8', marginBottom: 14 }}>{detail.assetCode} · {detail.categoryName}</div>
            <Descriptions column={2} size="small" bordered items={[
              { key: 'loc', label: 'Konum', children: detail.location ?? '-' },
              { key: 'serial', label: 'Seri No', children: detail.serialNumber ?? '-' },
              { key: 'purchase', label: 'Alım Tarihi', children: date(detail.purchaseDate) },
              { key: 'amount', label: 'Alım Bedeli', children: detail.purchaseAmount ? money(detail.purchaseAmount) : '-' },
              { key: 'warranty', label: 'Garanti Bitiş', children: date(detail.warrantyEndDate) },
              { key: 'assignee', label: 'Zimmetli', children: detail.assignedEmployeeName ?? '-' },
              { key: 'status', label: 'Durum', children: <StatusTag status={detail.status} labels={assetStatusLabels} /> },
              { key: 'notes', label: 'Notlar', children: detail.notes ?? '-' },
            ]} />
            <div style={{ marginTop: 18, fontWeight: 700 }}>Bakım Planları</div>
            <Table rowKey="maintenancePlanId" size="small" pagination={false} style={{ marginTop: 8 }}
              dataSource={detail.plans ?? []}
              columns={[
                { title: 'Plan', dataIndex: 'title' },
                { title: 'Sonraki', dataIndex: 'nextMaintenanceDate', width: 120, render: (v) => date(v) },
                { title: 'Durum', dataIndex: 'isOverdue', width: 100, render: (v: boolean) => <Tag color={v ? 'red' : 'green'} style={{ borderRadius: 999 }}>{v ? 'Gecikti' : 'Planlı'}</Tag> },
              ]} />
            <div style={{ marginTop: 18, fontWeight: 700 }}>Bakım Geçmişi</div>
            <Table rowKey="maintenanceRecordId" size="small" pagination={false} style={{ marginTop: 8 }}
              dataSource={detail.records ?? []}
              columns={[
                { title: 'Tarih', dataIndex: 'maintenanceDate', width: 110, render: (v) => date(v) },
                { title: 'Açıklama', dataIndex: 'description' },
                { title: 'Bedel', dataIndex: 'cost', width: 110, align: 'right', render: (v) => v ? money(v) : '-' },
              ]} />
          </div>
        )}
      </Drawer>

      <Modal open={assetModal} title={editingAsset ? 'Demirbaş Düzenle' : 'Yeni Demirbaş'} onCancel={() => { setAssetModal(false); setEditingAsset(null); }}
        onOk={() => assetForm.submit()} okText="Kaydet" cancelText="Vazgeç" confirmLoading={saveAsset.isPending} destroyOnHidden width={640}>
        <Form form={assetForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => saveAsset.mutate({
          ...values,
          purchaseDate: values.purchaseDate ? (values.purchaseDate as Dayjs).format('YYYY-MM-DD') : null,
          warrantyEndDate: values.warrantyEndDate ? (values.warrantyEndDate as Dayjs).format('YYYY-MM-DD') : null,
        })}>
          <Row gutter={12}>
            <Col span={8}><Form.Item name="assetCode" label="Kod" rules={[{ required: true, message: 'Kod girin.' }]}><Input /></Form.Item></Col>
            <Col span={16}><Form.Item name="assetName" label="Ad" rules={[{ required: true, message: 'Ad girin.' }]}><Input /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="assetCategoryId" label="Kategori" rules={[{ required: true, message: 'Kategori seçin.' }]}>
                <Select options={(categories ?? []).map((c) => ({ value: c.assetCategoryId, label: c.categoryName }))} />
              </Form.Item>
            </Col>
            <Col span={12}><Form.Item name="location" label="Konum"><Input /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="serialNumber" label="Seri No"><Input /></Form.Item></Col>
            <Col span={12}>
              <Form.Item name="assignedEmployeeId" label="Zimmetli Personel">
                <Select allowClear options={(employees?.items ?? []).map((e) => ({ value: e.employeeId, label: e.fullName }))} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={8}><Form.Item name="purchaseDate" label="Alım Tarihi"><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
            <Col span={8}><Form.Item name="purchaseAmount" label="Alım Bedeli"><InputNumber style={{ width: '100%' }} min={0} precision={2} /></Form.Item></Col>
            <Col span={8}><Form.Item name="warrantyEndDate" label="Garanti Bitiş"><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="status" label="Durum">
                <Select options={Object.entries(assetStatusLabels).map(([value, label]) => ({ value, label }))} />
              </Form.Item>
            </Col>
            <Col span={12}><Form.Item name="notes" label="Notlar"><Input /></Form.Item></Col>
          </Row>
        </Form>
      </Modal>

      <Modal open={planModal} title="Yeni Bakım Planı" onCancel={() => setPlanModal(false)} onOk={() => planForm.submit()}
        okText="Oluştur" cancelText="Vazgeç" confirmLoading={createPlan.isPending} destroyOnHidden>
        <Form form={planForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createPlan.mutate({
          ...values, startDate: values.startDate ? (values.startDate as Dayjs).format('YYYY-MM-DD') : null,
        })}>
          <Form.Item name="assetId" label="Demirbaş" rules={[{ required: true, message: 'Demirbaş seçin.' }]}>
            <Select showSearch optionFilterProp="label" options={(assetOptions?.items ?? []).map((a) => ({ value: a.assetId, label: `${a.assetName} · ${a.assetCode}` }))} />
          </Form.Item>
          <Form.Item name="title" label="Plan Başlığı" rules={[{ required: true, message: 'Başlık girin.' }]}><Input /></Form.Item>
          <Row gutter={12}>
            <Col span={8}><Form.Item name="periodicityDays" label="Periyot (gün)" rules={[{ required: true }]}><InputNumber style={{ width: '100%' }} min={1} /></Form.Item></Col>
            <Col span={8}><Form.Item name="startDate" label="Başlangıç"><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
            <Col span={8}><Form.Item name="estimatedCost" label="Tahmini Bedel"><InputNumber style={{ width: '100%' }} min={0} precision={2} /></Form.Item></Col>
          </Row>
          <Form.Item name="vendor" label="Tedarikçi"><Input /></Form.Item>
          <Form.Item name="notes" label="Notlar"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>

      <Modal open={recordModal} title="Bakım Kaydı Ekle" onCancel={() => setRecordModal(false)} onOk={() => recordForm.submit()}
        okText="Kaydet" cancelText="Vazgeç" confirmLoading={createRecord.isPending} destroyOnHidden>
        <Form form={recordForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createRecord.mutate({
          ...values, maintenanceDate: values.maintenanceDate ? (values.maintenanceDate as Dayjs).format('YYYY-MM-DD') : null,
        })}>
          <Form.Item name="assetId" label="Demirbaş" rules={[{ required: true, message: 'Demirbaş seçin.' }]}>
            <Select showSearch optionFilterProp="label" options={(assetOptions?.items ?? []).map((a) => ({ value: a.assetId, label: `${a.assetName} · ${a.assetCode}` }))} />
          </Form.Item>
          <Form.Item name="maintenancePlanId" label="İlgili Plan">
            <Select allowClear options={(plans ?? []).map((p) => ({ value: p.maintenancePlanId, label: `${p.assetName} · ${p.title}` }))} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={8}><Form.Item name="maintenanceDate" label="Tarih"><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
            <Col span={8}><Form.Item name="cost" label="Bedel"><InputNumber style={{ width: '100%' }} min={0} precision={2} /></Form.Item></Col>
            <Col span={8}><Form.Item name="performedBy" label="Yapan"><Input /></Form.Item></Col>
          </Row>
          <Form.Item name="vendor" label="Tedarikçi"><Input /></Form.Item>
          <Form.Item name="description" label="Açıklama" rules={[{ required: true, message: 'Açıklama girin.' }]}><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
