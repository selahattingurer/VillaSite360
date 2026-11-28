import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button, Card, Col, DatePicker, Form, Input, InputNumber, Modal, Row, Select, Space, Statistic, Switch, Table, Tabs, Tag, message,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { CalendarOutlined, CheckOutlined, CloseOutlined, PlusOutlined, ReloadOutlined, TeamOutlined, WalletOutlined } from '@ant-design/icons';
import dayjs, { type Dayjs } from 'dayjs';
import { hrApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader, StatusTag } from '../../components/ui';
import { advanceStatusLabels, date, leaveStatusLabels, money, number } from '../../utils/format';
import type { AdvanceRequestItem, EmployeeItem, LeaveRequestItem } from '../../types';
import { useAuth } from '../../hooks/useAuth';

export default function EmployeesPage() {
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const [messageApi, contextHolder] = message.useMessage();

  const [tab, setTab] = useState('employees');
  const [filters, setFilters] = useState<{ search?: string; departmentId?: number }>({});
  const [pagination, setPagination] = useState({ page: 1, pageSize: 20 });
  const [employeeModal, setEmployeeModal] = useState(false);
  const [editing, setEditing] = useState<EmployeeItem | null>(null);
  const [leaveModal, setLeaveModal] = useState(false);
  const [advanceModal, setAdvanceModal] = useState(false);
  const [employeeForm] = Form.useForm();
  const [leaveForm] = Form.useForm();
  const [advanceForm] = Form.useForm();

  const params = { page: pagination.page, pageSize: pagination.pageSize, ...filters };
  const { data: employees, isLoading, isFetching, refetch } = useQuery({ queryKey: ['employees', params], queryFn: () => hrApi.employees(params) });
  const { data: departments } = useQuery({ queryKey: ['departments'], queryFn: hrApi.departments });
  const { data: positions } = useQuery({ queryKey: ['positions'], queryFn: hrApi.positions });
  const { data: leaveTypes } = useQuery({ queryKey: ['leave-types'], queryFn: hrApi.leaveTypes });
  const { data: leaves, isLoading: leavesLoading } = useQuery({ queryKey: ['leave-requests'], queryFn: () => hrApi.leaves() });
  const { data: advances, isLoading: advancesLoading } = useQuery({ queryKey: ['advance-requests'], queryFn: () => hrApi.advances() });
  const { data: payroll, isLoading: payrollLoading } = useQuery({ queryKey: ['payroll'], queryFn: () => hrApi.payroll() });

  const saveEmployee = useMutation({
    mutationFn: (values: Record<string, unknown>) => editing ? hrApi.updateEmployee(editing.employeeId, values) : hrApi.createEmployee(values),
    onSuccess: () => { messageApi.success(editing ? 'Personel güncellendi.' : 'Personel oluşturuldu.'); setEmployeeModal(false); setEditing(null); employeeForm.resetFields(); queryClient.invalidateQueries({ queryKey: ['employees'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const decideLeave = useMutation({
    mutationFn: ({ id, approve }: { id: number; approve: boolean }) => hrApi.decideLeave(id, approve),
    onSuccess: () => { messageApi.success('İzin talebi güncellendi.'); queryClient.invalidateQueries({ queryKey: ['leave-requests'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const decideAdvance = useMutation({
    mutationFn: ({ id, approve }: { id: number; approve: boolean }) => hrApi.decideAdvance(id, approve),
    onSuccess: () => { messageApi.success('Avans talebi güncellendi.'); queryClient.invalidateQueries({ queryKey: ['advance-requests'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const createLeave = useMutation({
    mutationFn: (values: Record<string, unknown>) => hrApi.createLeave(values),
    onSuccess: () => { messageApi.success('İzin talebi oluşturuldu.'); setLeaveModal(false); leaveForm.resetFields(); queryClient.invalidateQueries({ queryKey: ['leave-requests'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const createAdvance = useMutation({
    mutationFn: (values: Record<string, unknown>) => hrApi.createAdvance(values),
    onSuccess: () => { messageApi.success('Avans talebi oluşturuldu.'); setAdvanceModal(false); advanceForm.resetFields(); queryClient.invalidateQueries({ queryKey: ['advance-requests'] }); },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const employeeColumns: ColumnsType<EmployeeItem> = [
    {
      title: 'Personel', dataIndex: 'fullName',
      render: (v, row) => (
        <div>
          <div style={{ fontWeight: 600 }}>{v}</div>
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{row.employeeNo} · {row.position ?? '-'}</div>
        </div>
      ),
    },
    { title: 'Departman', dataIndex: 'department', width: 160, render: (v) => v ? <Tag style={{ borderRadius: 999 }}>{v}</Tag> : '-' },
    { title: 'Telefon', dataIndex: 'phone', width: 140 },
    { title: 'İşe Giriş', dataIndex: 'hireDate', width: 120, render: (v) => date(v) },
    { title: 'Maaş', dataIndex: 'salary', width: 130, align: 'right', render: (v) => v ? money(v) : <span className="muted">Gizli</span> },
    { title: 'Bekleyen İzin', dataIndex: 'openLeaveRequests', width: 120, align: 'center', render: (v) => v > 0 ? <Tag color="gold" style={{ borderRadius: 999 }}>{v}</Tag> : '-' },
    { title: 'Durum', dataIndex: 'isActive', width: 90, render: (v) => <Tag color={v ? 'green' : 'default'} style={{ borderRadius: 999 }}>{v ? 'Aktif' : 'Pasif'}</Tag> },
    {
      title: '', width: 80, align: 'right',
      render: (_, row) => hasPermission('employees.write') ? (
        <Button size="small" type="text" onClick={() => {
          setEditing(row);
          employeeForm.setFieldsValue({ ...row });
          setEmployeeModal(true);
        }}>Düzenle</Button>
      ) : null,
    },
  ];

  const leaveColumns: ColumnsType<LeaveRequestItem> = [
    { title: 'Personel', dataIndex: 'employeeName', render: (v) => <b>{v}</b> },
    { title: 'Tür', dataIndex: 'leaveType', width: 140 },
    { title: 'Dönem', width: 210, render: (_, row) => `${date(row.startDate)} - ${date(row.endDate)}` },
    { title: 'Gün', dataIndex: 'dayCount', width: 70, align: 'center' },
    { title: 'Gerekçe', dataIndex: 'reason', ellipsis: true },
    { title: 'Durum', dataIndex: 'status', width: 130, render: (v: string) => <StatusTag status={v} labels={leaveStatusLabels} /> },
    {
      title: '', width: 130, align: 'right',
      render: (_, row) => row.status === 'Pending' && hasPermission('employees.write') ? (
        <Space size={4}>
          <Button size="small" type="primary" ghost icon={<CheckOutlined />} onClick={() => decideLeave.mutate({ id: row.leaveRequestId, approve: true })}>Onayla</Button>
          <Button size="small" danger icon={<CloseOutlined />} onClick={() => decideLeave.mutate({ id: row.leaveRequestId, approve: false })} />
        </Space>
      ) : null,
    },
  ];

  const advanceColumns: ColumnsType<AdvanceRequestItem> = [
    { title: 'Personel', dataIndex: 'employeeName', render: (v) => <b>{v}</b> },
    { title: 'Talep Tarihi', dataIndex: 'requestDate', width: 120, render: (v) => date(v) },
    { title: 'Tutar', dataIndex: 'amount', width: 140, align: 'right', render: (v) => money(v) },
    { title: 'Taksit', dataIndex: 'installmentCount', width: 80, align: 'center', render: (v) => v ?? '-' },
    { title: 'Gerekçe', dataIndex: 'reason', ellipsis: true },
    { title: 'Durum', dataIndex: 'status', width: 130, render: (v: string) => <StatusTag status={v} labels={advanceStatusLabels} /> },
    {
      title: '', width: 130, align: 'right',
      render: (_, row) => row.status === 'Pending' && hasPermission('employees.write') ? (
        <Space size={4}>
          <Button size="small" type="primary" ghost icon={<CheckOutlined />} onClick={() => decideAdvance.mutate({ id: row.advanceRequestId, approve: true })}>Onayla</Button>
          <Button size="small" danger icon={<CloseOutlined />} onClick={() => decideAdvance.mutate({ id: row.advanceRequestId, approve: false })} />
        </Space>
      ) : null,
    },
  ];

  const payrollData = payroll as { year: number; month: number; activeEmployeeCount: number; totalSalary: number; paidAdvances: number; totalCost: number; lines: { employeeId: number; fullName: string; department?: string; salary?: number }[] } | undefined;

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<TeamOutlined />}
        title="Personel Yönetimi"
        subtitle="Personel kartları, izin, avans ve aylık bordro özeti"
        extra={
          <Space wrap>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('employees.write') && (
              <>
                <Button icon={<WalletOutlined />} onClick={() => { advanceForm.resetFields(); setAdvanceModal(true); }}>Avans Talebi</Button>
                <Button icon={<CalendarOutlined />} onClick={() => { leaveForm.resetFields(); setLeaveModal(true); }}>İzin Talebi</Button>
                <Button type="primary" icon={<PlusOutlined />} onClick={() => {
                  setEditing(null); employeeForm.resetFields(); employeeForm.setFieldsValue({ isActive: true, hireDate: dayjs() }); setEmployeeModal(true);
                }}>Yeni Personel</Button>
              </>
            )}
          </Space>
        }
      />

      <Card variant="borderless" styles={{ body: { padding: 16 } }}>
        <Tabs activeKey={tab} onChange={setTab} items={[
          {
            key: 'employees', label: 'Personel Listesi',
            children: (
              <div>
                <Space wrap style={{ marginBottom: 14 }}>
                  <Input.Search allowClear placeholder="Ad, personel no veya telefon..." style={{ width: 280 }}
                    onSearch={(value) => { setFilters((prev) => ({ ...prev, search: value || undefined })); setPagination((p) => ({ ...p, page: 1 })); }} />
                  <Select allowClear placeholder="Departman" style={{ width: 170 }}
                    options={(departments ?? []).map((d) => ({ value: d.departmentId, label: d.name }))}
                    value={filters.departmentId}
                    onChange={(value) => { setFilters((prev) => ({ ...prev, departmentId: value })); setPagination((p) => ({ ...p, page: 1 })); }} />
                </Space>
                <Table rowKey="employeeId" loading={isLoading} dataSource={employees?.items ?? []} columns={employeeColumns}
                  size="middle" scroll={{ x: 1050 }}
                  pagination={{
                    current: employees?.page ?? 1, pageSize: employees?.pageSize ?? 20, total: employees?.totalCount ?? 0,
                    showSizeChanger: true, showTotal: (t) => `${number(t)} personel`,
                    onChange: (page, pageSize) => setPagination({ page, pageSize }),
                  }} />
              </div>
            ),
          },
          {
            key: 'leaves', label: `İzin Talepleri (${leaves?.filter((l) => l.status === 'Pending').length ?? 0} bekleyen)`,
            children: <Table rowKey="leaveRequestId" loading={leavesLoading} dataSource={leaves ?? []} columns={leaveColumns}
              size="middle" pagination={{ pageSize: 20, showSizeChanger: false }} />,
          },
          {
            key: 'advances', label: `Avans Talepleri (${advances?.filter((a) => a.status === 'Pending').length ?? 0} bekleyen)`,
            children: <Table rowKey="advanceRequestId" loading={advancesLoading} dataSource={advances ?? []} columns={advanceColumns}
              size="middle" pagination={{ pageSize: 20, showSizeChanger: false }} />,
          },
          {
            key: 'payroll', label: 'Bordro Özeti',
            children: (
              <div>
                <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
                  <Col xs={12} md={6}><Card size="small" className="kpi-card"><Statistic title="Aktif Personel" value={payrollData?.activeEmployeeCount ?? 0} /></Card></Col>
                  <Col xs={12} md={6}><Card size="small" className="kpi-card"><Statistic title="Maaş Toplamı" value={payrollData?.totalSalary ?? 0} precision={2} prefix="₺" /></Card></Col>
                  <Col xs={12} md={6}><Card size="small" className="kpi-card"><Statistic title="Avanslar" value={payrollData?.paidAdvances ?? 0} precision={2} prefix="₺" /></Card></Col>
                  <Col xs={12} md={6}><Card size="small" className="kpi-card"><Statistic title="Toplam Maliyet" value={payrollData?.totalCost ?? 0} precision={2} prefix="₺" /></Card></Col>
                </Row>
                <Table rowKey="employeeId" loading={payrollLoading} dataSource={payrollData?.lines ?? []} size="small"
                  pagination={{ pageSize: 20, showSizeChanger: false }}
                  columns={[
                    { title: 'Personel', dataIndex: 'fullName' },
                    { title: 'Departman', dataIndex: 'department', render: (v) => v ?? '-' },
                    { title: 'Maaş', dataIndex: 'salary', align: 'right', render: (v) => v ? money(v) : '-' },
                  ]} />
              </div>
            ),
          },
        ]} />
      </Card>

      <Modal open={employeeModal} title={editing ? 'Personel Düzenle' : 'Yeni Personel'} width={640}
        onCancel={() => { setEmployeeModal(false); setEditing(null); }} onOk={() => employeeForm.submit()}
        okText="Kaydet" cancelText="Vazgeç" confirmLoading={saveEmployee.isPending} destroyOnHidden>
        <Form form={employeeForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => saveEmployee.mutate({
          ...values,
          hireDate: (values.hireDate as Dayjs)?.format('YYYY-MM-DD'),
          leaveDate: values.leaveDate ? (values.leaveDate as Dayjs).format('YYYY-MM-DD') : null,
        })}>
          <Row gutter={12}>
            <Col span={8}><Form.Item name="employeeNo" label="Personel No" rules={[{ required: true, message: 'No girin.' }]}><Input /></Form.Item></Col>
            <Col span={8}><Form.Item name="firstName" label="Ad" rules={[{ required: true }]}><Input /></Form.Item></Col>
            <Col span={8}><Form.Item name="lastName" label="Soyad" rules={[{ required: true }]}><Input /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="phone" label="Telefon"><Input /></Form.Item></Col>
            <Col span={12}><Form.Item name="email" label="E-posta"><Input /></Form.Item></Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="departmentId" label="Departman">
                <Select allowClear options={(departments ?? []).map((d) => ({ value: d.departmentId, label: d.name }))} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="positionId" label="Pozisyon">
                <Select allowClear options={(positions ?? []).map((p) => ({ value: p.positionId, label: p.name }))} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={8}><Form.Item name="hireDate" label="İşe Giriş"><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
            <Col span={8}><Form.Item name="salary" label="Maaş (₺)"><InputNumber style={{ width: '100%' }} min={0} precision={2} /></Form.Item></Col>
            <Col span={8}><Form.Item name="identityNumber" label="Kimlik No"><Input /></Form.Item></Col>
          </Row>
          <Form.Item name="isActive" label="Aktif" valuePropName="checked"><Switch /></Form.Item>
          <Form.Item name="notes" label="Notlar"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>

      <Modal open={leaveModal} title="İzin Talebi" onCancel={() => setLeaveModal(false)} onOk={() => leaveForm.submit()}
        okText="Oluştur" cancelText="Vazgeç" confirmLoading={createLeave.isPending} destroyOnHidden>
        <Form form={leaveForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createLeave.mutate({
          ...values,
          startDate: (values.startDate as Dayjs)?.format('YYYY-MM-DD'),
          endDate: (values.endDate as Dayjs)?.format('YYYY-MM-DD'),
        })}>
          <Form.Item name="employeeId" label="Personel" rules={[{ required: true, message: 'Personel seçin.' }]}>
            <Select showSearch optionFilterProp="label" options={(employees?.items ?? []).map((e) => ({ value: e.employeeId, label: e.fullName }))} />
          </Form.Item>
          <Form.Item name="leaveTypeId" label="İzin Türü" rules={[{ required: true, message: 'Tür seçin.' }]}>
            <Select options={(leaveTypes ?? []).map((t) => ({ value: t.leaveTypeId, label: `${t.name} (${t.defaultDays} gün)` }))} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="startDate" label="Başlangıç" rules={[{ required: true }]}><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
            <Col span={12}><Form.Item name="endDate" label="Bitiş" rules={[{ required: true }]}><DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" /></Form.Item></Col>
          </Row>
          <Form.Item name="reason" label="Gerekçe"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>

      <Modal open={advanceModal} title="Avans Talebi" onCancel={() => setAdvanceModal(false)} onOk={() => advanceForm.submit()}
        okText="Oluştur" cancelText="Vazgeç" confirmLoading={createAdvance.isPending} destroyOnHidden>
        <Form form={advanceForm} layout="vertical" style={{ marginTop: 12 }} onFinish={(values) => createAdvance.mutate(values)}>
          <Form.Item name="employeeId" label="Personel" rules={[{ required: true, message: 'Personel seçin.' }]}>
            <Select showSearch optionFilterProp="label" options={(employees?.items ?? []).map((e) => ({ value: e.employeeId, label: e.fullName }))} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}><Form.Item name="amount" label="Tutar (₺)" rules={[{ required: true }]}><InputNumber style={{ width: '100%' }} min={0.01} precision={2} /></Form.Item></Col>
            <Col span={12}><Form.Item name="installmentCount" label="Taksit Sayısı"><InputNumber style={{ width: '100%' }} min={1} max={12} /></Form.Item></Col>
          </Row>
          <Form.Item name="reason" label="Gerekçe"><Input.TextArea rows={2} /></Form.Item>
        </Form>
      </Modal>
    </div>
  );
}

