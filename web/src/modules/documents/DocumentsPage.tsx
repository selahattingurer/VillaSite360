import { useState } from 'react';
import { useMutation, useQuery } from '@tanstack/react-query';
import {
  Button, Card, Col, Empty, Form, Input, List, Modal, Row, Select, Space, Table, Tag, Upload, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { DeleteOutlined, DownloadOutlined, FileTextOutlined, FolderAddOutlined, FolderOutlined, UploadOutlined } from '@ant-design/icons';
import type { UploadFile } from 'antd';
import { documentApi, villaApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader } from '../../components/ui';
import { date } from '../../utils/format';
import type { DocumentItem } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function DocumentsPage() {
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();

  const [folderId, setFolderId] = useState<number | undefined>();
  const [search, setSearch] = useState<string | undefined>();
  const [uploadOpen, setUploadOpen] = useState(false);
  const [folderModal, setFolderModal] = useState(false);
  const [fileList, setFileList] = useState<UploadFile[]>([]);
  const [form] = Form.useForm();
  const [folderForm] = Form.useForm();

  const { data: folders, refetch: refetchFolders } = useQuery({ queryKey: ['document-folders'], queryFn: documentApi.folders });
  const { data: documents, isLoading, refetch } = useQuery({
    queryKey: ['documents', folderId, search], queryFn: () => documentApi.list({ folderId, search }),
  });
  const { data: villas } = useQuery({ queryKey: ['villa-lookup-all'], queryFn: () => villaApi.lookup() });

  const uploadMutation = useMutation({
    mutationFn: async (values: { title?: string; folderId?: number; villaId?: number; description?: string }) => {
      const file = fileList[0]?.originFileObj as File | undefined;
      if (!file) throw new Error('Dosya seçin.');
      const formData = new FormData();
      formData.append('file', file);
      if (values.title) formData.append('title', values.title);
      if (values.folderId) formData.append('folderId', String(values.folderId));
      if (values.villaId) formData.append('villaId', String(values.villaId));
      if (values.description) formData.append('description', values.description);
      return documentApi.upload(formData);
    },
    onSuccess: () => {
      messageApi.success('Dosya yüklendi.');
      setUploadOpen(false); form.resetFields(); setFileList([]); refetch();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const createFolder = useMutation({
    mutationFn: (name: string) => documentApi.createFolder(name),
    onSuccess: () => { messageApi.success('Klasör oluşturuldu.'); setFolderModal(false); folderForm.resetFields(); refetchFolders(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => documentApi.remove(id),
    onSuccess: () => { messageApi.success('Doküman silindi.'); refetch(); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const download = async (item: DocumentItem) => {
    try {
      const blob = await documentApi.download(item.documentId);
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url; link.download = item.fileName;
      link.click();
      URL.revokeObjectURL(url);
    } catch (error) {
      messageApi.error(getErrorMessage(error));
    }
  };

  const columns: ColumnsType<DocumentItem> = [
    {
      title: 'Doküman', dataIndex: 'title',
      render: (v, row) => (
        <Space>
          <div style={{ width: 34, height: 34, borderRadius: 10, background: '#eef7f5', color: '#0f766e', display: 'grid', placeItems: 'center' }}>
            <FileTextOutlined />
          </div>
          <div>
            <div style={{ fontWeight: 600 }}>{v}</div>
            <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{row.fileName} · {formatSize(row.sizeBytes)}</div>
          </div>
        </Space>
      ),
    },
    { title: 'Klasör', dataIndex: 'folderName', width: 160, render: (v) => v ? <Tag style={{ borderRadius: 999 }}>{v}</Tag> : '-' },
    { title: 'Villa', dataIndex: 'villaNo', width: 100, render: (v) => v ?? '-' },
    { title: 'Açıklama', dataIndex: 'description', ellipsis: true, render: (v) => v ?? '-' },
    { title: 'Yükleme', dataIndex: 'createdDate', width: 120, render: (v) => date(v) },
    {
      title: '', width: 110, align: 'right',
      render: (_, row) => (
        <Space size={2}>
          <Button type="text" size="small" icon={<DownloadOutlined />} onClick={() => download(row)} />
          {hasPermission('documents.write') && (
            <Button type="text" size="small" danger icon={<DeleteOutlined />} onClick={() => Modal.confirm({
              title: 'Doküman silinsin mi?', okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
              onOk: () => deleteMutation.mutate(row.documentId),
            })} />
          )}
        </Space>
      ),
    },
  ];

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<FileTextOutlined />}
        title="Doküman Yönetimi"
        subtitle="Site evrakları, sözleşmeler ve villa bazlı dosyalar (yerel depolama)"
        extra={
          <Space>
            {hasPermission('documents.write') && (
              <>
                <Button icon={<FolderAddOutlined />} onClick={() => setFolderModal(true)}>Yeni Klasör</Button>
                <Button type="primary" icon={<UploadOutlined />} onClick={() => setUploadOpen(true)}>Dosya Yükle</Button>
              </>
            )}
          </Space>
        }
      />

      <Row gutter={[16, 16]}>
        <Col xs={24} lg={7}>
          <Card variant="borderless" styles={{ body: { padding: 12 } }} title="Klasörler">
            <List
              dataSource={[{ documentFolderId: undefined as number | undefined, name: 'Tüm Dokümanlar', documentCount: documents?.length ?? 0 }, ...(folders ?? [])]}
              renderItem={(item) => (
                <List.Item
                  style={{
                    cursor: 'pointer', borderRadius: 10, paddingInline: 10,
                    background: folderId === item.documentFolderId ? '#ecfdf5' : undefined,
                  }}
                  onClick={() => setFolderId(item.documentFolderId)}
                >
                  <Space>
                    <FolderOutlined style={{ color: '#0f766e' }} />
                    <span style={{ fontWeight: folderId === item.documentFolderId ? 700 : 500 }}>{item.name}</span>
                  </Space>
                  <Tag style={{ borderRadius: 999 }}>{item.documentCount}</Tag>
                </List.Item>
              )}
            />
          </Card>
        </Col>
        <Col xs={24} lg={17}>
          <Card variant="borderless" styles={{ body: { padding: 16 } }}>
            <Space style={{ marginBottom: 14 }}>
              <Input.Search allowClear placeholder="Doküman adı veya dosya adı..." style={{ width: 300 }}
                onSearch={(value) => setSearch(value || undefined)} />
            </Space>
            {documents?.length === 0 ? <Empty description="Bu klasörde doküman yok." /> : (
              <Table rowKey="documentId" loading={isLoading} dataSource={documents ?? []} columns={columns}
                size="middle" pagination={{ pageSize: 15, showSizeChanger: false }} />
            )}
          </Card>
        </Col>
      </Row>

      <Modal open={uploadOpen} title="Dosya Yükle" onCancel={() => { setUploadOpen(false); setFileList([]); }}
        onOk={() => form.submit()} okText="Yükle" cancelText="Vazgeç" confirmLoading={uploadMutation.isPending} destroyOnHidden>
        <Form form={form} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => uploadMutation.mutate(values)}>
          <Form.Item label="Dosya" required>
            <Upload.Dragger
              beforeUpload={() => false}
              fileList={fileList}
              maxCount={1}
              onChange={({ fileList: list }) => setFileList(list)}
            >
              <p className="ant-upload-drag-icon"><UploadOutlined /></p>
              <p className="ant-upload-text">Dosyayı buraya sürükleyin veya tıklayın</p>
              <p className="ant-upload-hint">PDF, Word, Excel, görsel veya zip · maksimum 25 MB</p>
            </Upload.Dragger>
          </Form.Item>
          <Form.Item name="title" label="Başlık"><Input placeholder="Boş bırakılırsa dosya adı kullanılır" /></Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="folderId" label="Klasör">
                <Select allowClear options={(folders ?? []).map((f) => ({ value: f.documentFolderId, label: f.name }))} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="villaId" label="Villa (opsiyonel)">
                <Select allowClear showSearch optionFilterProp="label"
                  options={(villas ?? []).map((v) => ({ value: v.villaId, label: v.villaNo }))} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="description" label="Açıklama"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>

      <Modal open={folderModal} title="Yeni Klasör" onCancel={() => setFolderModal(false)} onOk={() => folderForm.submit()}
        okText="Oluştur" cancelText="Vazgeç" confirmLoading={createFolder.isPending} destroyOnHidden>
        <Form form={folderForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createFolder.mutate(values.name)}>
          <Form.Item name="name" label="Klasör Adı" rules={[{ required: true, message: 'Klasör adı girin.' }]}>
            <Input placeholder="Örn. Sözleşmeler" />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}

function formatSize(bytes: number) {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}
