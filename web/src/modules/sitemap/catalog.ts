export interface PaletteItem {
  type: string;
  label: string;
  emoji: string;
  color: string;
  width: number;
  height: number;
  group: string;
}

export const PALETTE: PaletteItem[] = [
  { type: 'Pool', label: 'Havuz', emoji: '💧', color: '#0ea5e9', width: 190, height: 100, group: 'Spor & Rekreasyon' },
  { type: 'Football', label: 'Futbol Sahası', emoji: '⚽', color: '#16a34a', width: 260, height: 150, group: 'Spor & Rekreasyon' },
  { type: 'Basketball', label: 'Basketbol Sahası', emoji: '🏀', color: '#ea580c', width: 180, height: 120, group: 'Spor & Rekreasyon' },
  { type: 'Tennis', label: 'Tenis Kortu', emoji: '🎾', color: '#ca8a04', width: 200, height: 110, group: 'Spor & Rekreasyon' },
  { type: 'Volleyball', label: 'Voleybol Sahası', emoji: '🏐', color: '#0891b2', width: 170, height: 110, group: 'Spor & Rekreasyon' },
  { type: 'Sports', label: 'Spor Alanı', emoji: '🏃', color: '#14b8a6', width: 170, height: 90, group: 'Spor & Rekreasyon' },
  { type: 'Playground', label: 'Çocuk Parkı', emoji: '🎠', color: '#22c55e', width: 160, height: 90, group: 'Spor & Rekreasyon' },
  { type: 'WalkingTrack', label: 'Yürüyüş Parkuru', emoji: '🚶', color: '#65a30d', width: 240, height: 60, group: 'Spor & Rekreasyon' },
  { type: 'Clubhouse', label: 'Sosyal Tesis', emoji: '🏛️', color: '#8b5cf6', width: 180, height: 90, group: 'Sosyal & Ticari' },
  { type: 'Market', label: 'Market', emoji: '🛒', color: '#f59e0b', width: 150, height: 80, group: 'Sosyal & Ticari' },
  { type: 'Cafe', label: 'Kafe / Restoran', emoji: '☕', color: '#d97706', width: 150, height: 80, group: 'Sosyal & Ticari' },
  { type: 'Bbq', label: 'Barbekü Alanı', emoji: '🔥', color: '#dc2626', width: 130, height: 75, group: 'Sosyal & Ticari' },
  { type: 'Amphitheater', label: 'Amfi Tiyatro', emoji: '🎭', color: '#a855f7', width: 200, height: 120, group: 'Sosyal & Ticari' },
  { type: 'Pond', label: 'Süs Havuzu', emoji: '🪷', color: '#38bdf8', width: 120, height: 80, group: 'Sosyal & Ticari' },
  { type: 'Parking', label: 'Otopark', emoji: '🅿️', color: '#64748b', width: 190, height: 100, group: 'Ulaşım & Güvenlik' },
  { type: 'Security', label: 'Güvenlik Kulübesi', emoji: '🛡️', color: '#ef4444', width: 160, height: 75, group: 'Ulaşım & Güvenlik' },
  { type: 'Bicycle', label: 'Bisiklet Parkı', emoji: '🚲', color: '#0d9488', width: 120, height: 60, group: 'Ulaşım & Güvenlik' },
  { type: 'Garden', label: 'Hobi Bahçesi', emoji: '🌿', color: '#84cc16', width: 140, height: 80, group: 'Yeşil & Diğer' },
  { type: 'DogPark', label: 'Köpek Parkı', emoji: '🐕', color: '#b45309', width: 130, height: 80, group: 'Yeşil & Diğer' },
  { type: 'Recycling', label: 'Geri Dönüşüm', emoji: '♻️', color: '#059669', width: 100, height: 60, group: 'Yeşil & Diğer' },
  { type: 'CommonArea', label: 'Ortak Alan', emoji: '📍', color: '#0f766e', width: 150, height: 80, group: 'Yeşil & Diğer' },
];

export interface AmenityDef {
  type: string;
  label: string;
  emoji: string;
  color: string;
  width: number;
  height: number;
}

export const AMENITIES: AmenityDef[] = PALETTE.map(({ type, label, emoji, color, width, height }) => ({
  type, label, emoji, color, width, height,
}));

export const paletteGroups = [...new Set(PALETTE.map((p) => p.group))];

export const paletteByType = (type?: string | null): PaletteItem =>
  PALETTE.find((p) => p.type === type) ?? PALETTE[PALETTE.length - 1];

export const amenityByType = (type?: string | null): AmenityDef => paletteByType(type);

export const blockNameAt = (index: number) =>
  index < 26 ? `${String.fromCharCode(65 + index)} Blok` : `${index + 1}. Blok`;

export const objectColor = (type: string, color?: string | null) => color || paletteByType(type).color;

export const withAlpha = (hex: string, alpha: string) => {
  const clean = hex?.startsWith('#') ? hex : '#0f766e';
  return clean.length === 7 ? `${clean}${alpha}` : clean;
};
