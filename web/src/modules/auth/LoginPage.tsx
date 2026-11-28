import { useState } from 'react';
import { Button, Card, Form, Input, Segmented, Space, Tag, Typography, message } from 'antd';
import {
  ApartmentOutlined, BankOutlined, CheckCircleFilled, LockOutlined, MailOutlined, SafetyCertificateOutlined,
  ThunderboltOutlined, WalletOutlined,
} from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';
import { getErrorMessage } from '../../services/apiClient';

const { Title, Text, Paragraph } = Typography;

const demoAccounts = [
  { label: 'Süper Yönetici', email: 'admin@villasite360.com', password: 'Admin123!', color: 'geekblue' },
  { label: 'Site Yöneticisi', email: 'yonetici@villasite360.com', password: 'Yonetici123!', color: 'teal' },
  { label: 'Muhasebe', email: 'muhasebe@villasite360.com', password: 'Muhasebe123!', color: 'gold' },
  { label: 'Malik (Portal)', email: 'malik@villasite360.com', password: 'Malik123!', color: 'purple' },
];

const features = [
  { icon: <ApartmentOutlined />, title: 'Villa ve sakin yönetimi', text: '251 villa, blok, malik hissesi, kiracı dönemleri ve araç kayıtları tek ekranda.' },
  { icon: <WalletOutlined />, title: 'Cari hesap ve aidat', text: 'Tek cari defter, toplu aidat üretimi, FIFO tahsilat dağıtımı ve ters kayıt ile iptal.' },
  { icon: <BankOutlined />, title: 'Finans ve raporlama', text: 'Kasa, banka, gelir-gider, bütçe karşılaştırma ve borçlu analizleri.' },
  { icon: <SafetyCertificateOutlined />, title: 'Rol, izin ve denetim', text: '7 rol, izin bazlı API yetkilendirmesi, audit log ve oturum güvenliği.' },
];

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [messageApi, contextHolder] = message.useMessage();
  const [form] = Form.useForm();

  const submit = async (values: { email: string; password: string }) => {
    setLoading(true);
    try {
      const user = await login(values.email, values.password);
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
      <div className="auth-brand">
        <div>
          <div className="brand-mark">
            <div className="brand-badge">V360</div>
            <div>
              <div style={{ fontSize: 20 }}>VillaSite360</div>
              <div style={{ fontSize: 10.5, letterSpacing: '0.16em', color: '#5eead4', fontWeight: 600 }}>
                FROM VISION TO DELIVERY
              </div>
            </div>
          </div>

          <div style={{ marginTop: 56, maxWidth: 520 }}>
            <Title level={1} style={{ color: '#f0fdfa', fontWeight: 800, letterSpacing: '-1.4px', marginBottom: 12 }}>
              Site yönetiminin<br />tüm süreçleri tek platformda.
            </Title>
            <Paragraph style={{ color: '#a7f3d0', fontSize: 14.5, lineHeight: 1.7 }}>
              Operasyon, finans ve iletişim süreçlerini birleştiren; malik, kiracı ve yönetim ekipleri için
              rol bazlı, denetlenebilir ve çoklu siteye hazır bir ERP deneyimi.
            </Paragraph>

            <div style={{ marginTop: 34, display: 'flex', gap: 26 }}>
              {[
                { value: '251', label: 'Villa' },
                { value: '8', label: 'Modül' },
                { value: '7', label: 'Rol' },
                { value: '360°', label: 'Görünürlük' },
              ].map((item) => (
                <div key={item.label}>
                  <div style={{ fontSize: 22, fontWeight: 800, color: '#5eead4' }}>{item.value}</div>
                  <div style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.08em', color: '#99f6e4' }}>{item.label}</div>
                </div>
              ))}
            </div>
          </div>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 22, marginTop: 40 }}>
          {features.map((feature) => (
            <div key={feature.title}>
              <div className="feature-row">
                <div className="feature-dot">{feature.icon}</div>
                <div>
                  <div style={{ fontWeight: 650, fontSize: 13, color: '#ecfdf9' }}>{feature.title}</div>
                  <div style={{ fontSize: 12, color: '#99f6e4', lineHeight: 1.55, marginTop: 2 }}>{feature.text}</div>
                </div>
              </div>
            </div>
          ))}
        </div>

        <div style={{ fontSize: 11.5, color: '#5eead4', opacity: 0.8 }}>
          © {new Date().getFullYear()} VillaSite360 · Site Yönetimi ERP / SaaS
        </div>
      </div>

      <div className="auth-form-side">
        <Card className="auth-card" variant="borderless" style={{ boxShadow: '0 30px 60px -35px rgba(15,23,42,0.35)' }}>
          <div style={{ marginBottom: 18 }}>
            <Tag color="teal" style={{ borderRadius: 999, fontWeight: 600 }}>YÖNETİM PANELİ</Tag>
            <Title level={3} style={{ marginTop: 12, marginBottom: 4, letterSpacing: '-0.6px' }}>Oturum açın</Title>
            <Text type="secondary">Devam etmek için kurumsal hesabınızı kullanın.</Text>
          </div>

          <Segmented
            block
            options={['Giriş', 'Demo']}
            style={{ marginBottom: 18 }}
            onChange={(value) => {
              if (value === 'Demo') {
                form.setFieldsValue({ email: demoAccounts[0].email, password: demoAccounts[0].password });
              }
            }}
          />

          <Form form={form} layout="vertical" onFinish={submit} initialValues={{ email: '', password: '' }} requiredMark={false}>
            <Form.Item
              name="email"
              label="E-posta / Kullanıcı adı"
              rules={[{ required: true, message: 'E-posta adresinizi girin.' }]}
            >
              <Input size="large" prefix={<MailOutlined style={{ color: '#94a3b8' }} />} placeholder="ornek@villasite360.com" autoComplete="username" />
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

          <div style={{ marginTop: 22, padding: 12, borderRadius: 12, background: '#f6fbfa', border: '1px solid #e2f2ef' }}>
            <Space align="start">
              <CheckCircleFilled style={{ color: '#0f766e', marginTop: 3 }} />
              <div style={{ fontSize: 12, color: '#47615e', lineHeight: 1.6 }}>
                Demo ortamıdır. Örnek veriler ilk çalıştırmada otomatik oluşturulur; tüm finansal işlemler
                ters kayıt mantığıyla geri alınabilir.
              </div>
            </Space>
          </div>
        </Card>
      </div>
    </div>
  );
}
