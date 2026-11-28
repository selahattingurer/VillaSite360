import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Alert, Checkbox, Col, DatePicker, Form, Input, InputNumber, Modal, Row, Select, Space, Table, Tag, message,
} from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { collectionApi, financeApi, villaApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { date, money, paymentMethodLabels } from '../../utils/format';

interface Props {
  open: boolean;
  onClose: () => void;
  villaId?: number;
  onCreated?: () => void;
}

interface FormValues {
  villaId: number;
  amount: number;
  collectionDate?: Dayjs;
  paymentMethod: string;
  description?: string;
  cashAccountId?: number;
  bankAccountId?: number;
}

export default function NewCollectionModal({ open, onClose, villaId, onCreated }: Props) {
  const [form] = Form.useForm<FormValues>();
  const [messageApi, contextHolder] = message.useMessage();
  const queryClient = useQueryClient();
  const [selectedVilla, setSelectedVilla] = useState<number | undefined>(villaId);
  const [autoFifo, setAutoFifo] = useState(true);
  const [manualAllocations, setManualAllocations] = useState<Record<number, number>>({});

  useEffect(() => {
    if (open) {
      setSelectedVilla(villaId);
      setAutoFifo(true);
      setManualAllocations({});
      form.resetFields();
      form.setFieldsValue({
        villaId,
        paymentMethod: 'Cash',
        collectionDate: dayjs(),
      } as Partial<FormValues>);
    }
  }, [open, villaId, form]);

  const { data: villas } = useQuery({
    queryKey: ['villa-lookup'],
    queryFn: () => villaApi.lookup(),
    enabled: open,
  });

  const { data: openDues = [] } = useQuery({
    queryKey: ['villa-open-dues', selectedVilla],
    queryFn: () => villaApi.dues(selectedVilla!, true),
    enabled: open && !!selectedVilla,
  });

  const { data: cashAccounts } = useQuery({ queryKey: ['cash-accounts'], queryFn: financeApi.cashAccounts, enabled: open });
  const { data: bankAccounts } = useQuery({ queryKey: ['bank-accounts'], queryFn: financeApi.bankAccounts, enabled: open });

  const amount = Form.useWatch('amount', form) ?? 0;
  const paymentMethod = Form.useWatch('paymentMethod', form) ?? 'Cash';

  const fifoPreview = useMemo(() => {
    let remaining = Number(amount) || 0;
    return openDues.map((due) => {
      const take = Math.max(0, Math.min(due.remainingAmount, remaining));
      remaining -= take;
      return { ...due, take };
    });
  }, [openDues, amount]);

  const manualTotal = useMemo(
    () => Object.values(manualAllocations).reduce((sum, value) => sum + (Number(value) || 0), 0),
    [manualAllocations],
  );

  const createMutation = useMutation({
    mutationFn: (values: FormValues) => {
      const allocations = !autoFifo
        ? Object.entries(manualAllocations)
            .map(([dueId, value]) => ({ dueId: Number(dueId), amount: Number(value) || 0 }))
            .filter((x) => x.amount > 0)
        : undefined;

      return collectionApi.create({
        villaId: values.villaId,
        amount: values.amount,
        collectionDate: values.collectionDate?.format('YYYY-MM-DD'),
        paymentMethod: values.paymentMethod,
        description: values.description,
        cashAccountId: values.paymentMethod === 'Cash' ? values.cashAccountId : undefined,
        bankAccountId: values.paymentMethod !== 'Cash' ? values.bankAccountId : undefined,
        allocations,
      });
    },
    onSuccess: (result) => {
      messageApi.success(`Tahsilat kaydedildi. Makbuz: ${result.receiptNo}`);
      queryClient.invalidateQueries({ queryKey: ['collections'] });
      queryClient.invalidateQueries({ queryKey: ['villa-open-dues'] });
      queryClient.invalidateQueries({ queryKey: ['villa'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
      onCreated?.();
      onClose();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  return (
    <Modal
      open={open}
      title="Yeni Tahsilat"
      onCancel={onClose}
      width={860}
      destroyOnHidden
      okText="Tahsilatı Kaydet"
      cancelText="Vazgeç"
      confirmLoading={createMutation.isPending}
      onOk={() => {
        if (!autoFifo && manualTotal > Number(amount)) {
          messageApi.error('Manuel dağıtım toplamı tahsilat tutarını aşamaz.');
          return;
        }
        form.submit();
      }}
    >
      {contextHolder}
      <Form form={form} layout="vertical" onFinish={(values) => createMutation.mutate(values)}>
        <Row gutter={16}>
          <Col xs={24} md={8}>
            <Form.Item name="villaId" label="Villa" rules={[{ required: true, message: 'Villa seçin.' }]}>
              <Select
                showSearch
                placeholder="Villa seçin"
                optionFilterProp="label"
                disabled={!!villaId}
                onChange={(value) => { setSelectedVilla(value); setManualAllocations({}); }}
                options={(villas ?? []).map((v) => ({ value: v.villaId, label: `${v.villaNo} · ${v.blockName ?? ''}` }))}
              />
            </Form.Item>
          </Col>
          <Col xs={24} md={8}>
            <Form.Item name="amount" label="Tutar (₺)" rules={[{ required: true, message: 'Tutar girin.' }, { type: 'number', min: 0.01, message: 'Tutar 0’dan büyük olmalı.' }]}>
              <InputNumber style={{ width: '100%' }} min={0} precision={2} placeholder="0,00" />
            </Form.Item>
          </Col>
          <Col xs={24} md={8}>
            <Form.Item name="collectionDate" label="Tahsilat Tarihi" rules={[{ required: true, message: 'Tarih seçin.' }]}>
              <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" />
            </Form.Item>
          </Col>
          <Col xs={24} md={8}>
            <Form.Item name="paymentMethod" label="Ödeme Yöntemi">
              <Select options={Object.entries(paymentMethodLabels).map(([value, label]) => ({ value, label }))} />
            </Form.Item>
          </Col>
          <Col xs={24} md={8}>
            {paymentMethod === 'Cash' ? (
              <Form.Item name="cashAccountId" label="Kasa Hesabı" rules={[{ required: true, message: 'Kasa seçin.' }]}>
                <Select allowClear placeholder="Kasa"
                  options={(cashAccounts ?? []).map((a) => ({ value: a.cashAccountId, label: `${a.name} · ${money(a.balance)}` }))} />
              </Form.Item>
            ) : (
              <Form.Item name="bankAccountId" label="Banka Hesabı" rules={[{ required: true, message: 'Banka hesabı seçin.' }]}>
                <Select allowClear placeholder="Banka"
                  options={(bankAccounts ?? []).map((a) => ({ value: a.bankAccountId, label: `${a.bankName} · ${money(a.balance)}` }))} />
              </Form.Item>
            )}
          </Col>
          <Col xs={24} md={8}>
            <Form.Item name="description" label="Açıklama">
              <Input placeholder="Örn. Kasım ayı aidatı" />
            </Form.Item>
          </Col>
        </Row>

        <div className="soft-divider" />

        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
          <Space>
            <b style={{ fontSize: 13 }}>Açık Borç Dağıtımı</b>
            <Checkbox checked={autoFifo} onChange={(e) => setAutoFifo(e.target.checked)}>Otomatik FIFO dağıtımı</Checkbox>
          </Space>
          {selectedVilla && (
            <Tag color="blue" style={{ borderRadius: 999 }}>
              {openDues.length} açık borç · toplam {money(openDues.reduce((s, d) => s + d.remainingAmount, 0))}
            </Tag>
          )}
        </div>

        {!selectedVilla ? (
          <Alert type="info" showIcon message="Dağıtım için villa seçin." />
        ) : openDues.length === 0 ? (
          <Alert type="success" showIcon message="Seçili villada açık borç bulunmuyor. Tahsilat avans olarak kaydedilir." />
        ) : autoFifo ? (
          <Table
            size="small"
            rowKey="dueId"
            pagination={false}
            dataSource={fifoPreview.filter((d) => d.take > 0)}
            columns={[
              { title: 'Dönem', dataIndex: 'period', width: 90 },
              { title: 'Açıklama', dataIndex: 'description' },
              { title: 'Vade', dataIndex: 'dueDate', width: 110, render: (v) => date(v) },
              { title: 'Kalan', dataIndex: 'remainingAmount', width: 120, align: 'right', render: (v) => money(v) },
              { title: 'Dağıtılan', dataIndex: 'take', width: 120, align: 'right', render: (v) => <b style={{ color: '#0f766e' }}>{money(v)}</b> },
            ]}
          />
        ) : (
          <Table
            size="small"
            rowKey="dueId"
            pagination={false}
            dataSource={openDues}
            columns={[
              { title: 'Dönem', dataIndex: 'period', width: 90 },
              { title: 'Açıklama', dataIndex: 'description' },
              { title: 'Vade', dataIndex: 'dueDate', width: 110, render: (v) => date(v) },
              { title: 'Kalan', dataIndex: 'remainingAmount', width: 130, align: 'right', render: (v) => money(v) },
              {
                title: 'Dağıtılacak Tutar', width: 190,
                render: (_, row) => (
                  <InputNumber
                    min={0}
                    max={row.remainingAmount}
                    precision={2}
                    style={{ width: '100%' }}
                    value={manualAllocations[row.dueId]}
                    onChange={(value) => setManualAllocations((prev) => ({ ...prev, [row.dueId]: Number(value) || 0 }))}
                  />
                ),
              },
            ]}
          />
        )}

        {!autoFifo && (
          <div style={{ marginTop: 10, fontSize: 12.5, color: manualTotal > Number(amount) ? '#dc2626' : '#64748b' }}>
            Dağıtılan toplam: {money(manualTotal)} / Tahsilat: {money(amount)}
          </div>
        )}
      </Form>
    </Modal>
  );
}
