import { useState } from 'react';
import { Button, Card, Form, Input, Select, Space, Tag, Typography, message } from 'antd';
import {
  ApartmentOutlined, BankOutlined, CheckCircleFilled, LockOutlined, MailOutlined, SafetyCertificateOutlined,
  ThunderboltOutlined, WalletOutlined,
} from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';
import { getErrorMessage } from '../../services/apiClient';
import { useBranding } from '../../app/ThemeProvider';

const { Title, Text, Paragraph } = Typography;

interface DemoAccount {
  label: string;
  email: string;
  password: string;
}

const demoBySite: Record<string, DemoAccount[]> = {
  VS360: [
    { label: 'Süper Yönetici', email: 'admin@villasite360.com', password: 'Admin123!' },
    { label: 'Site Yöneticisi', email: 'yonetici@villasite360.com', password: 'Yonetici123!' },
    { label: 'Muhasebe', email: 'muhasebe@villasite360.com', password: 'Muhasebe123!' },
    { label: 'Malik (Portal)', email: 'malik@villasite360.com', password: 'Malik123!' },
  ],
  MARMARA: [
    { label: 'Marmara Yöneticisi', email: 'marmara@villasite360.com', password: 'Marmara123!' },
  ],
};

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const { branding, sites, siteCode, setSite } = useBranding();
  const [loading, setLoading] = useState(false);
  const [messageApi, contextHolder] = message.useMessage();
  const [form] = Form.useForm();

  const site = branding;
  const primary = site?.primaryColor ?? '#0f766e';
  const accent = site?.accentColor ?? '#14b8a6';
  const hero = site?.heroUrl ?? '/login-hero.svg';
  const demoAccounts = demoBySite[site?.code ?? siteCode ?? 'VS360'] ?? [];
  const siteName = site?.name ?? 'VillaSite360';
  const initials = siteName.split(' ').map((part) => part[0]).slice(0, 2).join('');

  const submit = async (values: { email: string; password: string }) => {
    setLoading(true);
    try {
      const user = await login(values.email, values.password, site?.code ?? siteCode);
      messageApi.success(`Hoş geldiniz, ${user.fullName}`);
      navigate(user.villaId ? '/portal' : '/dashboard', { replace: true });
    } catch (error) {
      messageApi.error(getErrorMessage(error));
    } finally {
      setLoading(false);
    }
  };

  const fillDemo = (email: string, password: string) => {
    form.setFieldsValue({ email, password });
    void submit({ email, password });
  };

  return (
    <div className="auth-shell">
      {contextHolder}
      <div
        className="auth-brand"
        style={{
          backgroundImage: `linear-gradient(135deg, ${primary}f2 0%, ${primary}d9 45%, ${accent}b3 100%), url(${hero})`,
          backgroundSize: 'cover',
          backgroundPosition: 'center',
        }}
      >
        <div>
          <div className="brand-mark">
            {site?.logoUrl ? (
              <img src={site.logoUrl} alt={`${siteName} logo`} className="login-logo" />
            ) : (
              <div className="brand-badge" style={{ background: `linear-gradient(135deg, ${accent}, ${primary})`, color: '#fff' }}>
                {initials || 'V360'}
              </div>
            )}
            <div>
              <div style={{ fontSize: 20 }}>{siteName}</div>
              <div style={{ fontSize: 10.5, letterSpacing: '0.16em', color: '#e0f2fe', fontWeight: 600 }}>
                {(site?.tagline ?? 'From Vision to Delivery').toUpperCase()}
              </div>
            </div>
          </div>

          <div style={{ marginTop: 56, maxWidth: 540 }}>
            <Title level={1} style={{ color: '#f8fafc', fontWeight: 800, letterSpacing: '-1.4px', marginBottom: 12 }}>
              {site?.loginTitle ?? 'Site yönetiminin tüm süreçleri tek platformda.'}
            </Title>
            <Paragraph style={{ color: 'rgba(240,253,250,0.9)', fontSize: 14.5, lineHeight: 1.7 }}>
              {site?.loginSubtitle ??
                'Operasyon, finans ve iletişim süreçlerini birleştiren; malik, kiracı ve yönetim ekipleri için rol bazlı, denetlenebilir ve çoklu siteye hazır bir ERP deneyimi.'}
            </Paragraph>

            <div style={{ marginTop: 34, display: 'flex', gap: 26, flexWrap: 'wrap' }}>
              {[
                { value: String(site?.villaCount ?? 251), label: 'Villa' },
                { value: String(site?.blockCount ?? 3), label: 'Blok' },
                { value: '7/24', label: 'Erişim' },
                { value: '360°', label: 'Görünürlük' },
              ].map((item) => (
                <div key={item.label}>
                  <div style={{ fontSize: 22, fontWeight: 800, color: '#f0fdfa' }}>{item.value}</div>
                  <div style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.08em', color: '#e0f2fe' }}>{item.label}</div>
                </div>
              ))}
            </div>
          </div>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 22, marginTop: 40 }}>
          {[
            { icon: <ApartmentOutlined />, title: 'Villa ve sakin yönetimi', text: 'Villa, blok, malik hissesi, kiracı dönemleri ve araç kayıtları tek ekranda.' },
            { icon: <WalletOutlined />, title: 'Cari hesap ve aidat', text: 'Tek cari defter, toplu aidat üretimi, FIFO tahsilat ve ters kayıt.' },
            { icon: <BankOutlined />, title: 'Finans ve raporlama', text: 'Kasa, banka, gelir-gider, bütçe ve borçlu analizleri.' },
            { icon: <SafetyCertificateOutlined />, title: 'Rol, izin ve denetim', text: 'İzin bazlı API yetkilendirmesi, audit log ve oturum güvenliği.' },
          ].map((feature) => (
            <div key={feature.title}>
              <div className="feature-row">
                <div className="feature-dot">{feature.icon}</div>
                <div>
                  <div style={{ fontWeight: 650, fontSize: 13, color: '#f8fafc' }}>{feature.title}</div>
                  <div style={{ fontSize: 12, color: 'rgba(240,253,250,0.85)', lineHeight: 1.55, marginTop: 2 }}>{feature.text}</div>
                </div>
              </div>
            </div>
          ))}
        </div>

        <div style={{ fontSize: 11.5, color: 'rgba(240,253,250,0.8)', display: 'flex', gap: 16, flexWrap: 'wrap' }}>
          <span>© {new Date().getFullYear()} {siteName}</span>
          {site?.supportPhone && <span>· {site.supportPhone}</span>}
          {site?.supportEmail && <span>· {site.supportEmail}</span>}
          <span>· Site Yönetimi ERP / SaaS</span>
        </div>
      </div>

      <div className="auth-form-side">
        <Card className="auth-card" variant="borderless" style={{ boxShadow: '0 30px 60px -35px rgba(15,23,42,0.35)' }}>
          {sites.length > 1 && (
            <div style={{ marginBottom: 16 }}>
              <div className="tiny-label" style={{ marginBottom: 6 }}>SİTE</div>
              <Select
                value={site?.code ?? siteCode}
                onChange={(value) => { setSite(value); form.resetFields(); }}
                style={{ width: '100%' }}
                size="large"
                options={sites.map((item) => ({
                  value: item.code,
                  label: item.name,
                }))}
              />
            </div>
          )}

          <div style={{ marginBottom: 18 }}>
            <Tag color="teal" style={{ borderRadius: 999, fontWeight: 600 }}>
              {siteName.toLocaleUpperCase('tr')}
            </Tag>
            <Title level={3} style={{ marginTop: 12, marginBottom: 4, letterSpacing: '-0.6px' }}>Oturum açın</Title>
            <Text type="secondary">
              {site?.welcomeText ?? 'Devam etmek için kurumsal hesabınızı kullanın.'}
            </Text>
          </div>

          <Form form={form} layout="vertical" onFinish={submit} initialValues={{ email: '', password: '' }} requiredMark={false}>
            <Form.Item
              name="email"
              label="E-posta / Kullanıcı adı"
              rules={[{ required: true, message: 'E-posta adresinizi girin.' }]}
            >
              <Input size="large" prefix={<MailOutlined style={{ color: '#94a3b8' }} />} placeholder="ornek@site.com" autoComplete="username" />
            </Form.Item>
            <Form.Item
              name="password"
              label="Parola"
              rules={[{ required: true, message: 'Parolanızı girin.' }]}
            >
              <Input.Password size="large" prefix={<LockOutlined style={{ color: '#94a3b8' }} />} placeholder="••••••••" autoComplete="current-password" />
            </Form.Item>

            <Button type="primary" htmlType="submit" size="large" block loading={loading} icon={<ThunderboltOutlined />} style={{ height: 44 }}>
              Giriş Yap
            </Button>
          </Form>

          {demoAccounts.length > 0 && (
            <div style={{ marginTop: 22 }}>
              <div className="tiny-label" style={{ marginBottom: 8 }}>Hızlı demo girişi</div>
              <Space wrap size={[8, 8]}>
                {demoAccounts.map((account) => (
                  <Button
                    key={account.email}
                    size="small"
                    onClick={() => fillDemo(account.email, account.password)}
                    style={{ borderRadius: 999, fontSize: 12 }}
                  >
                    {account.label}
                  </Button>
                ))}
              </Space>
            </div>
          )}

          <div style={{ marginTop: 22, padding: 12, borderRadius: 12, background: '#f6fbfa', border: '1px solid #e2f2ef' }}>
            <Space align="start">
              <CheckCircleFilled style={{ color: primary, marginTop: 3 }} />
              <div style={{ fontSize: 12, color: '#47615e', lineHeight: 1.6 }}>
                {site?.address ? <>{site.address}<br /></> : null}
                Demo ortamıdır; örnek veriler ilk çalıştırmada otomatik oluşturulur.
                {site?.supportEmail ? <> Destek: <b>{site.supportEmail}</b></> : null}
              </div>
            </Space>
          </div>

          {site?.websiteUrl && (
            <div style={{ marginTop: 12, fontSize: 11.5, textAlign: 'center', color: '#94a3b8' }}>
              {site.websiteUrl.replace(/^https?:\/\//, '')}
            </div>
          )}
        </Card>
      </div>
    </div>
  );
}
