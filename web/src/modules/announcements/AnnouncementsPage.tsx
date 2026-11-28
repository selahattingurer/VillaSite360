import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, Col, DatePicker, Drawer, Empty, Form, Input, Modal, Row, Select, Space, Switch, Tag, message,
} from 'antd';
import { BellOutlined, DeleteOutlined, EditOutlined, EyeOutlined, PlusOutlined, PushpinOutlined, ReloadOutlined } from '@ant-design/icons';
import dayjs, { type Dayjs } from 'dayjs';
import { announcementApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader } from '../../components/ui';
import {
  announcementTargetLabels, announcementTypeLabels, date, dateTime, fromNow, statusColor,
} from '../../utils/format';
import type { AnnouncementItem } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function AnnouncementsPage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();

  const [filters, setFilters] = useState<{ search?: string; type?: string; isPublished?: boolean }>({});
  const [pagination, setPagination] = useState({ page: 1, pageSize: 12 });
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<AnnouncementItem | null>(null);
  const [detailId, setDetailId] = useState<number | null>(null);
  const [form] = Form.useForm();

  const params = { page: pagination.page, pageSize: pagination.pageSize, ...filters };
  const { data, isLoading, isFetching, refetch } = useQuery({ queryKey: ['announcements', params], queryFn: () => announcementApi.list(params) });
  const { data: detail, isLoading: detailLoading } = useQuery({
    queryKey: ['announcement', detailId], queryFn: () => announcementApi.get(detailId!), enabled: !!detailId,
  });

  const saveMutation = useMutation({
    mutationFn: (values: Record<string, unknown>) => editing
      ? announcementApi.update(editing.announcementId, values)
      : announcementApi.create(values),
    onSuccess: () => {
      messageApi.success(editing ? 'Duyuru güncellendi.' : 'Duyuru yayınlandı.');
      setModalOpen(false); setEditing(null); form.resetFields();
      queryClient.invalidateQueries({ queryKey: ['announcements'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => announcementApi.remove(id),
    onSuccess: () => { messageApi.success('Duyuru silindi.'); queryClient.invalidateQueries({ queryKey: ['announcements'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const openCreate = () => {
    setEditing(null);
    form.resetFields();
    form.setFieldsValue({ type: 'Info', target: 'All', isPublished: true, publishDate: dayjs(), isPinned: false });
    setModalOpen(true);
  };

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<BellOutlined />}
        title="Duyuru Merkezi"
        subtitle="Site sakinlerine yönelik duyurular, hedef kitle ve okundu takibi"
        extra={
          <Space>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('announcements.write') && <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>Yeni Duyuru</Button>}
          </Space>
        }
      />

      <Card variant="borderless" style={{ marginBottom: 16 }} styles={{ body: { padding: 16 } }}>
        <Space wrap>
          <Input.Search allowClear placeholder="Duyuru başlığı veya içerik..." style={{ width: 300 }}
            onSearch={(value) => { setFilters((prev) => ({ ...prev, search: value || undefined })); setPagination((p) => ({ ...p, page: 1 })); }} />
          <Select allowClear placeholder="Tür" style={{ width: 150 }}
            options={Object.entries(announcementTypeLabels).map(([value, label]) => ({ value, label }))}
            value={filters.type}
            onChange={(value) => { setFilters((prev) => ({ ...prev, type: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
          <Select allowClear placeholder="Yayın durumu" style={{ width: 160 }}
            options={[{ value: true, label: 'Yayında' }, { value: false, label: 'Taslak' }]}
            value={filters.isPublished}
            onChange={(value) => { setFilters((prev) => ({ ...prev, isPublished: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
        </Space>
      </Card>

      {isLoading ? <Card loading variant="borderless" /> : (data?.items.length ?? 0) === 0 ? (
        <Card variant="borderless"><Empty description="Duyuru bulunamadı." /></Card>
      ) : (
        <Row gutter={[16, 16]}>
          {(data?.items ?? []).map((item) => (
            <Col xs={24} md={12} xl={8} key={item.announcementId}>
              <Card
                className="announcement-card"
                variant="borderless"
                styles={{ body: { padding: 18 } }}
                actions={[
                  <Button key="view" type="text" size="small" icon={<EyeOutlined />} onClick={() => setDetailId(item.announcementId)}>Oku</Button>,
                  ...(hasPermission('announcements.write') ? [
                    <Button key="edit" type="text" size="small" icon={<EditOutlined />} onClick={() => {
                      setEditing(item);
                      form.setFieldsValue({
                        title: item.title, type: item.type, target: item.target, isPublished: item.isPublished,
                        publishDate: dayjs(item.publishDate), expireDate: item.expireDate ? dayjs(item.expireDate) : undefined,
                        isPinned: item.isPinned,
                      });
                      setModalOpen(true);
                    }}>Düzenle</Button>,
                    <Button key="delete" type="text" size="small" danger icon={<DeleteOutlined />} onClick={() => Modal.confirm({
                      title: 'Duyuru silinsin mi?', okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                      onOk: () => deleteMutation.mutate(item.announcementId),
                    })} />,
                  ] : []),
                ]}
              >
                <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 8, gap: 8 }}>
                  <Space size={4} wrap>
                    <Tag color={statusColor(item.type)} style={{ borderRadius: 999 }}>{announcementTypeLabels[item.type]}</Tag>
                    <Tag style={{ borderRadius: 999 }}>{announcementTargetLabels[item.target]}</Tag>
                    {item.isPinned && <Tag color="red" icon={<PushpinOutlined />} style={{ borderRadius: 999 }}>Sabit</Tag>}
                  </Space>
                  {!item.isPublished && <Tag color="default">Taslak</Tag>}
                </div>
                <div style={{ fontWeight: 700, fontSize: 15, marginBottom: 6, minHeight: 44 }}>{item.title}</div>
                <div style={{ fontSize: 12, color: '#94a3b8', display: 'flex', justifyContent: 'space-between' }}>
                  <span>{fromNow(item.publishDate)}</span>
                  <span><EyeOutlined /> {item.readCount} okunma</span>
                </div>
              </Card>
            </Col>
          ))}
        </Row>
      )}

      {data && data.totalCount > pagination.pageSize && (
        <div style={{ marginTop: 16, textAlign: 'center' }}>
          <Space>
            <Button disabled={pagination.page <= 1} onClick={() => setPagination((p) => ({ ...p, page: p.page - 1 }))}>Önceki</Button>
            <span style={{ fontSize: 13, color: '#64748b' }}>{pagination.page} / {data.totalPages}</span>
            <Button disabled={pagination.page >= data.totalPages} onClick={() => setPagination((p) => ({ ...p, page: p.page + 1 }))}>Sonraki</Button>
          </Space>
        </div>
      )}

      <Drawer open={!!detailId} onClose={() => setDetailId(null)} title="Duyuru" width={600} loading={detailLoading}>
        {detail && (
          <div>
            <Space size={4} wrap style={{ marginBottom: 10 }}>
              <Tag color={statusColor(detail.type)} style={{ borderRadius: 999 }}>{announcementTypeLabels[detail.type]}</Tag>
              <Tag style={{ borderRadius: 999 }}>{announcementTargetLabels[detail.target]}</Tag>
              {detail.isPinned && <Tag color="red">Sabit</Tag>}
            </Space>
            <div style={{ fontSize: 20, fontWeight: 750, marginBottom: 6 }}>{detail.title}</div>
            <div style={{ fontSize: 12, color: '#94a3b8', marginBottom: 18 }}>
              {dateTime(detail.publishDate)} · {detail.readCount} okunma
              {detail.expireDate ? ` · Geçerlilik: ${date(detail.expireDate)}` : ''}
            </div>
            <div style={{ fontSize: 14, lineHeight: 1.8, whiteSpace: 'pre-wrap' }}>{detail.content}</div>
            {!detail.isRead && (
              <Button style={{ marginTop: 20 }} onClick={async () => {
                await announcementApi.markRead(detail.announcementId);
                messageApi.success('Okundu olarak işaretlendi.');
                queryClient.invalidateQueries({ queryKey: ['announcement', detailId] });
              }}>Okundu olarak işaretle</Button>
            )}
          </div>
        )}
      </Drawer>

      <Modal open={modalOpen} title={editing ? 'Duyuru Düzenle' : 'Yeni Duyuru'} onCancel={() => { setModalOpen(false); setEditing(null); }}
        onOk={() => form.submit()} okText={editing ? 'Güncelle' : 'Yayınla'} cancelText="Vazgeç"
        confirmLoading={saveMutation.isPending} destroyOnHidden width={680}>
        <Form form={form} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => saveMutation.mutate({
          title: values.title,
          content: values.content ?? editing?.title,
          type: values.type,
          target: values.target,
          publishDate: values.publishDate ? (values.publishDate as Dayjs).format('YYYY-MM-DDTHH:mm:ss') : null,
          expireDate: values.expireDate ? (values.expireDate as Dayjs).format('YYYY-MM-DDTHH:mm:ss') : null,
          isPublished: values.isPublished,
          isPinned: values.isPinned,
        })}>
          <Form.Item name="title" label="Başlık" rules={[{ required: true, message: 'Başlık zorunludur.' }]}><Input /></Form.Item>
          <Form.Item name="content" label="İçerik"
            rules={editing ? [] : [{ required: true, message: 'İçerik zorunludur.' }]}>
            <Input.TextArea rows={5} placeholder={editing ? 'Düzenlemede içerik değiştirilemezse boş bırakın' : 'Duyuru metni'} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="type" label="Tür">
                <Select options={Object.entries(announcementTypeLabels).map(([value, label]) => ({ value, label }))} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="target" label="Hedef Kitle">
                <Select options={Object.entries(announcementTargetLabels).map(([value, label]) => ({ value, label }))} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="publishDate" label="Yayın Tarihi"><DatePicker showTime style={{ width: '100%' }} format="DD.MM.YYYY HH:mm" /></Form.Item></Col>
            <Col span={12}><Form.Item name="expireDate" label="Geçerlilik Bitişi"><DatePicker showTime style={{ width: '100%' }} format="DD.MM.YYYY HH:mm" /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="isPublished" label="Yayında" valuePropName="checked"><Switch /></Form.Item></Col>
            <Col span={12}><Form.Item name="isPinned" label="Sabitle" valuePropName="checked"><Switch /></Form.Item></Col>
          </Row>
        </Form>
      </Modal>
    </div>
  );
}
