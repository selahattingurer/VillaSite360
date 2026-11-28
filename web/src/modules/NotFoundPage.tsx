import { Button, Result } from 'antd';
import { useNavigate } from 'react-router-dom';

export default function NotFoundPage() {
  const navigate = useNavigate();
  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', background: '#f3f6f5' }}>
      <Result
        status="404"
        title="Sayfa bulunamadı"
        subTitle="Aradığınız sayfa taşınmış veya kaldırılmış olabilir."
        extra={<Button type="primary" onClick={() => navigate('/')}>Ana sayfaya dön</Button>}
      />
    </div>
  );
}
