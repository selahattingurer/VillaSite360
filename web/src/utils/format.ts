import dayjs from 'dayjs';
import 'dayjs/locale/tr';
import relativeTime from 'dayjs/plugin/relativeTime';

dayjs.locale('tr');
dayjs.extend(relativeTime);

export const money = (value?: number | null, withSymbol = true) => {
  if (value === null || value === undefined || Number.isNaN(value)) return withSymbol ? '₺0,00' : '0,00';
  return new Intl.NumberFormat('tr-TR', {
    style: withSymbol ? 'currency' : 'decimal',
    currency: 'TRY',
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(value);
};

export const compactMoney = (value?: number | null) => {
  if (!value) return '₺0';
  if (Math.abs(value) >= 1_000_000) return `₺${(value / 1_000_000).toLocaleString('tr-TR', { maximumFractionDigits: 1 })}M`;
  if (Math.abs(value) >= 1_000) return `₺${(value / 1_000).toLocaleString('tr-TR', { maximumFractionDigits: 0 })}B`;
  return money(value);
};

export const number = (value?: number | null, digits = 0) =>
  value === null || value === undefined ? '-' : value.toLocaleString('tr-TR', { maximumFractionDigits: digits });

export const date = (value?: string | null) => (value ? dayjs(value).format('DD.MM.YYYY') : '-');
export const dateTime = (value?: string | null) => (value ? dayjs(value).format('DD.MM.YYYY HH:mm') : '-');
export const monthLabel = (value?: string | null) => (value ? dayjs(`${value}-01`).format('MMM YYYY') : '-');
export const fromNow = (value?: string | null) => (value ? dayjs(value).fromNow() : '-');

export const today = () => dayjs().format('YYYY-MM-DD');
export const monthStart = () => dayjs().startOf('month').format('YYYY-MM-DD');

export const paymentMethodLabels: Record<string, string> = {
  Cash: 'Nakit',
  BankTransfer: 'Havale / EFT',
  CreditCard: 'Kredi Kartı',
  Online: 'Online',
  Other: 'Diğer',
};

export const villaStatusLabels: Record<string, string> = {
  Active: 'Aktif',
  Passive: 'Pasif',
  UnderMaintenance: 'Bakımda',
};

export const dueStatusLabels: Record<string, string> = {
  Open: 'Açık',
  PartiallyPaid: 'Kısmi Ödendi',
  Paid: 'Ödendi',
  Cancelled: 'İptal',
};

export const collectionStatusLabels: Record<string, string> = {
  Active: 'Aktif',
  Cancelled: 'İptal',
};

export const ticketStatusLabels: Record<string, string> = {
  Open: 'Açık',
  Assigned: 'Atandı',
  InProgress: 'İşlemde',
  Completed: 'Tamamlandı',
  Cancelled: 'İptal',
};

export const ticketPriorityLabels: Record<string, string> = {
  Low: 'Düşük',
  Normal: 'Normal',
  High: 'Yüksek',
  Urgent: 'Acil',
};

export const leaveStatusLabels: Record<string, string> = {
  Pending: 'Onay Bekliyor',
  Approved: 'Onaylandı',
  Rejected: 'Reddedildi',
  Cancelled: 'İptal',
};

export const advanceStatusLabels: Record<string, string> = {
  Pending: 'Onay Bekliyor',
  Approved: 'Onaylandı',
  Rejected: 'Reddedildi',
  Paid: 'Ödendi',
};

export const assetStatusLabels: Record<string, string> = {
  Active: 'Aktif',
  UnderMaintenance: 'Bakımda',
  Retired: 'Hizmet Dışı',
};

export const announcementTypeLabels: Record<string, string> = {
  Info: 'Bilgi',
  Warning: 'Uyarı',
  Maintenance: 'Bakım',
  Finance: 'Finans',
  Event: 'Etkinlik',
};

export const announcementTargetLabels: Record<string, string> = {
  All: 'Tüm Site',
  Block: 'Bloklar',
  Villas: 'Villalar',
  Owners: 'Malikler',
  Tenants: 'Kiracılar',
};

export const statusColor = (status: string): string => {
  const map: Record<string, string> = {
    Active: 'green', Passive: 'default', UnderMaintenance: 'orange', Retired: 'default',
    Open: 'blue', Assigned: 'cyan', InProgress: 'gold', Completed: 'green', Cancelled: 'red',
    Paid: 'green', PartiallyPaid: 'orange',
    Pending: 'gold', Approved: 'green', Rejected: 'red',
    Low: 'default', Normal: 'blue', High: 'orange', Urgent: 'red',
    Info: 'blue', Warning: 'orange', Maintenance: 'purple', Finance: 'gold', Event: 'geekblue',
  };
  return map[status] ?? 'default';
};
