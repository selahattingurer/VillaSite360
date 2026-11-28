import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, DatePicker, Descriptions, Drawer, Form, Input, Modal, Select, Space, Table, Tag, Tooltip, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  CloseCircleOutlined, EyeOutlined, PlusOutlined, ReloadOutlined, WalletOutlined,
} from '@ant-design/icons';
import { useSearchParams } from 'react-router-dom';
import dayjs, { type Dayjs } from 'dayjs';
import { collectionApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader, StatusTag } from '../../components/ui';
import { collectionStatusLabels, date, dateTime, money, number, paymentMethodLabels } from '../../utils/format';
import type { CollectionItem } from '../../types';
import NewCollectionModal from './NewCollectionModal';
import { useAuth } from '../../hooks/useAuth';

export default function CollectionsPage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();
  const [searchParams, setSearchParams] = useSearchParams();

  const [range, setRange] = useState<[Dayjs, Dayjs]>([dayjs().startOf('month'), dayjs()]);
  const [filters, setFilters] = useState<{ search?: string; status?: string; paymentMethod?: string }>({});
  const [pagination, setPagination] = useState({ page: 1, pageSize: 20 });
  const [newOpen, setNewOpen] = useState(searchParams.get('new') === '1');
  const [detailId, setDetailId] = useState<number | null>(null);
  const [cancelTarget, setCancelTarget] = useState<CollectionItem | null>(null);
  const [cancelForm] = Form.useForm();

  useEffect(() => {
    if (searchParams.get('new') === '1') {
      setNewOpen(true);
      const next = new URLSearchParams(searchParams);
      next.delete('new');
      setSearchParams(next, { replace: true });
    }
  }, [searchParams, setSearchParams]);

  const params = {
    page: pagination.page,
    pageSize: pagination.pageSize,
    startDate: range[0].format('YYYY-MM-DD'),
    endDate: range[1].format('YYYY-MM-DD'),
    search: filters.search,
    status: filters.status,
    paymentMethod: filters.paymentMethod,
  };

  const { data, isLoading, isFetching, refetch } = useQuery({
    queryKey: ['collections', params],
    queryFn: () => collectionApi.list(params),
  });

  const { data: detail, isLoading: detailLoading } = useQuery({
    queryKey: ['collection', detailId],
    queryFn: () => collectionApi.get(detailId!),
    enabled: !!detailId,
  });

  const cancelMutation = useMutation({
    mutationFn: ({ id, reason }: { id: number; reason: string }) => collectionApi.cancel(id, reason),
    onSuccess: () => {
      messageApi.success('Tahsilat iptal edildi; ters kayıt oluşturuldu.');
      setCancelTarget(null);
      cancelForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['collections'] });
      queryClient.invalidateQueries({ queryKey: ['collection'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
      queryClient.invalidateQueries({ queryKey: ['dues'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const columns: ColumnsType<CollectionItem> = [
    {
      title: 'Makbuz No', dataIndex: 'receiptNo', width: 170,
      render: (v, row) => <Button type="link" style={{ padding: 0, fontWeight: 600 }} onClick={() => setDetailId(row.collectionId)}>{v}</Button>,
    },
    { title: 'Villa', dataIndex: 'villaNo', width: 90, render: (v) => <Tag style={{ borderRadius: 6 }}>{v}</Tag> },
    { title: 'Tarih', dataIndex: 'collectionDate', width: 115, render: (v) => date(v) },
    {
      title: 'Ödeme Yöntemi', dataIndex: 'paymentMethod', width: 150,
      render: (v: string) => <Tag color={v === 'Cash' ? 'gold' : 'blue'} style={{ borderRadius: 999 }}>{paymentMethodLabels[v] ?? v}</Tag>,
    },
    { title: 'Açıklama', dataIndex: 'description', ellipsis: true, render: (v) => v ?? '-' },
    { title: 'Dağıtım', dataIndex: 'allocationCount', width: 90, align: 'center', render: (v) => `${v} borç` },
    { title: 'Tutar', dataIndex: 'amount', width: 140, align: 'right', render: (v: number, row) => (
      <b style={{ color: row.status === 'Cancelled' ? '#94a3b8' : '#0f766e', textDecoration: row.status === 'Cancelled' ? 'line-through' : 'none' }}>
        {money(v)}
      </b>
    ) },
    { title: 'Durum', dataIndex: 'status', width: 100, render: (v: string) => <StatusTag status={v} labels={collectionStatusLabels} /> },
    {
      title: '', width: 110, align: 'right',
      render: (_, row) => (
        <Space size={2}>
          <Tooltip title="Detay"><Button type="text" size="small" icon={<EyeOutlined />} onClick={() => setDetailId(row.collectionId)} /></Tooltip>
          {hasPermission('collections.write') && row.status === 'Active' && (
            <Tooltip title="İptal / ters kayıt">
              <Button type="text" size="small" danger icon={<CloseCircleOutlined />} onClick={() => setCancelTarget(row)} />
            </Tooltip>
          )}
        </Space>
      ),
    },
  ];

  const pageTotal = data?.items.filter((i) => i.status === 'Active').reduce((sum, item) => sum + item.amount, 0) ?? 0;

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<WalletOutlined />}
        title="Tahsilatlar"
        subtitle={`${number(data?.totalCount)} kayıt · bu sayfada ${money(pageTotal)} aktif tahsilat`}
        extra={
          <Space>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('collections.write') && (
              <Button type="primary" icon={<PlusOutlined />} onClick={() => setNewOpen(true)}>Yeni Tahsilat</Button>
            )}
          </Space>
        }
      />

      <Card variant="borderless" style={{ marginBottom: 16 }} styles={{ body: { padding: 16 } }}>
        <Space wrap>
          <DatePicker.RangePicker value={range} format="DD.MM.YYYY"
            onChange={(values) => { if (values?.[0] && values?.[1]) { setRange([values[0], values[1]]); setPagination((p) => ({ ...p, page: 1 })); } }} />
          <Input.Search allowClear placeholder="Makbuz no veya villa no..." style={{ width: 240 }}
            onSearch={(value) => { setFilters((prev) => ({ ...prev, search: value || undefined })); setPagination((p) => ({ ...p, page: 1 })); }} />
          <Select allowClear placeholder="Ödeme yöntemi" style={{ width: 170 }}
            options={Object.entries(paymentMethodLabels).map(([value, label]) => ({ value, label }))}
            value={filters.paymentMethod}
            onChange={(value) => { setFilters((prev) => ({ ...prev, paymentMethod: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
          <Select allowClear placeholder="Durum" style={{ width: 130 }}
            options={Object.entries(collectionStatusLabels).map(([value, label]) => ({ value, label }))}
            value={filters.status}
            onChange={(value) => { setFilters((prev) => ({ ...prev, status: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
        </Space>
      </Card>

      <Card variant="borderless" styles={{ body: { padding: 0 } }}>
        <Table rowKey="collectionId" loading={isLoading} dataSource={data?.items ?? []} columns={columns} size="middle"
          scroll={{ x: 1100 }}
          pagination={{
            current: data?.page ?? 1, pageSize: data?.pageSize ?? 20, total: data?.totalCount ?? 0,
            showSizeChanger: true, showTotal: (total) => `${number(total)} kayıt`,
            onChange: (page, pageSize) => setPagination({ page, pageSize }),
          }} />
      </Card>

      <Drawer open={!!detailId} onClose={() => setDetailId(null)} title="Tahsilat Detayı" width={560} loading={detailLoading}>
        {detail && (
          <div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
              <div>
                <div style={{ fontSize: 13, color: '#64748b' }}>{detail.receiptNo}</div>
                <div style={{ fontSize: 26, fontWeight: 750, color: detail.status === 'Cancelled' ? '#94a3b8' : '#0f766e' }}>
                  {money(detail.amount)}
                </div>
              </div>
              <StatusTag status={detail.status} labels={collectionStatusLabels} />
            </div>

            <Descriptions column={1} size="small" bordered items={[
              { key: 'villa', label: 'Villa', children: `${detail.villaNo} · ${detail.blockName ?? ''}` },
              { key: 'account', label: 'Cari Hesap', children: `${detail.accountNo}` },
              { key: 'date', label: 'Tahsilat Tarihi', children: date(detail.collectionDate) },
              { key: 'method', label: 'Ödeme Yöntemi', children: paymentMethodLabels[detail.paymentMethod] ?? detail.paymentMethod },
              { key: 'desc', label: 'Açıklama', children: detail.description ?? '-' },
              ...(detail.status === 'Cancelled' ? [
                { key: 'cdate', label: 'İptal Tarihi', children: dateTime(detail.cancelledDate) },
                { key: 'creason', label: 'İptal Gerekçesi', children: detail.cancelReason ?? '-' },
              ] : []),
            ]} />

            <div style={{ marginTop: 20, marginBottom: 8, fontWeight: 700 }}>Borç Dağıtımı</div>
            <Table rowKey="dueId" size="small" pagination={false} dataSource={detail.allocations}
              columns={[
                { title: 'Dönem', dataIndex: 'period', width: 90 },
                { title: 'Açıklama', dataIndex: 'description' },
                { title: 'Tutar', dataIndex: 'amount', width: 120, align: 'right', render: (v) => money(v) },
              ]} />
            {detail.unallocatedAmount > 0 && (
              <div style={{ marginTop: 8, fontSize: 13, color: '#b45309' }}>
                Avans / dağıtılmamış tutar: <b>{money(detail.unallocatedAmount)}</b>
              </div>
            )}
          </div>
        )}
      </Drawer>

      <NewCollectionModal open={newOpen} onClose={() => setNewOpen(false)} />

      <Modal open={!!cancelTarget} title="Tahsilatı İptal Et" onCancel={() => setCancelTarget(null)}
        onOk={() => cancelForm.submit()} okText="İptal Et" okButtonProps={{ danger: true }} cancelText="Vazgeç"
        confirmLoading={cancelMutation.isPending} destroyOnHidden>
        <div style={{ marginBottom: 12, fontSize: 13, color: '#64748b' }}>
          {cancelTarget?.receiptNo} numaralı {money(cancelTarget?.amount)} tutarındaki tahsilat iptal edilecek.
          Orijinal kayıt silinmez; ters kayıt oluşturulur ve borçlar yeniden açılır.
        </div>
        <Form form={cancelForm} layout="vertical" onFinish={(values) => cancelTarget && cancelMutation.mutate({ id: cancelTarget.collectionId, reason: values.reason })}>
          <Form.Item name="reason" label="İptal Gerekçesi" rules={[{ required: true, message: 'Gerekçe zorunludur.' }]}>
            <Input.TextArea rows={3} placeholder="Örn. Hatalı villa seçimi" />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
