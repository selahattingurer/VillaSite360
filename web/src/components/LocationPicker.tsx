import { useEffect, useState } from 'react';
import { Alert, Modal, Space, Typography } from 'antd';
import { MapContainer, Marker, TileLayer, useMap, useMapEvents } from 'react-leaflet';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';

const { Text } = Typography;

interface Props {
  open: boolean;
  initialLat?: number | null;
  initialLng?: number | null;
  onClose: () => void;
  onApply: (lat: number, lng: number) => void;
}

const pinIcon = L.divIcon({
  className: 'map-picker-marker',
  html: '<span class="map-picker-pin"></span>',
  iconSize: [28, 28],
  iconAnchor: [14, 28],
});

function ClickHandler({ onPick }: { onPick: (lat: number, lng: number) => void }) {
  useMapEvents({
    click(event) {
      onPick(event.latlng.lat, event.latlng.lng);
    },
  });
  return null;
}

function Recenter({ lat, lng }: { lat: number; lng: number }) {
  const map = useMap();
  useEffect(() => {
    map.setView([lat, lng], Math.max(map.getZoom(), 12), { animate: true });
  }, [lat, lng, map]);
  return null;
}

export default function LocationPicker({ open, initialLat, initialLng, onClose, onApply }: Props) {
  const hasInitial = typeof initialLat === 'number' && typeof initialLng === 'number'
    && Math.abs(initialLat) <= 90 && Math.abs(initialLng) <= 180;
  const [marker, setMarker] = useState<{ lat: number; lng: number } | null>(
    hasInitial ? { lat: initialLat!, lng: initialLng! } : null,
  );

  useEffect(() => {
    if (!open) return;
    setMarker(hasInitial ? { lat: initialLat!, lng: initialLng! } : null);
  }, [open, initialLat, initialLng, hasInitial]);

  const center: [number, number] = marker ? [marker.lat, marker.lng] : [39.0, 35.0];

  return (
    <Modal
      open={open}
      title="Haritadan Konum Seç"
      onCancel={onClose}
      width={860}
      destroyOnHidden
      okText="Bu Konumu Kullan"
      cancelText="Vazgeç"
      okButtonProps={{ disabled: !marker }}
      onOk={() => marker && onApply(marker.lat, marker.lng)}
    >
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 12 }}
        message="Haritaya tıklayarak site konumunu seçin"
        description="Seçilen noktanın enlem/boylamı site ayarlarına yazılır ve hava durumu bu konuma göre alınır."
      />
      <div style={{ height: 440, borderRadius: 12, overflow: 'hidden', border: '1px solid #e2ece9' }}>
        <MapContainer center={center} zoom={marker ? 14 : 6} style={{ height: '100%', width: '100%' }}>
          <TileLayer
            attribution='&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a>'
            url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
          />
          <ClickHandler onPick={(lat, lng) => setMarker({ lat, lng })} />
          {marker && (
            <>
              <Marker position={[marker.lat, marker.lng]} icon={pinIcon} />
              <Recenter lat={marker.lat} lng={marker.lng} />
            </>
          )}
        </MapContainer>
      </div>
      <Space style={{ marginTop: 12 }} wrap>
        <Text strong>Seçilen konum:</Text>
        {marker ? (
          <Text code>{marker.lat.toFixed(6)}, {marker.lng.toFixed(6)}</Text>
        ) : (
          <Text type="secondary">Henüz nokta seçilmedi</Text>
        )}
      </Space>
    </Modal>
  );
}
