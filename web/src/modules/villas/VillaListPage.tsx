import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, Col, Form, Input, InputNumber, Modal, Row, Select, Space, Switch, Table, Tag, Tooltip, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  DeleteOutlined, EditOutlined, EnvironmentOutlined, EyeOutlined, FilterOutlined, HomeOutlined, PlusOutlined, ReloadOutlined, TeamOutlined,
} from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import { villaApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { BalanceTag, PageHeader, StatusTag } from '../../components/ui';
import { money, number, villaStatusLabels } from '../../utils/format';
import type { VillaListItem } from '../../types';
import { useAuth } from '../../hooks/useAuth';

interface VillaFormValues {
  villaNo: string;
  blockId?: number;
  netArea?: number;
  grossArea?: number;
  roomCount?: number;
  floor?: number;
  status: string;
  address?: string;
  notes?: string;
}

export default function VillaListPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();

  const [filters, setFilters] = useState<{ search?: string; blockId?: number; status?: string; hasDebt?: boolean }>({});
  const [pagination, setPagination] = useState({ page: 1, pageSize: 20 });
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<VillaListItem | null>(null);
  const [form] = Form.useForm<VillaFormValues>();
  const [searchText, setSearchText] = useState('');

  const { data: blocks } = useQuery({ queryKey: ['villa-blocks'], queryFn: villaApi.blocks });

  const queryParams = {
    page: pagination.page,
    pageSize: pagination.pageSize,
    search: filters.search,
    blockId: filters.blockId,
    status: filters.status,
    hasDebt: filters.hasDebt,
    sortBy: 'villaNo',
    sortDirection: 'asc',
  };

  const { data, isLoading, isFetching, refetch } = useQuery({
    queryKey: ['villas', queryParams],
    queryFn: () => villaApi.list(queryParams),
  });

  const saveMutation = useMutation({
    mutationFn: async (values: VillaFormValues) => {
      const payload = {
        villaNo: values.villaNo,
        blockId: values.blockId,
        netArea: values.netArea,
        grossArea: values.grossArea,
        roomCount: values.roomCount,
        floor: values.floor,
        status: values.status,
        address: values.address,
        notes: values.notes,
      };
      return editing ? villaApi.update(editing.villaId, payload) : villaApi.create(payload);
    },
    onSuccess: () => {
      messageApi.success(editing ? 'Villa güncellendi.' : 'Villa oluşturuldu.');
      setModalOpen(false);
      form.resetFields();
      setEditing(null);
      queryClient.invalidateQueries({ queryKey: ['villas'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => villaApi.remove(id),
    onSuccess: () => {
      messageApi.success('Villa pasife alındı.');
      queryClient.invalidateQueries({ queryKey: ['villas'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const openCreate = () => {
    setEditing(null);
    form.resetFields();
    form.setFieldsValue({ status: 'Active' });
    setModalOpen(true);
  };

  const openEdit = (villa: VillaListItem) => {
    setEditing(villa);
    form.setFieldsValue({
      villaNo: villa.villaNo,
      blockId: villa.blockId ?? undefined,
      netArea: villa.netArea ?? undefined,
      grossArea: villa.grossArea ?? undefined,
      status: villa.status,
    });
    setModalOpen(true);
  };

  const columns: ColumnsType<VillaListItem> = [
    {
      title: 'Villa No', dataIndex: 'villaNo', width: 120,
      render: (value, row) => (
        <Button type="link" style={{ padding: 0, fontWeight: 700 }} onClick={() => navigate(`/villas/${row.villaId}`)}>
          {value}
        </Button>
      ),
    },
    { title: 'Blok', dataIndex: 'blockName', width: 100, render: (v) => v ? <Tag style={{ borderRadius: 6 }}>{v}</Tag> : '-' },
    {
      title: 'Malik', dataIndex: 'ownerNames', ellipsis: true,
      render: (v) => v ? <Space size={6}><TeamOutlined style={{ color: '#94a3b8' }} /><span>{v}</span></Space> : <span className="muted">Atanmamış</span>,
    },
    { title: 'Kiracı', dataIndex: 'tenantName', ellipsis: true, render: (v) => v ?? <span className="muted">-</span> },
    {
      title: 'Alan (Net / Brüt)', dataIndex: 'netArea', width: 150, align: 'center',
      render: (_, row) => <span style={{ fontVariantNumeric: 'tabular-nums' }}>{number(row.netArea)} / {number(row.grossArea)} m²</span>,
    },
    {
      title: 'Doluluk', dataIndex: 'isOccupied', width: 100, align: 'center',
      render: (v: boolean) => <Tag color={v ? 'green' : 'default'} style={{ borderRadius: 999 }}>{v ? 'Dolu' : 'Boş'}</Tag>,
    },
    {
      title: 'Cari Bakiye', dataIndex: 'balance', width: 140, align: 'right',
      sorter: (a, b) => a.balance - b.balance,
      render: (value: number) => <BalanceTag balance={value} />,
    },
    {
      title: 'Durum', dataIndex: 'status', width: 110, align: 'center',
      render: (value: string) => <StatusTag status={value} labels={villaStatusLabels} />,
    },
    {
      title: '', key: 'actions', width: 110, align: 'right',
      render: (_, row) => (
        <Space size={2}>
          <Tooltip title="Detay"><Button type="text" size="small" icon={<EyeOutlined />} onClick={() => navigate(`/villas/${row.villaId}`)} /></Tooltip>
          {hasPermission('villas.write') && (
            <>
              <Tooltip title="Düzenle"><Button type="text" size="small" icon={<EditOutlined />} onClick={() => openEdit(row)} /></Tooltip>
              <Tooltip title="Pasife al">
                <Button
                  type="text" size="small" danger icon={<DeleteOutlined />}
                  onClick={() => Modal.confirm({
                    title: `${row.villaNo} villası pasife alınsın mı?`,
                    content: 'Açık borcu bulunan villalar pasife alınamaz. Kayıt fiziksel olarak silinmez.',
                    okText: 'Pasife al', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                    onOk: () => deleteMutation.mutate(row.villaId),
                  })}
                />
              </Tooltip>
            </>
          )}
        </Space>
      ),
    },
  ];

  const totalDebt = data?.items.reduce((sum, item) => sum + Math.max(0, item.balance), 0) ?? 0;

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<HomeOutlined />}
        title="Villa Yönetimi"
        subtitle={`${number(data?.totalCount)} villa · ${money(totalDebt)} liste üzerinde toplam alacak`}
        extra={
          <Space>
            <Button icon={<EnvironmentOutlined />} onClick={() => navigate('/site-map')}>Genel Görünüm</Button>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('villas.write') && <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>Yeni Villa</Button>}
          </Space>
        }
      />

      <Card variant="borderless" style={{ marginBottom: 16 }} styles={{ body: { padding: 16 } }}>
        <Form layout="inline" style={{ gap: 10, rowGap: 10 }} onFinish={() => {
          setFilters((prev) => ({ ...prev, search: searchText || undefined }));
          setPagination((p) => ({ ...p, page: 1 }));
        }}>
          <Form.Item style={{ marginInlineEnd: 0, flex: '1 1 240px' }}>
            <Input.Search
              allowClear
              placeholder="Villa no, malik veya kiracı ara..."
              prefix={<FilterOutlined style={{ color: '#94a3b8' }} />}
              value={searchText}
              onChange={(e) => setSearchText(e.target.value)}
              onSearch={(value) => {
                setFilters((prev) => ({ ...prev, search: value || undefined }));
                setPagination((p) => ({ ...p, page: 1 }));
              }}
            />
          </Form.Item>
          <Form.Item style={{ marginInlineEnd: 0 }}>
            <Select
              allowClear placeholder="Blok" style={{ width: 130 }}
              options={(blocks ?? []).map((b) => ({ value: b.blockId, label: b.name }))}
              value={filters.blockId}
              onChange={(value) => { setFilters((prev) => ({ ...prev, blockId: value })); setPagination((p) => ({ ...p, page: 1 })); }}
            />
          </Form.Item>
          <Form.Item style={{ marginInlineEnd: 0 }}>
            <Select
              allowClear placeholder="Durum" style={{ width: 140 }}
              options={Object.entries(villaStatusLabels).map(([value, label]) => ({ value, label }))}
              value={filters.status}
              onChange={(value) => { setFilters((prev) => ({ ...prev, status: value })); setPagination((p) => ({ ...p, page: 1 })); }}
            />
          </Form.Item>
          <Form.Item style={{ marginInlineEnd: 0 }}>
            <Space size={6}>
              <Switch size="small" checked={filters.hasDebt} onChange={(checked) => {
                setFilters((prev) => ({ ...prev, hasDebt: checked || undefined }));
                setPagination((p) => ({ ...p, page: 1 }));
              }} />
              <span style={{ fontSize: 13, color: '#64748b' }}>Sadece borçlular</span>
            </Space>
          </Form.Item>
        </Form>
      </Card>

      <Card variant="borderless" styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="villaId"
          loading={isLoading}
          dataSource={data?.items ?? []}
          columns={columns}
          size="middle"
          scroll={{ x: 1000 }}
          onRow={(row) => ({ onDoubleClick: () => navigate(`/villas/${row.villaId}`) })}
          pagination={{
            current: data?.page ?? 1,
            pageSize: data?.pageSize ?? 20,
            total: data?.totalCount ?? 0,
            showSizeChanger: true,
            showTotal: (total) => `${number(total)} kayıt`,
            onChange: (page, pageSize) => setPagination({ page, pageSize }),
          }}
        />
      </Card>

      <Modal
        open={modalOpen}
        title={editing ? `${editing.villaNo} Villasını Düzenle` : 'Yeni Villa'}
        onCancel={() => { setModalOpen(false); setEditing(null); }}
        onOk={() => form.submit()}
        okText={editing ? 'Güncelle' : 'Oluştur'}
        cancelText="Vazgeç"
        confirmLoading={saveMutation.isPending}
        destroyOnHidden
        width={640}
      >
        <Form form={form} layout="vertical" onFinish={(values) => saveMutation.mutate(values)} style={{ marginTop: 12 }}>
          <Row gutter={16}>
            <Col span={12}>
              <Form.Item name="villaNo" label="Villa No" rules={[{ required: true, message: 'Villa numarası zorunludur.' }]}>
                <Input placeholder="Örn. A001" />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="blockId" label="Blok">
                <Select allowClear placeholder="Blok seçin" options={(blocks ?? []).map((b) => ({ value: b.blockId, label: b.name }))} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="netArea" label="Net Alan (m²)"><InputNumber style={{ width: '100%' }} min={0} /></Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="grossArea" label="Brüt Alan (m²)"><InputNumber style={{ width: '100%' }} min={0} /></Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="roomCount" label="Oda Sayısı"><InputNumber style={{ width: '100%' }} min={1} max={20} /></Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="floor" label="Kat"><InputNumber style={{ width: '100%' }} min={0} max={20} /></Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="status" label="Durum">
                <Select options={Object.entries(villaStatusLabels).map(([value, label]) => ({ value, label }))} />
              </Form.Item>
            </Col>
            <Col span={24}>
              <Form.Item name="address" label="Adres / Konum"><Input placeholder="Blok ve villa konumu" /></Form.Item>
            </Col>
            <Col span={24}>
              <Form.Item name="notes" label="Notlar"><Input.TextArea rows={2} /></Form.Item>
            </Col>
          </Row>
        </Form>
      </Modal>
    </div>
  );
}
