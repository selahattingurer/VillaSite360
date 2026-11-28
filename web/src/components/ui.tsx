import type { ReactNode } from 'react';
import { Card, Empty, Skeleton, Tag, Tooltip, Typography } from 'antd';
import { ArrowDownOutlined, ArrowUpOutlined, InfoCircleOutlined } from '@ant-design/icons';
import { money, statusColor } from '../utils/format';
import { useAuth } from '../hooks/useAuth';

const { Text } = Typography;

export function PageHeader({ title, subtitle, extra, icon }: {
  title: string; subtitle?: string; extra?: ReactNode; icon?: ReactNode;
}) {
  return (
    <div className="page-header">
      <div style={{ display: 'flex', gap: 14, alignItems: 'center' }}>
        {icon ? (
          <div style={{
            width: 44, height: 44, borderRadius: 14, display: 'grid', placeItems: 'center',
            background: 'linear-gradient(135deg,#ccfbf1,#99f6e4)', color: '#0f766e', fontSize: 20,
          }}>
            {icon}
          </div>
        ) : null}
        <div>
          <h1 className="page-title">{title}</h1>
          {subtitle ? <div className="page-subtitle">{subtitle}</div> : null}
        </div>
      </div>
      {extra ? <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>{extra}</div> : null}
    </div>
  );
}

export function StatCard({ label, value, icon, color = '#0f766e', hint, trend }: {
  label: string; value: ReactNode; icon: ReactNode; color?: string; hint?: string;
  trend?: { direction: 'up' | 'down'; value: string };
}) {
  return (
    <Card className="kpi-card" styles={{ body: { padding: 18 } }} variant="borderless">
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 12 }}>
        <div>
          <div className="stat-label">{label}</div>
          <div className="stat-value" style={{ marginTop: 6 }}>{value}</div>
          {hint ? <div style={{ fontSize: 12, color: '#94a3b8', marginTop: 4 }}>{hint}</div> : null}
          {trend ? (
            <div style={{ marginTop: 6, fontSize: 12, color: trend.direction === 'up' ? '#16a34a' : '#dc2626' }}>
              {trend.direction === 'up' ? <ArrowUpOutlined /> : <ArrowDownOutlined />} {trend.value}
            </div>
          ) : null}
        </div>
        <div className="kpi-icon" style={{ background: `${color}14`, color }}>{icon}</div>
      </div>
    </Card>
  );
}

export function MoneyText({ value, type = 'neutral' }: { value?: number | null; type?: 'neutral' | 'debt' | 'credit' }) {
  const color = type === 'debt' ? '#b91c1c' : type === 'credit' ? '#15803d' : undefined;
  return <span style={{ color, fontWeight: 600, fontVariantNumeric: 'tabular-nums' }}>{money(value)}</span>;
}

export function StatusTag({ status, labels }: { status: string; labels?: Record<string, string> }) {
  return <Tag color={statusColor(status)} style={{ borderRadius: 999, paddingInline: 10 }}>{labels?.[status] ?? status}</Tag>;
}

export function PermissionGuard({ permission, children, fallback = null }: {
  permission: string | string[]; children: ReactNode; fallback?: ReactNode;
}) {
  const { hasPermission } = useAuth();
  return hasPermission(permission) ? <>{children}</> : <>{fallback}</>;
}

export function LoadingBlock({ rows = 4 }: { rows?: number }) {
  return <Card variant="borderless"><Skeleton active paragraph={{ rows }} /></Card>;
}

export function EmptyBlock({ description = 'Kayıt bulunamadı', action }: { description?: string; action?: ReactNode }) {
  return (
    <div style={{ padding: '36px 12px', textAlign: 'center' }}>
      <Empty description={description} image={Empty.PRESENTED_IMAGE_SIMPLE}>
        {action}
      </Empty>
    </div>
  );
}

export function SectionTitle({ title, hint, extra }: { title: string; hint?: string; extra?: ReactNode }) {
  return (
    <div className="section-card-title" style={{ marginBottom: 12 }}>
      <div>
        <Text strong style={{ fontSize: 15 }}>{title}</Text>
        {hint ? <div style={{ fontSize: 12, color: '#94a3b8' }}>{hint}</div> : null}
      </div>
      {extra}
    </div>
  );
}

export function InfoHint({ text }: { text: string }) {
  return (
    <Tooltip title={text}>
      <InfoCircleOutlined style={{ color: '#94a3b8' }} />
    </Tooltip>
  );
}

export function BalanceTag({ balance }: { balance: number }) {
  if (balance > 0.5) return <Tag color="red" style={{ borderRadius: 999 }}>Borçlu · {money(balance)}</Tag>;
  if (balance < -0.5) return <Tag color="green" style={{ borderRadius: 999 }}>Alacaklı · {money(Math.abs(balance))}</Tag>;
  return <Tag style={{ borderRadius: 999 }}>Bakiye yok</Tag>;
}
