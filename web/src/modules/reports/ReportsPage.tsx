import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import {
  Button, Card, Col, DatePicker, Input, Progress, Row, Select, Space, Statistic, Table, Tabs, Tag, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { DownloadOutlined, PieChartOutlined, ReloadOutlined } from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import dayjs, { type Dayjs } from 'dayjs';
import { Bar, BarChart, CartesianGrid, Cell, Legend, Line, ComposedChart, Pie, PieChart, ResponsiveContainer, Tooltip as ChartTooltip, XAxis, YAxis } from 'recharts';
import { reportApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader } from '../../components/ui';
import { compactMoney, date, money, monthLabel, number } from '../../utils/format';
import type { DebtorItem } from '../../types';

export default function ReportsPage() {
  const navigate = useNavigate();
  const [messageApi, contextHolder] = message.useMessage();
  const [tab, setTab] = useState('debtors');

  const [debtorSearch, setDebtorSearch] = useState<string | undefined>();
  const [debtorPage, setDebtorPage] = useState({ page: 1, pageSize: 20 });
  const { data: debtors, isLoading: debtorsLoading, refetch: refetchDebtors } = useQuery({
    queryKey: ['report-debtors', debtorSearch, debtorPage],
    queryFn: () => reportApi.debtors({ page: debtorPage.page, pageSize: debtorPage.pageSize, search: debtorSearch }),
    enabled: tab === 'debtors',
  });

  const [range, setRange] = useState<[Dayjs, Dayjs]>([dayjs().startOf('year'), dayjs()]);
  const { data: collectionReport, isLoading: collectionLoading } = useQuery({
    queryKey: ['report-collections', range[0].format('YYYY-MM-DD'), range[1].format('YYYY-MM-DD')],
    queryFn: () => reportApi.collections(range[0].format('YYYY-MM-DD'), range[1].format('YYYY-MM-DD')),
    enabled: tab === 'collections',
  });

  const { data: incomeExpense, isLoading: incomeExpenseLoading } = useQuery({
    queryKey: ['report-income-expense', range[0].format('YYYY-MM-DD'), range[1].format('YYYY-MM-DD')],
    queryFn: () => reportApi.incomeExpense(range[0].format('YYYY-MM-DD'), range[1].format('YYYY-MM-DD')),
    enabled: tab === 'incomeExpense',
  });

  const [budgetYear, setBudgetYear] = useState(dayjs().year());
  const { data: budget, isLoading: budgetLoading } = useQuery({
    queryKey: ['report-budget', budgetYear], queryFn: () => reportApi.budgetComparison(budgetYear), enabled: tab === 'budget',
  });

  const exportDebtors = async () => {
    try {
      const blob = await reportApi.exportDebtors({ search: debtorSearch });
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url; link.download = `borclu-villalar-${dayjs().format('YYYYMMDD')}.xlsx`;
      link.click();
      URL.revokeObjectURL(url);
      messageApi.success('Excel dosyası indirildi.');
    } catch (error) {
      messageApi.error(getErrorMessage(error));
    }
  };

  const debtorColumns: ColumnsType<DebtorItem> = [
    { title: 'Villa', dataIndex: 'villaNo', width: 90, render: (v, row) => <Button type="link" style={{ padding: 0, fontWeight: 700 }} onClick={() => navigate(`/villas/${row.villaId}`)}>{v}</Button> },
    { title: 'Blok', dataIndex: 'blockName', width: 100 },
    { title: 'Malik', dataIndex: 'ownerName', render: (v) => v ?? '-' },
    { title: 'Telefon', dataIndex: 'phone', width: 140, render: (v) => v ?? '-' },
    { title: 'Bakiye', dataIndex: 'balance', width: 140, align: 'right', render: (v) => <b style={{ color: '#b91c1c' }}>{money(v)}</b> },
    { title: 'Gecikmiş', dataIndex: 'overdueAmount', width: 140, align: 'right', render: (v) => <span style={{ color: '#b45309' }}>{money(v)}</span> },
    { title: 'Borç Adedi', dataIndex: 'overdueCount', width: 100, align: 'center', render: (v) => <Tag color="red" style={{ borderRadius: 999 }}>{v}</Tag> },
    { title: 'En Eski Vade', dataIndex: 'oldestDueDate', width: 120, render: (v) => date(v) },
    { title: 'Son Ödeme', dataIndex: 'lastPaymentDate', width: 120, render: (v) => date(v) },
  ];

  const PIE_COLORS = ['#0f766e', '#14b8a6', '#2dd4bf', '#0ea5e9', '#6366f1'];

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<PieChartOutlined />}
        title="Raporlar"
        subtitle="Borçlu analizi, tahsilat performansı, gelir-gider ve bütçe karşılaştırması"
        extra={<Button icon={<ReloadOutlined />} onClick={() => refetchDebtors()}>Yenile</Button>}
      />

      <Card variant="borderless" styles={{ body: { padding: 16 } }}>
        <Tabs activeKey={tab} onChange={setTab} items={[
          {
            key: 'debtors', label: 'Borçlu Villalar',
            children: (
              <div>
                <Space wrap style={{ marginBottom: 14 }}>
                  <Input.Search allowClear placeholder="Villa no, malik veya telefon..." style={{ width: 280 }}
                    onSearch={(value) => { setDebtorSearch(value || undefined); setDebtorPage((p) => ({ ...p, page: 1 })); }} />
                  <Button icon={<DownloadOutlined />} onClick={exportDebtors}>Excel'e Aktar</Button>
                  <Tag color="red" style={{ borderRadius: 999 }}>{number(debtors?.totalCount)} borçlu villa</Tag>
                </Space>
                <Table rowKey="villaId" loading={debtorsLoading} dataSource={debtors?.items ?? []} columns={debtorColumns}
                  size="middle" scroll={{ x: 1100 }}
                  pagination={{
                    current: debtors?.page ?? 1, pageSize: debtors?.pageSize ?? 20, total: debtors?.totalCount ?? 0,
                    showSizeChanger: true, onChange: (page, pageSize) => setDebtorPage({ page, pageSize }),
                  }} />
              </div>
            ),
          },
          {
            key: 'collections', label: 'Tahsilat Raporu',
            children: (
              <div>
                <Space wrap style={{ marginBottom: 16 }}>
                  <DatePicker.RangePicker value={range} format="DD.MM.YYYY"
                    onChange={(values) => { if (values?.[0] && values?.[1]) setRange([values[0], values[1]]); }} />
                </Space>
                <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
                  <Col xs={12} md={6}><Card size="small" className="kpi-card"><Statistic title="Tahsilat Adedi" value={collectionReport?.count ?? 0} /></Card></Col>
                  <Col xs={12} md={6}><Card size="small" className="kpi-card"><Statistic title="Toplam Tahsilat" value={collectionReport?.total ?? 0} precision={2} prefix="₺" /></Card></Col>
                  <Col xs={12} md={6}><Card size="small" className="kpi-card"><Statistic title="İptal Edilen" value={collectionReport?.cancelledTotal ?? 0} precision={2} prefix="₺" valueStyle={{ color: '#b91c1c' }} /></Card></Col>
                  <Col xs={12} md={6}><Card size="small" className="kpi-card"><Statistic title="Ortalama Tahsilat"
                    value={collectionReport && collectionReport.count > 0 ? collectionReport.total / collectionReport.count : 0} precision={2} prefix="₺" /></Card></Col>
                </Row>
                <Row gutter={[16, 16]}>
                  <Col xs={24} lg={14}>
                    <Card size="small" variant="borderless" title="Aylık Tahsilat">
                      <ResponsiveContainer width="100%" height={280}>
                        <BarChart data={collectionReport?.byMonth ?? []}>
                          <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#eef2f1" />
                          <XAxis dataKey="period" tickFormatter={(v) => monthLabel(v)} tick={{ fontSize: 11 }} axisLine={false} tickLine={false} />
                          <YAxis tickFormatter={(v) => compactMoney(Number(v))} tick={{ fontSize: 11 }} axisLine={false} tickLine={false} width={70} />
                          <ChartTooltip formatter={(value: unknown) => money(Number(value))} labelFormatter={(v) => monthLabel(String(v))} />
                          <Bar dataKey="total" name="Tahsilat" fill="#0f766e" radius={[6, 6, 0, 0]} />
                        </BarChart>
                      </ResponsiveContainer>
                    </Card>
                  </Col>
                  <Col xs={24} lg={10}>
                    <Card size="small" variant="borderless" title="Ödeme Yöntemi Dağılımı">
                      <ResponsiveContainer width="100%" height={280}>
                        <PieChart>
                          <Pie data={collectionReport?.byMethod ?? []} dataKey="total" nameKey="method" innerRadius={55} outerRadius={90} paddingAngle={3} strokeWidth={0}>
                            {(collectionReport?.byMethod ?? []).map((entry, index) => (
                              <Cell key={entry.method} fill={PIE_COLORS[index % PIE_COLORS.length]} />
                            ))}
                          </Pie>
                          <ChartTooltip formatter={(value: unknown) => money(Number(value))} />
                          <Legend iconType="circle" wrapperStyle={{ fontSize: 11 }} />
                        </PieChart>
                      </ResponsiveContainer>
                    </Card>
                  </Col>
                  <Col span={24}>
                    <Table rowKey="blockName" size="small" loading={collectionLoading}
                      dataSource={collectionReport?.byBlock ?? []} pagination={false}
                      columns={[
                        { title: 'Blok', dataIndex: 'blockName' },
                        { title: 'Tahsilat Adedi', dataIndex: 'villaCount', align: 'center' },
                        { title: 'Tahsil Edilen', dataIndex: 'collected', align: 'right', render: (v) => money(v) },
                        { title: 'Blok Bakiyesi', dataIndex: 'outstanding', align: 'right', render: (v) => <span style={{ color: v > 0 ? '#b91c1c' : '#15803d' }}>{money(v)}</span> },
                      ]} />
                  </Col>
                </Row>
              </div>
            ),
          },
          {
            key: 'incomeExpense', label: 'Gelir - Gider',
            children: (
              <div>
                <Space style={{ marginBottom: 16 }}>
                  <DatePicker.RangePicker value={range} format="DD.MM.YYYY"
                    onChange={(values) => { if (values?.[0] && values?.[1]) setRange([values[0], values[1]]); }} />
                </Space>
                <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
                  <Col xs={12} md={8}><Card size="small" className="kpi-card"><Statistic title="Toplam Gelir" value={incomeExpense?.totalIncome ?? 0} precision={2} prefix="₺" valueStyle={{ color: '#15803d' }} /></Card></Col>
                  <Col xs={12} md={8}><Card size="small" className="kpi-card"><Statistic title="Toplam Gider" value={incomeExpense?.totalExpense ?? 0} precision={2} prefix="₺" valueStyle={{ color: '#b91c1c' }} /></Card></Col>
                  <Col xs={24} md={8}><Card size="small" className="kpi-card"><Statistic title="Net Sonuç" value={incomeExpense?.net ?? 0} precision={2} prefix="₺"
                    valueStyle={{ color: (incomeExpense?.net ?? 0) >= 0 ? '#15803d' : '#b91c1c' }} /></Card></Col>
                </Row>
                <Card size="small" variant="borderless" title="Aylık Gelir - Gider" loading={incomeExpenseLoading}>
                  <ResponsiveContainer width="100%" height={300}>
                    <ComposedChart data={incomeExpense?.monthly ?? []}>
                      <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#eef2f1" />
                      <XAxis dataKey="period" tickFormatter={(v) => monthLabel(v)} tick={{ fontSize: 11 }} axisLine={false} tickLine={false} />
                      <YAxis tickFormatter={(v) => compactMoney(Number(v))} tick={{ fontSize: 11 }} axisLine={false} tickLine={false} width={70} />
                      <ChartTooltip formatter={(value: unknown, name: unknown) => [money(Number(value)), String(name)]} labelFormatter={(v) => monthLabel(String(v))} />
                      <Legend iconType="circle" wrapperStyle={{ fontSize: 12 }} />
                      <Bar dataKey="income" name="Gelir" fill="#0f766e" radius={[4, 4, 0, 0]} />
                      <Bar dataKey="expense" name="Gider" fill="#f59e0b" radius={[4, 4, 0, 0]} />
                      <Line type="monotone" dataKey="net" name="Net" stroke="#6366f1" strokeWidth={2.5} dot={false} />
                    </ComposedChart>
                  </ResponsiveContainer>
                </Card>
                <Row gutter={[16, 16]} style={{ marginTop: 16 }}>
                  <Col xs={24} lg={12}>
                    <Card size="small" variant="borderless" title="Gelir Kategorileri">
                      <Table rowKey="category" size="small" pagination={false} dataSource={incomeExpense?.incomeByCategory ?? []}
                        columns={[
                          { title: 'Kategori', dataIndex: 'category' },
                          { title: 'Tutar', dataIndex: 'amount', align: 'right', render: (v) => <b style={{ color: '#15803d' }}>{money(v)}</b> },
                        ]} />
                    </Card>
                  </Col>
                  <Col xs={24} lg={12}>
                    <Card size="small" variant="borderless" title="Gider Kategorileri">
                      <Table rowKey="category" size="small" pagination={false} dataSource={incomeExpense?.expenseByCategory ?? []}
                        columns={[
                          { title: 'Kategori', dataIndex: 'category' },
                          { title: 'Tutar', dataIndex: 'amount', align: 'right', render: (v) => <b style={{ color: '#b91c1c' }}>{money(v)}</b> },
                        ]} />
                    </Card>
                  </Col>
                </Row>
              </div>
            ),
          },
          {
            key: 'budget', label: 'Bütçe Karşılaştırması',
            children: (
              <div>
                <Space style={{ marginBottom: 16 }}>
                  <Select style={{ width: 140 }} value={budgetYear} onChange={setBudgetYear}
                    options={[0, 1, 2].map((i) => ({ value: dayjs().year() - i, label: `${dayjs().year() - i} yılı` }))} />
                  <Tag color="blue" style={{ borderRadius: 999 }}>Planlanan: {money(budget?.totalPlanned)}</Tag>
                  <Tag color="red" style={{ borderRadius: 999 }}>Gerçekleşen: {money(budget?.totalActual)}</Tag>
                </Space>
                <Table rowKey="category" size="middle" loading={budgetLoading} dataSource={budget?.lines ?? []} pagination={false}
                  columns={[
                    { title: 'Kategori', dataIndex: 'category' },
                    { title: 'Planlanan', dataIndex: 'planned', align: 'right', render: (v) => money(v) },
                    { title: 'Gerçekleşen', dataIndex: 'actual', align: 'right', render: (v) => money(v) },
                    {
                      title: 'Fark', dataIndex: 'variance', align: 'right',
                      render: (v) => <b style={{ color: v >= 0 ? '#15803d' : '#b91c1c' }}>{money(v)}</b>,
                    },
                    {
                      title: 'Kullanım', width: 220,
                      render: (_, row) => {
                        const percent = row.planned > 0 ? Math.min(999, Math.round((row.actual / row.planned) * 100)) : 0;
                        return <Progress percent={Math.min(100, percent)} size="small" format={() => `${percent}%`}
                          status={percent > 100 ? 'exception' : percent > 85 ? 'active' : 'normal'} />;
                      },
                    },
                  ]} />
              </div>
            ),
          },
        ]} />
      </Card>
    </div>
  );
}
