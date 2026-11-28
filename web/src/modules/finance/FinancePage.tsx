import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, Col, DatePicker, Form, Input, InputNumber, Modal, Row, Select, Space, Statistic, Table, Tabs, Tag, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  ArrowRightOutlined, BankOutlined, DeleteOutlined, PlusOutlined, SwapOutlined, WalletOutlined,
} from '@ant-design/icons';
import dayjs, { type Dayjs } from 'dayjs';
import { financeApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader } from '../../components/ui';
import { date, money, number, paymentMethodLabels } from '../../utils/format';
import type { ExpenseItem, IncomeItem } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function FinancePage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();
  const [tab, setTab] = useState('incomes');
  const [pagination, setPagination] = useState({ page: 1, pageSize: 20 });
  const [range, setRange] = useState<[Dayjs, Dayjs]>([dayjs().startOf('month'), dayjs()]);
  const [search, setSearch] = useState<string | undefined>();
  const [incomeOpen, setIncomeOpen] = useState(false);
  const [expenseOpen, setExpenseOpen] = useState(false);
  const [transferOpen, setTransferOpen] = useState(false);
  const [incomeForm] = Form.useForm();
  const [expenseForm] = Form.useForm();
  const [transferForm] = Form.useForm();

  const { data: cashAccounts } = useQuery({ queryKey: ['cash-accounts'], queryFn: financeApi.cashAccounts });
  const { data: bankAccounts } = useQuery({ queryKey: ['bank-accounts'], queryFn: financeApi.bankAccounts });
  const { data: incomeCategories } = useQuery({ queryKey: ['income-categories'], queryFn: financeApi.incomeCategories });
  const { data: expenseCategories } = useQuery({ queryKey: ['expense-categories'], queryFn: financeApi.expenseCategories });

  const baseParams = {
    page: pagination.page, pageSize: pagination.pageSize,
    startDate: range[0].format('YYYY-MM-DD'), endDate: range[1].format('YYYY-MM-DD'), search,
  };

  const { data: incomes, isLoading: incomesLoading, isFetching: _incomesFetching } = useQuery({
    queryKey: ['incomes', baseParams], queryFn: () => financeApi.incomes(baseParams), enabled: tab === 'incomes',
  });
  const { data: expenses, isLoading: expensesLoading, isFetching: _expensesFetching } = useQuery({
    queryKey: ['expenses', baseParams], queryFn: () => financeApi.expenses(baseParams), enabled: tab === 'expenses',
  });

  const createIncome = useMutation({
    mutationFn: (values: Record<string, unknown>) => financeApi.createIncome(values),
    onSuccess: () => {
      messageApi.success('Gelir kaydı oluşturuldu.');
      setIncomeOpen(false); incomeForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['incomes'] });
      queryClient.invalidateQueries({ queryKey: ['cash-accounts'] });
      queryClient.invalidateQueries({ queryKey: ['bank-accounts'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const createExpense = useMutation({
    mutationFn: (values: Record<string, unknown>) => financeApi.createExpense(values),
    onSuccess: () => {
      messageApi.success('Gider kaydı oluşturuldu.');
      setExpenseOpen(false); expenseForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['expenses'] });
      queryClient.invalidateQueries({ queryKey: ['cash-accounts'] });
      queryClient.invalidateQueries({ queryKey: ['bank-accounts'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteIncome = useMutation({
    mutationFn: (id: number) => financeApi.deleteIncome(id),
    onSuccess: () => { messageApi.success('Gelir silindi.'); queryClient.invalidateQueries({ queryKey: ['incomes'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteExpense = useMutation({
    mutationFn: (id: number) => financeApi.deleteExpense(id),
    onSuccess: () => { messageApi.success('Gider silindi.'); queryClient.invalidateQueries({ queryKey: ['expenses'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const createTransfer = useMutation({
    mutationFn: (values: Record<string, unknown>) => financeApi.transfer(values),
    onSuccess: () => {
      messageApi.success('Virman kaydedildi.');
      setTransferOpen(false); transferForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['cash-accounts'] });
      queryClient.invalidateQueries({ queryKey: ['bank-accounts'] });
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const incomeColumns: ColumnsType<IncomeItem> = [
    { title: 'Tarih', dataIndex: 'incomeDate', width: 110, render: (v) => date(v) },
    { title: 'Kategori', dataIndex: 'categoryName', width: 170, render: (v) => <Tag color="green" style={{ borderRadius: 999 }}>{v}</Tag> },
    { title: 'Açıklama', dataIndex: 'description', ellipsis: true },
    { title: 'Villa', dataIndex: 'villaNo', width: 90, render: (v) => v ?? '-' },
    { title: 'Yöntem', dataIndex: 'paymentMethod', width: 130, render: (v: string) => paymentMethodLabels[v] ?? v },
    { title: 'Fiş No', dataIndex: 'receiptNo', width: 130, render: (v) => v ?? '-' },
    { title: 'Tutar', dataIndex: 'amount', width: 140, align: 'right', render: (v) => <b style={{ color: '#15803d' }}>{money(v)}</b> },
    ...(hasPermission('finance.write') ? [{
      title: '', width: 50, align: 'right' as const,
      render: (_: unknown, row: IncomeItem) => (
        <Button danger type="text" size="small" icon={<DeleteOutlined />} onClick={() => Modal.confirm({
          title: 'Gelir kaydı silinsin mi?', okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
          onOk: () => deleteIncome.mutate(row.incomeId),
        })} />
      ),
    }] : []),
  ];

  const expenseColumns: ColumnsType<ExpenseItem> = [
    { title: 'Tarih', dataIndex: 'expenseDate', width: 110, render: (v) => date(v) },
    { title: 'Kategori', dataIndex: 'categoryName', width: 170, render: (v) => <Tag color="volcano" style={{ borderRadius: 999 }}>{v}</Tag> },
    { title: 'Açıklama', dataIndex: 'description', ellipsis: true },
    { title: 'Tedarikçi', dataIndex: 'vendor', width: 160, render: (v) => v ?? '-' },
    { title: 'Fatura No', dataIndex: 'invoiceNo', width: 120, render: (v) => v ?? '-' },
    { title: 'Yöntem', dataIndex: 'paymentMethod', width: 130, render: (v: string) => paymentMethodLabels[v] ?? v },
    { title: 'Tutar', dataIndex: 'amount', width: 140, align: 'right', render: (v) => <b style={{ color: '#b91c1c' }}>{money(v)}</b> },
    ...(hasPermission('finance.write') ? [{
      title: '', width: 50, align: 'right' as const,
      render: (_: unknown, row: ExpenseItem) => (
        <Button danger type="text" size="small" icon={<DeleteOutlined />} onClick={() => Modal.confirm({
          title: 'Gider kaydı silinsin mi?', okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
          onOk: () => deleteExpense.mutate(row.expenseId),
        })} />
      ),
    }] : []),
  ];

  const totalCash = cashAccounts?.reduce((sum, a) => sum + a.balance, 0) ?? 0;
  const totalBank = bankAccounts?.reduce((sum, a) => sum + a.balance, 0) ?? 0;
  const incomeTotal = incomes?.items.reduce((sum, i) => sum + i.amount, 0) ?? 0;
  const expenseTotal = expenses?.items.reduce((sum, e) => sum + e.amount, 0) ?? 0;

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<WalletOutlined />}
        title="Gelir - Gider ve Kasa"
        subtitle="Kasa, banka, gelir ve gider kayıtları ile virman işlemleri"
        extra={
          <Space wrap>
            {hasPermission('finance.write') && (
              <>
                <Button icon={<SwapOutlined />} onClick={() => { transferForm.resetFields(); transferForm.setFieldsValue({ transferDate: dayjs(), fromType: 'Cash', toType: 'Bank' }); setTransferOpen(true); }}>Virman</Button>
                <Button icon={<PlusOutlined />} onClick={() => { expenseForm.resetFields(); expenseForm.setFieldsValue({ expenseDate: dayjs(), paymentMethod: 'BankTransfer' }); setExpenseOpen(true); }}>Gider Ekle</Button>
                <Button type="primary" icon={<PlusOutlined />} onClick={() => { incomeForm.resetFields(); incomeForm.setFieldsValue({ incomeDate: dayjs(), paymentMethod: 'BankTransfer' }); setIncomeOpen(true); }}>Gelir Ekle</Button>
              </>
            )}
          </Space>
        }
      />

      <div className="stat-grid" style={{ marginBottom: 16 }}>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Kasa Toplamı" value={totalCash} precision={2} prefix="₺" valueStyle={{ fontSize: 21, fontWeight: 700 }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{(cashAccounts ?? []).length} kasa hesabı</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Banka Toplamı" value={totalBank} precision={2} prefix="₺" valueStyle={{ fontSize: 21, fontWeight: 700 }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{(bankAccounts ?? []).length} banka hesabı</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Dönem Geliri (sayfa)" value={incomeTotal} precision={2} prefix="₺"
            valueStyle={{ fontSize: 21, fontWeight: 700, color: '#15803d' }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{number(incomes?.totalCount)} kayıt</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Dönem Gideri (sayfa)" value={expenseTotal} precision={2} prefix="₺"
            valueStyle={{ fontSize: 21, fontWeight: 700, color: '#b91c1c' }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{number(expenses?.totalCount)} kayıt</div>
        </Card>
      </div>

      <Card variant="borderless" styles={{ body: { padding: 16 } }}>
        <Space wrap style={{ marginBottom: 14 }}>
          <DatePicker.RangePicker value={range} format="DD.MM.YYYY"
            onChange={(values) => { if (values?.[0] && values?.[1]) { setRange([values[0], values[1]]); setPagination((p) => ({ ...p, page: 1 })); } }} />
          <Input.Search allowClear placeholder="Açıklama / tedarikçi ara..." style={{ width: 260 }}
            onSearch={(value) => { setSearch(value || undefined); setPagination((p) => ({ ...p, page: 1 })); }} />
        </Space>

        <Tabs
          activeKey={tab}
          onChange={setTab}
          items={[
            {
              key: 'incomes', label: 'Gelirler',
              children: (
                <Table rowKey="incomeId" loading={incomesLoading} dataSource={incomes?.items ?? []} columns={incomeColumns}
                  size="middle" scroll={{ x: 1000 }}
                  pagination={{
                    current: incomes?.page ?? 1, pageSize: incomes?.pageSize ?? 20, total: incomes?.totalCount ?? 0,
                    showSizeChanger: true, onChange: (page, pageSize) => setPagination({ page, pageSize }),
                  }} />
              ),
            },
            {
              key: 'expenses', label: 'Giderler',
              children: (
                <Table rowKey="expenseId" loading={expensesLoading} dataSource={expenses?.items ?? []} columns={expenseColumns}
                  size="middle" scroll={{ x: 1000 }}
                  pagination={{
                    current: expenses?.page ?? 1, pageSize: expenses?.pageSize ?? 20, total: expenses?.totalCount ?? 0,
                    showSizeChanger: true, onChange: (page, pageSize) => setPagination({ page, pageSize }),
                  }} />
              ),
            },
            {
              key: 'accounts', label: 'Kasa / Banka',
              children: (
                <Row gutter={[16, 16]}>
                  <Col xs={24} lg={10}>
                    <div style={{ fontWeight: 700, marginBottom: 10 }}><WalletOutlined /> Kasa Hesapları</div>
                    <Table rowKey="cashAccountId" size="small" pagination={false} dataSource={cashAccounts ?? []}
                      columns={[
                        { title: 'Hesap', dataIndex: 'name' },
                        { title: 'Açılış', dataIndex: 'openingBalance', align: 'right', render: (v) => money(v) },
                        { title: 'Bakiye', dataIndex: 'balance', align: 'right', render: (v) => <b>{money(v)}</b> },
                      ]} />
                  </Col>
                  <Col xs={24} lg={14}>
                    <div style={{ fontWeight: 700, marginBottom: 10 }}><BankOutlined /> Banka Hesapları</div>
                    <Table rowKey="bankAccountId" size="small" pagination={false} dataSource={bankAccounts ?? []}
                      columns={[
                        { title: 'Banka', dataIndex: 'bankName' },
                        { title: 'Hesap Adı', dataIndex: 'accountName' },
                        { title: 'IBAN', dataIndex: 'iban', render: (v) => <span style={{ fontSize: 11.5 }}>{v}</span> },
                        { title: 'Bakiye', dataIndex: 'balance', align: 'right', render: (v) => <b>{money(v)}</b> },
                      ]} />
                  </Col>
                </Row>
              ),
            },
          ]}
        />
      </Card>

      <Modal open={incomeOpen} title="Yeni Gelir" onCancel={() => setIncomeOpen(false)} onOk={() => incomeForm.submit()}
        okText="Kaydet" cancelText="Vazgeç" confirmLoading={createIncome.isPending} destroyOnHidden>
        <Form form={incomeForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createIncome.mutate({
          ...values, incomeDate: (values.incomeDate as Dayjs)?.format('YYYY-MM-DD'),
        })}>
          <Form.Item name="incomeCategoryId" label="Kategori" rules={[{ required: true, message: 'Kategori seçin.' }]}>
            <Select options={(incomeCategories ?? []).map((c) => ({ value: c.id, label: c.name }))} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="amount" label="Tutar (₺)" rules={[{ required: true, message: 'Tutar girin.' }]}>
                <InputNumber style={{ width: '100%' }} min={0.01} precision={2} />
              </Form.Item>
            </Col>
            <Col span={12}><Form.Item name="incomeDate" label="Tarih"><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="paymentMethod" label="Ödeme Yöntemi">
                <Select options={Object.entries(paymentMethodLabels).map(([value, label]) => ({ value, label }))} />
              </Form.Item>
            </Col>
            <Col span={12}><Form.Item name="receiptNo" label="Fiş No"><Input /></Form.Item></Col>
          </Row>
          <Form.Item name="cashAccountId" label="Kasa Hesabı">
            <Select allowClear options={(cashAccounts ?? []).map((a) => ({ value: a.cashAccountId, label: `${a.name} · ${money(a.balance)}` }))} />
          </Form.Item>
          <Form.Item name="bankAccountId" label="Banka Hesabı">
            <Select allowClear options={(bankAccounts ?? []).map((a) => ({ value: a.bankAccountId, label: `${a.bankName} · ${money(a.balance)}` }))} />
          </Form.Item>
          <Form.Item name="description" label="Açıklama"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>

      <Modal open={expenseOpen} title="Yeni Gider" onCancel={() => setExpenseOpen(false)} onOk={() => expenseForm.submit()}
        okText="Kaydet" cancelText="Vazgeç" confirmLoading={createExpense.isPending} destroyOnHidden>
        <Form form={expenseForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createExpense.mutate({
          ...values, expenseDate: (values.expenseDate as Dayjs)?.format('YYYY-MM-DD'),
        })}>
          <Form.Item name="expenseCategoryId" label="Kategori" rules={[{ required: true, message: 'Kategori seçin.' }]}>
            <Select options={(expenseCategories ?? []).map((c) => ({ value: c.id, label: c.name }))} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="amount" label="Tutar (₺)" rules={[{ required: true, message: 'Tutar girin.' }]}>
                <InputNumber style={{ width: '100%' }} min={0.01} precision={2} />
              </Form.Item>
            </Col>
            <Col span={12}><Form.Item name="expenseDate" label="Tarih"><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="vendor" label="Tedarikçi"><Input /></Form.Item></Col>
            <Col span={12}><Form.Item name="invoiceNo" label="Fatura No"><Input /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="paymentMethod" label="Ödeme Yöntemi">
                <Select options={Object.entries(paymentMethodLabels).map(([value, label]) => ({ value, label }))} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="cashAccountId" label="Kasa Hesabı">
                <Select allowClear options={(cashAccounts ?? []).map((a) => ({ value: a.cashAccountId, label: a.name }))} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="bankAccountId" label="Banka Hesabı">
            <Select allowClear options={(bankAccounts ?? []).map((a) => ({ value: a.bankAccountId, label: a.bankName }))} />
          </Form.Item>
          <Form.Item name="description" label="Açıklama"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>

      <Modal open={transferOpen} title="Virman (Hesaplar Arası Transfer)" onCancel={() => setTransferOpen(false)}
        onOk={() => transferForm.submit()} okText="Virman Yap" cancelText="Vazgeç" confirmLoading={createTransfer.isPending} destroyOnHidden>
        <Form form={transferForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createTransfer.mutate({
          ...values, transferDate: (values.transferDate as Dayjs)?.format('YYYY-MM-DD'),
        })}>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="fromType" label="Kaynak Hesap Türü">
                <Select options={[{ value: 'Cash', label: 'Kasa' }, { value: 'Bank', label: 'Banka' }]} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="fromAccountId" label="Kaynak Hesap" rules={[{ required: true, message: 'Hesap seçin.' }]}>
                <Select options={[
                  ...(cashAccounts ?? []).map((a) => ({ value: a.cashAccountId, label: `${a.name} · ${money(a.balance)}` })),
                  ...(bankAccounts ?? []).map((a) => ({ value: a.bankAccountId, label: `${a.bankName} · ${money(a.balance)}` })),
                ]} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="toType" label="Hedef Hesap Türü">
                <Select options={[{ value: 'Cash', label: 'Kasa' }, { value: 'Bank', label: 'Banka' }]} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="toAccountId" label="Hedef Hesap" rules={[{ required: true, message: 'Hesap seçin.' }]}>
                <Select options={[
                  ...(cashAccounts ?? []).map((a) => ({ value: a.cashAccountId, label: `${a.name} · ${money(a.balance)}` })),
                  ...(bankAccounts ?? []).map((a) => ({ value: a.bankAccountId, label: `${a.bankName} · ${money(a.balance)}` })),
                ]} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="amount" label="Tutar (₺)" rules={[{ required: true, message: 'Tutar girin.' }]}>
                <InputNumber style={{ width: '100%' }} min={0.01} precision={2} />
              </Form.Item>
            </Col>
            <Col span={12}><Form.Item name="transferDate" label="Tarih"><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
          </Row>
          <Form.Item name="description" label="Açıklama"><Input /></Form.Item>
          <div style={{ fontSize: 12, color: '#94a3b8' }}>
            <ArrowRightOutlined /> Kasa/banka hesapları arasında transfer kaydı oluşturur; bakiye hesaplarına yansır.
          </div>
        </Form>
      </Modal>
    </div>
  );
}
