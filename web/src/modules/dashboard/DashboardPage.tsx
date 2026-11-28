import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Button, Card, Col, Progress, Row, Space, Table, Tag, Tooltip, Typography } from 'antd';
import {
  AlertOutlined, ArrowRightOutlined, BankOutlined, CarryOutOutlined, CloudOutlined, EnvironmentOutlined, CheckCircleOutlined,
  DollarOutlined, HomeOutlined, PlusOutlined, ReadOutlined, ReloadOutlined, TeamOutlined, ToolOutlined, WalletOutlined,
} from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import { Area, AreaChart, CartesianGrid, Cell, Legend, Pie, PieChart, ResponsiveContainer, Tooltip as ChartTooltip, XAxis, YAxis } from 'recharts';
import { dashboardApi, integrationsApi } from '../../services/api';
import { useAuth } from '../../hooks/useAuth';
import { PageHeader, SectionTitle, StatCard, StatusTag } from '../../components/ui';
import { compactMoney, date, fromNow, money, monthLabel, number, ticketPriorityLabels, ticketStatusLabels } from '../../utils/format';
import dayjs from 'dayjs';

const { Text } = Typography;

const PIE_COLORS = ['#0f766e', '#14b8a6', '#2dd4bf', '#5eead4', '#99f6e4', '#0ea5e9', '#6366f1', '#f59e0b'];

export default function DashboardPage() {
  const navigate = useNavigate();
  const { hasPermission, user } = useAuth();
  const { data, isLoading, refetch, isFetching } = useQuery({
    queryKey: ['dashboard-summary'],
    queryFn: () => dashboardApi.summary(),
  });
  const [pulseForce, setPulseForce] = useState(0);
  const { data: pulse, isLoading: pulseLoading, isFetching: pulseFetching, isError: pulseError } = useQuery({
    queryKey: ['dashboard-pulse', pulseForce],
    queryFn: () => integrationsApi.pulse(pulseForce > 0),
    staleTime: 10 * 60 * 1000,
  });

  const kpi = data?.kpi;

  return (
    <div>
      <PageHeader
        icon={<HomeOutlined />}
        title={`Merhaba, ${user?.fullName?.split(' ')[0] ?? 'yönetici'}`}
        subtitle={`${user?.siteName} · ${dayjs().format('DD MMMM YYYY, dddd')}`}
        extra={
          <Space>
            <Button icon={<EnvironmentOutlined />} onClick={() => navigate('/site-map')}>Site Planı</Button>
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {hasPermission('collections.write') && (
              <Button type="primary" icon={<PlusOutlined />} onClick={() => navigate('/collections?new=1')}>
                Tahsilat Al
              </Button>
            )}
          </Space>
        }
      />

      <div className="stat-grid">
        <StatCard
          label="Toplam Alacak"
          value={money(kpi?.totalReceivable)}
          icon={<DollarOutlined />}
          color="#dc2626"
          hint={`${number(kpi?.overdueDues)} vadesi geçmiş borç`}
        />
        <StatCard
          label="Bu Ay Tahsilat"
          value={money(kpi?.collectedThisMonth)}
          icon={<CarryOutOutlined />}
          color="#0f766e"
          hint={`Yıl toplamı: ${money(kpi?.collectedThisYear)}`}
        />
        <StatCard
          label="Tahsilat Oranı"
          value={`${kpi?.collectionRate ?? 0}%`}
          icon={<CheckCircleOutlined />}
          color="#16a34a"
          hint={kpi ? `${number(kpi.occupiedVillas)}/${number(kpi.totalVillas)} villa dolu` : undefined}
        />
        <StatCard
          label="Açık Talep"
          value={number(kpi?.openTickets)}
          icon={<ToolOutlined />}
          color="#f59e0b"
          hint={`${number(kpi?.upcomingMaintenanceCount)} yaklaşan bakım`}
        />
      </div>

      <div className="stat-grid" style={{ marginTop: 16 }}>
        <StatCard label="Kasa" value={money(kpi?.cashBalance)} icon={<WalletOutlined />} color="#0891b2" />
        <StatCard label="Banka" value={money(kpi?.bankBalance)} icon={<BankOutlined />} color="#6366f1" />
        <StatCard label="Bu Ay Gelir / Gider" value={money((kpi?.monthIncome ?? 0) - (kpi?.monthExpense ?? 0))}
          icon={<DollarOutlined />} color="#0d9488"
          hint={`${money(kpi?.monthIncome)} gelir · ${money(kpi?.monthExpense)} gider`} />
        <StatCard label="Sakinler" value={`${number(kpi?.totalOwners)} / ${number(kpi?.totalTenants)}`}
          icon={<TeamOutlined />} color="#8b5cf6" hint="Malik / Kiracı" />
      </div>

      <div className="section-card-title" style={{ marginTop: 20, marginBottom: 10 }}>
        <div>
          <Text strong style={{ fontSize: 15 }}>Günün Nabzı</Text>
          <div style={{ fontSize: 12, color: '#94a3b8' }}>
            TCMB döviz kurları · Open-Meteo hava durumu · güncel haberler
            {pulse?.generatedAt ? ` · ${dayjs(pulse.generatedAt).format('HH:mm')}` : ''}
          </div>
        </div>
        <Button size="small" icon={<ReloadOutlined spin={pulseFetching} />} onClick={() => setPulseForce((value) => value + 1)}>
          Yenile
        </Button>
      </div>

      <Row gutter={[16, 16]}>
        <Col xs={24} xl={6}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }} loading={pulseLoading}
            title={<Space size={6}><DollarOutlined style={{ color: '#0f766e' }} /><span style={{ fontSize: 14 }}>Döviz Kurları</span></Space>}
            extra={pulse ? (
              <Tag color={pulse.currency.isLive ? 'green' : 'orange'} style={{ borderRadius: 999, marginInlineEnd: 0 }}>
                {pulse.currency.isLive ? 'TCMB' : 'Örnek'}
              </Tag>
            ) : null}>
            {!pulse ? (
              <div className="muted" style={{ fontSize: 13 }}>{pulseError ? 'Döviz verisi alınamadı.' : 'Yükleniyor...'}</div>
            ) : (
              <>
                <div className="pulse-sub">
                  {pulse.currency.source} · {pulse.currency.date ? date(pulse.currency.date) : '-'}
                </div>
                <div className="currency-list">
                  {pulse.currency.rates.map((rate) => (
                    <div className="currency-row" key={rate.code}>
                      <div className="currency-code"><b>{rate.code}</b><span>{rate.name}</span></div>
                      <div><span>Alış</span><b>{number(rate.buy, 4)}</b></div>
                      <div><span>Satış</span><b>{number(rate.sell, 4)}</b></div>
                    </div>
                  ))}
                </div>
              </>
            )}
          </Card>
        </Col>

        <Col xs={24} xl={9}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }} loading={pulseLoading}
            title={<Space size={6}><CloudOutlined style={{ color: '#0ea5e9' }} /><span style={{ fontSize: 14 }}>Hava Durumu</span></Space>}
            extra={pulse ? (
              <Tag color={pulse.weather.isLive ? 'green' : 'orange'} style={{ borderRadius: 999, marginInlineEnd: 0 }}>
                {pulse.weather.isLive ? 'Canlı' : 'Örnek'}
              </Tag>
            ) : null}>
            {!pulse ? (
              <div className="muted" style={{ fontSize: 13 }}>{pulseError ? 'Hava durumu alınamadı.' : 'Yükleniyor...'}</div>
            ) : (
              <>
                <div className="weather-now">
                  <div className="weather-main">{pulse.weather.icon}<span>{Math.round(pulse.weather.temperature)}°</span></div>
                  <div style={{ minWidth: 0 }}>
                    <div style={{ fontWeight: 700 }}>{pulse.weather.condition}</div>
                    <div className="pulse-sub">
                      {pulse.weather.city}{pulse.weather.district ? ` · ${pulse.weather.district}` : ''}
                    </div>
                    <div style={{ fontSize: 11.5, color: '#94a3b8' }}>
                      Hissedilen {Math.round(pulse.weather.apparentTemperature)}° · Nem %{pulse.weather.humidity} · Rüzgar {Math.round(pulse.weather.windSpeed)} km/s
                    </div>
                  </div>
                </div>
                <div className="weather-days">
                  {pulse.weather.daily.map((day) => (
                    <div className="weather-day" key={day.date} title={`${day.condition} · ${day.min}° / ${day.max}°`}>
                      <span>{day.dayLabel}</span>
                      <span className="weather-icon">{day.icon}</span>
                      <b>{Math.round(day.max)}°</b>
                      <small>{Math.round(day.min)}°</small>
                    </div>
                  ))}
                </div>
              </>
            )}
          </Card>
        </Col>

        <Col xs={24} xl={9}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }} loading={pulseLoading}
            title={<Space size={6}><ReadOutlined style={{ color: '#f59e0b' }} /><span style={{ fontSize: 14 }}>Güncel Haberler</span></Space>}
            extra={pulse ? (
              <Tag color={pulse.news.isLive ? 'green' : 'orange'} style={{ borderRadius: 999, marginInlineEnd: 0 }}>
                {pulse.news.isLive ? 'Canlı' : 'Örnek'}
              </Tag>
            ) : null}>
            {!pulse ? (
              <div className="muted" style={{ fontSize: 13 }}>{pulseError ? 'Haberler alınamadı.' : 'Yükleniyor...'}</div>
            ) : (
              <div className="news-list">
                {pulse.news.items.slice(0, 6).map((item, index) => (
                  <a className="news-item" key={`${item.link}-${index}`} href={item.link} target="_blank" rel="noreferrer">
                    <div className="news-title">{item.title}</div>
                    <div className="news-meta">
                      {item.source}{item.publishedAt ? ` · ${fromNow(item.publishedAt)}` : ''}
                    </div>
                  </a>
                ))}
              </div>
            )}
          </Card>
        </Col>
      </Row>

      <Row gutter={[16, 16]} style={{ marginTop: 16 }}>
        <Col xs={24} xl={15}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }} loading={isLoading}>
            <SectionTitle title="Son 6 Ay Finansal Akış" hint="Aidat tahsilatları, diğer gelirler ve giderler" />
            <ResponsiveContainer width="100%" height={300}>
              <AreaChart data={data?.monthly ?? []} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
                <defs>
                  <linearGradient id="colGrad" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="0%" stopColor="#0f766e" stopOpacity={0.35} />
                    <stop offset="100%" stopColor="#0f766e" stopOpacity={0.02} />
                  </linearGradient>
                  <linearGradient id="expGrad" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="0%" stopColor="#f59e0b" stopOpacity={0.25} />
                    <stop offset="100%" stopColor="#f59e0b" stopOpacity={0.02} />
                  </linearGradient>
                </defs>
                <CartesianGrid strokeDasharray="3 3" stroke="#eef2f1" vertical={false} />
                <XAxis dataKey="period" tickFormatter={(v) => monthLabel(v)} tick={{ fontSize: 11, fill: '#64748b' }} axisLine={false} tickLine={false} />
                <YAxis tickFormatter={(v) => compactMoney(Number(v))} tick={{ fontSize: 11, fill: '#64748b' }} axisLine={false} tickLine={false} width={70} />
                <ChartTooltip
                  formatter={(value: unknown, name: unknown) => [money(Number(value)), String(name)]}
                  labelFormatter={(label) => monthLabel(String(label))}
                  contentStyle={{ borderRadius: 12, border: '1px solid #e2e8f0', fontSize: 12 }}
                />
                <Legend iconType="circle" wrapperStyle={{ fontSize: 12 }} />
                <Area type="monotone" dataKey="collection" name="Tahsilat" stroke="#0f766e" strokeWidth={2.5} fill="url(#colGrad)" />
                <Area type="monotone" dataKey="income" name="Diğer Gelir" stroke="#14b8a6" strokeWidth={1.8} fillOpacity={0} />
                <Area type="monotone" dataKey="expense" name="Gider" stroke="#f59e0b" strokeWidth={1.8} fill="url(#expGrad)" />
              </AreaChart>
            </ResponsiveContainer>
          </Card>
        </Col>

        <Col xs={24} xl={9}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }} loading={isLoading}>
            <SectionTitle title="Gider Dağılımı" hint="Bu yıl, kategori bazında" />
            {(data?.expenseBreakdown?.length ?? 0) === 0 ? (
              <div style={{ height: 300, display: 'grid', placeItems: 'center', color: '#94a3b8' }}>Veri yok</div>
            ) : (
              <ResponsiveContainer width="100%" height={300}>
                <PieChart>
                  <Pie
                    data={data?.expenseBreakdown ?? []}
                    dataKey="amount"
                    nameKey="name"
                    innerRadius={62}
                    outerRadius={96}
                    paddingAngle={3}
                    strokeWidth={0}
                  >
                    {(data?.expenseBreakdown ?? []).map((entry, index) => (
                      <Cell key={entry.name} fill={PIE_COLORS[index % PIE_COLORS.length]} />
                    ))}
                  </Pie>
                  <ChartTooltip formatter={(value: unknown) => money(Number(value))} contentStyle={{ borderRadius: 12, fontSize: 12 }} />
                  <Legend iconType="circle" wrapperStyle={{ fontSize: 11 }} />
                </PieChart>
              </ResponsiveContainer>
            )}
          </Card>
        </Col>
      </Row>

      <Row gutter={[16, 16]} style={{ marginTop: 16 }}>
        <Col xs={24} xl={9}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }} loading={isLoading}>
            <SectionTitle title="En Yüksek Borçlu Villalar" hint="Cari bakiye bazında"
              extra={<Button type="link" size="small" onClick={() => navigate('/reports')}>Tümü <ArrowRightOutlined /></Button>} />
            <Space direction="vertical" size={12} style={{ width: '100%' }}>
              {(data?.topDebtors ?? []).map((item) => (
                <div key={item.villaId} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 12 }}>
                  <Space>
                    <div style={{ width: 34, height: 34, borderRadius: 10, background: '#fef2f2', color: '#dc2626', display: 'grid', placeItems: 'center', fontWeight: 700, fontSize: 12 }}>
                      {item.villaNo}
                    </div>
                    <div>
                      <div style={{ fontSize: 13, fontWeight: 600 }}>{item.ownerName ?? 'Malik bilgisi yok'}</div>
                      <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{item.blockName} · {item.overdueCount} gecikmiş borç</div>
                    </div>
                  </Space>
                  <div style={{ textAlign: 'right' }}>
                    <div style={{ fontWeight: 700, color: '#b91c1c' }}>{money(item.balance)}</div>
                    <Tooltip title="Villa kartını aç">
                      <Button type="link" size="small" style={{ padding: 0, height: 18, fontSize: 11 }} onClick={() => navigate(`/villas/${item.villaId}`)}>
                        Detay
                      </Button>
                    </Tooltip>
                  </div>
                </div>
              ))}
              {(data?.topDebtors?.length ?? 0) === 0 && <Text type="secondary">Borçlu villa bulunmuyor.</Text>}
            </Space>
          </Card>
        </Col>

        <Col xs={24} xl={15}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }} loading={isLoading}>
            <SectionTitle title="Son Tahsilatlar" hint="En yeni 6 kayıt"
              extra={<Button type="link" size="small" onClick={() => navigate('/collections')}>Tümü <ArrowRightOutlined /></Button>} />
            <Table
              size="small"
              pagination={false}
              rowKey="collectionId"
              dataSource={data?.recentCollections ?? []}
              columns={[
                { title: 'Makbuz', dataIndex: 'receiptNo', render: (v) => <Text code style={{ fontSize: 11 }}>{v}</Text> },
                { title: 'Villa', dataIndex: 'villaNo', width: 80 },
                { title: 'Tarih', dataIndex: 'date', render: (v) => date(v), width: 100 },
                { title: 'Tutar', dataIndex: 'amount', align: 'right', render: (v) => <b>{money(v)}</b> },
                { title: 'Durum', dataIndex: 'status', width: 90, render: (v: string) => <Tag color={v === 'Aktif' ? 'green' : 'red'} style={{ borderRadius: 999 }}>{v}</Tag> },
              ]}
            />
          </Card>
        </Col>
      </Row>

      <Row gutter={[16, 16]} style={{ marginTop: 16 }}>
        <Col xs={24} xl={12}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }} loading={isLoading}>
            <SectionTitle title="Son Talepler" hint="Operasyon takibi"
              extra={<Button type="link" size="small" onClick={() => navigate('/tickets')}>Tümü <ArrowRightOutlined /></Button>} />
            <Space direction="vertical" size={10} style={{ width: '100%' }}>
              {(data?.recentTickets ?? []).map((ticket) => (
                <div key={ticket.ticketId} style={{ display: 'flex', justifyContent: 'space-between', gap: 10, alignItems: 'center', padding: '8px 0', borderBottom: '1px solid #f1f5f4' }}>
                  <Space>
                    <div style={{ width: 8, height: 8, borderRadius: 999, background: ticket.priority === 'Urgent' ? '#dc2626' : ticket.priority === 'High' ? '#f59e0b' : '#0f766e' }} />
                    <div>
                      <div style={{ fontSize: 13, fontWeight: 600 }}>{ticket.title}</div>
                      <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{ticket.ticketNo} · {ticket.villaNo ?? 'Ortak alan'} · {ticketPriorityLabels[ticket.priority] ?? ticket.priority}</div>
                    </div>
                  </Space>
                  <StatusTag status={ticket.status} labels={ticketStatusLabels} />
                </div>
              ))}
            </Space>
          </Card>
        </Col>

        <Col xs={24} xl={12}>
          <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 18 } }} loading={isLoading}>
            <SectionTitle title="Site Sağlık Göstergeleri" hint="Doluluk ve operasyon özeti" />
            <Row gutter={[16, 20]}>
              <Col span={12}>
                <div style={{ fontSize: 12, color: '#64748b', marginBottom: 6 }}>Doluluk oranı</div>
                <Progress percent={kpi ? Math.round((kpi.occupiedVillas / Math.max(1, kpi.totalVillas)) * 100) : 0} strokeColor="#0f766e" />
              </Col>
              <Col span={12}>
                <div style={{ fontSize: 12, color: '#64748b', marginBottom: 6 }}>Tahsilat oranı</div>
                <Progress percent={kpi?.collectionRate ?? 0} strokeColor="#14b8a6" status="active" />
              </Col>
              <Col span={12}>
                <div style={{ fontSize: 12, color: '#64748b', marginBottom: 6 }}>Aidat borçlusu</div>
                <div style={{ fontSize: 22, fontWeight: 700, color: '#b91c1c' }}>{number(kpi?.overdueDues)} <span style={{ fontSize: 12, color: '#94a3b8', fontWeight: 500 }}>villa</span></div>
              </Col>
              <Col span={12}>
                <div style={{ fontSize: 12, color: '#64748b', marginBottom: 6 }}>Yaklaşan bakım</div>
                <div style={{ fontSize: 22, fontWeight: 700, color: '#0f766e' }}>{number(kpi?.upcomingMaintenanceCount)} <span style={{ fontSize: 12, color: '#94a3b8', fontWeight: 500 }}>plan</span></div>
              </Col>
              <Col span={24}>
                <div style={{ padding: 12, borderRadius: 12, background: '#f8fbfa', border: '1px solid #e8f1ef' }}>
                  <Space>
                    <AlertOutlined style={{ color: '#f59e0b' }} />
                    <Text style={{ fontSize: 12.5 }}>
                      Vadesi geçen {number(kpi?.overdueDues)} borç için gecikme faizi uygulanabilir.
                    </Text>
                    {hasPermission('dues.write') && (
                      <Button size="small" type="link" onClick={() => navigate('/dues?tab=dues')}>Borçlara git</Button>
                    )}
                  </Space>
                </div>
              </Col>
            </Row>
          </Card>
        </Col>
      </Row>
    </div>
  );
}
