export type VillaStatus = 'Active' | 'Passive' | 'UnderMaintenance';
export type AccountType = 'Villa' | 'Owner' | 'Tenant' | 'CommonArea' | 'Other';
export type DueStatus = 'Open' | 'PartiallyPaid' | 'Paid' | 'Cancelled';
export type CollectionStatus = 'Active' | 'Cancelled';
export type PaymentMethod = 'Cash' | 'BankTransfer' | 'CreditCard' | 'Online' | 'Other';
export type TicketStatus = 'Open' | 'Assigned' | 'InProgress' | 'Completed' | 'Cancelled';
export type TicketPriority = 'Low' | 'Normal' | 'High' | 'Urgent';
export type LeaveStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';
export type AdvanceStatus = 'Pending' | 'Approved' | 'Rejected' | 'Paid';
export type AssetStatus = 'Active' | 'UnderMaintenance' | 'Retired';
export type AnnouncementType = 'Info' | 'Warning' | 'Maintenance' | 'Finance' | 'Event';
export type AnnouncementTarget = 'All' | 'Block' | 'Villas' | 'Owners' | 'Tenants';

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface UserSession {
  userId: number;
  fullName: string;
  email: string;
  siteId: number;
  siteName: string;
  siteCode: string;
  villaId?: number | null;
  villaNo?: string | null;
  roles: string[];
  permissions: string[];
}

export interface LoginResponse {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAt: string;
  user: UserSession;
}

export interface VillaListItem {
  villaId: number;
  villaNo: string;
  blockId?: number | null;
  blockName?: string | null;
  ownerNames?: string | null;
  tenantName?: string | null;
  netArea?: number | null;
  grossArea?: number | null;
  status: VillaStatus;
  isOccupied: boolean;
  balance: number;
}

export interface BlockDto {
  blockId: number;
  name: string;
  villaCount: number;
}

export interface VillaOwner {
  villaOwnerId: number;
  ownerId: number;
  fullName: string;
  phone?: string | null;
  email?: string | null;
  shareRatio: number;
  startDate: string;
  endDate?: string | null;
  isActive: boolean;
}

export interface VillaTenant {
  villaTenantId: number;
  tenantId: number;
  fullName: string;
  phone?: string | null;
  email?: string | null;
  startDate: string;
  endDate?: string | null;
  rentAmount?: number | null;
  isActive: boolean;
}

export interface VillaAccount {
  accountId: number;
  accountNo: string;
  name: string;
  accountType: AccountType;
  balance: number;
}

export interface VillaDetail {
  villaId: number;
  villaNo: string;
  siteId: number;
  siteName: string;
  blockId?: number | null;
  blockName?: string | null;
  address?: string | null;
  netArea?: number | null;
  grossArea?: number | null;
  roomCount?: number | null;
  floor?: number | null;
  status: VillaStatus;
  isOccupied: boolean;
  notes?: string | null;
  owners: VillaOwner[];
  tenants: VillaTenant[];
  vehicles: { vehicleId: number; plate: string; brand?: string; model?: string; color?: string }[];
  accounts: VillaAccount[];
  dueSummary: { totalDebt: number; totalPaid: number; openDueCount: number; oldestDueDate?: string | null };
}

export interface OwnerListItem {
  ownerId: number;
  fullName: string;
  phone?: string | null;
  email?: string | null;
  villaNos: string;
  totalShare: number;
  balance: number;
  isActive: boolean;
  kvkkApproved: boolean;
}

export interface OwnerDetail extends OwnerListItem {
  identityNumber?: string | null;
  address?: string | null;
  notes?: string | null;
  kvkkApprovedDate?: string | null;
  villas: {
    villaOwnerId: number;
    villaId: number;
    villaNo: string;
    blockName?: string | null;
    shareRatio: number;
    startDate: string;
    endDate?: string | null;
    isActive: boolean;
  }[];
  totalDebt: number;
}

export interface TenantListItem {
  tenantId: number;
  fullName: string;
  phone?: string | null;
  email?: string | null;
  villaNos: string;
  activeSince?: string | null;
  balance: number;
  isActive: boolean;
}

export interface StatementLine {
  id: number;
  date: string;
  typeCode: string;
  typeName: string;
  description: string;
  debit: number;
  credit: number;
  balance: number;
  reference?: string | null;
}

export interface Statement {
  accountId: number;
  accountNo: string;
  name: string;
  villaNo: string;
  ownerOrTenant?: string | null;
  startDate: string;
  endDate: string;
  openingBalance: number;
  totalDebit: number;
  totalCredit: number;
  closingBalance: number;
  lines: StatementLine[];
}

export interface DueItem {
  dueId: number;
  villaId: number;
  villaNo: string;
  blockName?: string | null;
  description: string;
  period: string;
  amount: number;
  interestAmount: number;
  paidAmount: number;
  remainingAmount: number;
  dueDate: string;
  status: DueStatus;
  isOverdue: boolean;
}

export interface DueDefinition {
  dueDefinitionId: number;
  name: string;
  amount: number;
  period: string;
  dueDate: string;
  scope: 'AllVillas' | 'Block' | 'SelectedVillas';
  blockIds?: string | null;
  villaIds?: string | null;
  isGenerated: boolean;
  generatedDate?: string | null;
  description?: string | null;
  generatedDueCount: number;
  generatedTotal: number;
}

export interface DuePreview {
  dueDefinitionId: number;
  name: string;
  targetCount: number;
  alreadyGeneratedCount: number;
  totalAmount: number;
  items: { villaId: number; villaNo: string; blockName?: string; amount: number; alreadyGenerated: boolean }[];
}

export interface GenerateResult {
  targetCount: number;
  createdCount: number;
  skippedCount: number;
  totalAmount: number;
  errors: string[];
  createdDueIds: number[];
}

export interface CollectionItem {
  collectionId: number;
  receiptNo: string;
  villaId: number;
  villaNo: string;
  blockName?: string | null;
  amount: number;
  collectionDate: string;
  paymentMethod: PaymentMethod;
  status: CollectionStatus;
  description?: string | null;
  allocationCount: number;
}

export interface CollectionDetail extends CollectionItem {
  accountId: number;
  accountNo: string;
  cancelledDate?: string | null;
  cancelReason?: string | null;
  allocations: { dueId: number; description: string; period: string; amount: number }[];
  unallocatedAmount: number;
}

export interface DashboardSummary {
  kpi: {
    totalVillas: number;
    occupiedVillas: number;
    totalOwners: number;
    totalTenants: number;
    openTickets: number;
    overdueDues: number;
    totalReceivable: number;
    collectedThisMonth: number;
    collectedThisYear: number;
    collectionRate: number;
    cashBalance: number;
    bankBalance: number;
    monthIncome: number;
    monthExpense: number;
    upcomingMaintenanceCount: number;
  };
  monthly: { period: string; income: number; expense: number; collection: number }[];
  expenseBreakdown: { name: string; amount: number }[];
  recentCollections: { collectionId: number; receiptNo: string; villaNo: string; amount: number; date: string; status: string }[];
  recentTickets: { ticketId: number; ticketNo: string; title: string; status: string; priority: string; openDate: string; villaNo?: string | null }[];
  topDebtors: { villaId: number; villaNo: string; blockName?: string | null; ownerName?: string | null; balance: number; overdueCount: number }[];
}

export interface CategoryDto {
  id: number;
  name: string;
  code: string;
}

export interface CashAccount {
  cashAccountId: number;
  name: string;
  openingBalance: number;
  balance: number;
  isActive: boolean;
}

export interface BankAccount {
  bankAccountId: number;
  bankName: string;
  accountName: string;
  iban: string;
  currency: string;
  openingBalance: number;
  balance: number;
  isActive: boolean;
}

export interface IncomeItem {
  incomeId: number;
  categoryName: string;
  incomeDate: string;
  amount: number;
  paymentMethod: PaymentMethod;
  description?: string | null;
  receiptNo?: string | null;
  villaNo?: string | null;
}

export interface ExpenseItem {
  expenseId: number;
  categoryName: string;
  expenseDate: string;
  amount: number;
  paymentMethod: PaymentMethod;
  vendor?: string | null;
  invoiceNo?: string | null;
  description?: string | null;
}

export interface EmployeeItem {
  employeeId: number;
  employeeNo: string;
  fullName: string;
  department?: string | null;
  position?: string | null;
  phone?: string | null;
  email?: string | null;
  hireDate: string;
  isActive: boolean;
  salary?: number | null;
  openLeaveRequests: number;
}

export interface LeaveRequestItem {
  leaveRequestId: number;
  employeeId: number;
  employeeName: string;
  leaveType: string;
  startDate: string;
  endDate: string;
  dayCount: number;
  status: LeaveStatus;
  reason?: string | null;
  approverNote?: string | null;
  createdDate: string;
}

export interface AdvanceRequestItem {
  advanceRequestId: number;
  employeeId: number;
  employeeName: string;
  requestDate: string;
  amount: number;
  installmentCount?: number | null;
  status: AdvanceStatus;
  reason?: string | null;
  approvedDate?: string | null;
  paymentDate?: string | null;
}

export interface AssetItem {
  assetId: number;
  assetCode: string;
  assetName: string;
  categoryName: string;
  location?: string | null;
  status: AssetStatus;
  purchaseAmount?: number | null;
  warrantyEndDate?: string | null;
  assignedEmployee?: string | null;
  nextMaintenance?: string | null;
}

export interface AssetDetail extends AssetItem {
  assetCategoryId: number;
  serialNumber?: string | null;
  purchaseDate?: string | null;
  assignedEmployeeId?: number | null;
  assignedEmployeeName?: string | null;
  notes?: string | null;
  plans: MaintenancePlan[];
  records: MaintenanceRecord[];
}

export interface MaintenancePlan {
  maintenancePlanId: number;
  assetId: number;
  assetName: string;
  title: string;
  periodicityDays: number;
  nextMaintenanceDate: string;
  lastMaintenanceDate?: string | null;
  estimatedCost?: number | null;
  vendor?: string | null;
  isActive: boolean;
  isDueSoon: boolean;
  isOverdue: boolean;
}

export interface MaintenanceRecord {
  maintenanceRecordId: number;
  assetId: number;
  assetName: string;
  planTitle?: string | null;
  maintenanceDate: string;
  description: string;
  cost?: number | null;
  vendor?: string | null;
  performedBy?: string | null;
}

export interface TicketItem {
  ticketId: number;
  ticketNo: string;
  title: string;
  categoryName: string;
  villaNo?: string | null;
  status: TicketStatus;
  priority: TicketPriority;
  openDate: string;
  assignedEmployee?: string | null;
  ageDays: number;
}

export interface TicketDetail {
  ticketId: number;
  ticketNo: string;
  title: string;
  description: string;
  ticketCategoryId: number;
  categoryName: string;
  villaId?: number | null;
  villaNo?: string | null;
  status: TicketStatus;
  priority: TicketPriority;
  openDate: string;
  closedDate?: string | null;
  assignedEmployeeId?: number | null;
  assignedEmployeeName?: string | null;
  satisfactionRating?: number | null;
  satisfactionComment?: string | null;
  history: { ticketHistoryId: number; action: string; oldStatus?: string | null; newStatus?: string | null; note?: string | null; createdDate: string }[];
}

export interface TicketStats {
  open: number;
  assigned: number;
  inProgress: number;
  completed: number;
  cancelled: number;
  total: number;
}

export interface AnnouncementItem {
  announcementId: number;
  title: string;
  type: AnnouncementType;
  target: AnnouncementTarget;
  publishDate: string;
  expireDate?: string | null;
  isPublished: boolean;
  isPinned: boolean;
  readCount: number;
  targetCount: number;
}

export interface AnnouncementDetail extends AnnouncementItem {
  content: string;
  blockIds?: string | null;
  villaIds?: string | null;
  attachmentPath?: string | null;
  isRead: boolean;
  createdDate: string;
}

export interface DebtorItem {
  villaId: number;
  villaNo: string;
  blockName?: string | null;
  ownerName?: string | null;
  phone?: string | null;
  balance: number;
  overdueAmount: number;
  overdueCount: number;
  oldestDueDate?: string | null;
  lastPaymentDate?: string | null;
}

export interface CollectionReport {
  startDate: string;
  endDate: string;
  count: number;
  total: number;
  cancelledTotal: number;
  byMethod: { method: string; count: number; total: number }[];
  byMonth: { period: string; count: number; total: number }[];
  byBlock: { blockName: string; villaCount: number; collected: number; outstanding: number }[];
}

export interface IncomeExpenseReport {
  startDate: string;
  endDate: string;
  totalIncome: number;
  totalExpense: number;
  net: number;
  monthly: { period: string; income: number; expense: number; net: number }[];
  incomeByCategory: { category: string; amount: number }[];
  expenseByCategory: { category: string; amount: number }[];
}

export interface BudgetComparison {
  year: number;
  totalPlanned: number;
  totalActual: number;
  lines: { category: string; planned: number; actual: number; variance: number }[];
}

export interface AppUser {
  userId: number;
  fullName: string;
  email: string;
  userName: string;
  phone?: string | null;
  isActive: boolean;
  lastLoginDate?: string | null;
  roles: string[];
  villaNo?: string | null;
}

export interface PermissionInfo {
  code: string;
  name: string;
  group: string;
}

export interface RoleMember {
  userId: number;
  fullName: string;
  email: string;
  isActive: boolean;
}

export interface RoleInfo {
  roleId: number;
  roleName: string;
  description?: string | null;
  isSystem: boolean;
  userCount: number;
  permissions: string[];
  users: RoleMember[];
}

export interface SiteInfo {
  siteId: number;
  code: string;
  name: string;
  address?: string | null;
  city?: string | null;
  district?: string | null;
  latitude?: number | null;
  longitude?: number | null;
  phone?: string | null;
  email?: string | null;
  managerName?: string | null;
  isActive: boolean;
  villaCount: number;
  blockCount: number;
}

export interface BlockDetail {
  blockId: number;
  name: string;
  description?: string | null;
  villaCount: number;
  occupiedCount: number;
}

export interface DocumentItem {
  documentId: number;
  title: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  villaId?: number | null;
  villaNo?: string | null;
  folderId?: number | null;
  folderName?: string | null;
  description?: string | null;
  createdDate: string;
}

export interface DocumentFolder {
  documentFolderId: number;
  name: string;
  parentFolderId?: number | null;
  documentCount: number;
}

export interface SiteMapPlanInfo {
  sitePlanId: number;
  name: string;
  width: number;
  height: number;
  backgroundMode: 'Schematic' | 'Satellite';
  showUnitLabels: boolean;
  gridSize: number;
  snapToGrid: boolean;
  showGrid: boolean;
}

export interface SiteMapUnit {
  sitePlanUnitId: number;
  sequence: number;
  label?: string | null;
  villaId?: number | null;
  villaNo?: string | null;
  blockName?: string | null;
  ownerNames?: string | null;
  ownerPhone?: string | null;
  tenantName?: string | null;
  balance: number;
  openDueCount: number;
  isOccupied: boolean;
  villaStatus?: string | null;
}

export interface SiteMapRow {
  sitePlanRowId: number;
  name: string;
  blockId?: number | null;
  blockName?: string | null;
  x: number;
  y: number;
  rotation: number;
  unitWidth: number;
  unitDepth: number;
  unitCount: number;
  units: SiteMapUnit[];
}

export interface SiteMapVillaOption {
  villaId: number;
  villaNo: string;
  blockName?: string | null;
  ownerNames?: string | null;
  ownerPhone?: string | null;
}

export interface SiteMapStats {
  totalVillas: number;
  placedVillas: number;
  unplacedVillas: number;
  rowCount: number;
  unitCount: number;
  emptyUnits: number;
  debtorVillas: number;
  totalBalance: number;
}

export interface SiteMapData {
  plan: SiteMapPlanInfo;
  rows: SiteMapRow[];
  unplacedVillas: SiteMapVillaOption[];
  blocks: BlockDto[];
  stats: SiteMapStats;
  objects: SitePlanObject[];
}

export interface SitePlanObject {
  sitePlanObjectId: number;
  name: string;
  objectType: string;
  x: number;
  y: number;
  width: number;
  height: number;
  rotation: number;
  color?: string | null;
  notes?: string | null;
}

export interface SitePlanObjectInput {
  name: string;
  objectType: string;
  width: number;
  height: number;
  rotation: number;
  color?: string | null;
  notes?: string | null;
  x?: number | null;
  y?: number | null;
}

export interface GenerateLayoutInput {
  unitsPerBuilding: number;
  columns: number;
  blocks: { name: string; buildings: number }[];
  resetObjects: boolean;
  includeDefaults: boolean;
}

export interface CurrencyRate {
  code: string;
  name: string;
  buy?: number | null;
  sell?: number | null;
}

export interface CurrencySnapshot {
  source: string;
  date?: string | null;
  bulletinNo?: string | null;
  rates: CurrencyRate[];
  isLive: boolean;
}

export interface WeatherDay {
  date: string;
  dayLabel: string;
  code: number;
  condition: string;
  icon: string;
  min: number;
  max: number;
}

export interface WeatherSnapshot {
  city: string;
  district?: string | null;
  latitude: number;
  longitude: number;
  temperature: number;
  apparentTemperature: number;
  humidity: number;
  windSpeed: number;
  code: number;
  condition: string;
  icon: string;
  daily: WeatherDay[];
  updatedAt: string;
  isLive: boolean;
}

export interface NewsItem {
  title: string;
  link: string;
  source: string;
  publishedAt?: string | null;
  summary?: string | null;
}

export interface NewsSnapshot {
  items: NewsItem[];
  updatedAt: string;
  isLive: boolean;
}

export interface DashboardPulse {
  currency: CurrencySnapshot;
  weather: WeatherSnapshot;
  news: NewsSnapshot;
  generatedAt: string;
}

export interface SiteBranding {
  siteId: number;
  code: string;
  name: string;
  city?: string | null;
  district?: string | null;
  primaryColor: string;
  accentColor: string;
  tagline?: string | null;
  loginTitle?: string | null;
  loginSubtitle?: string | null;
  welcomeText?: string | null;
  supportEmail?: string | null;
  supportPhone?: string | null;
  address?: string | null;
  websiteUrl?: string | null;
  logoUrl?: string | null;
  heroUrl?: string | null;
  villaCount: number;
  blockCount: number;
  updatedAt?: string | null;
}

export interface PublicSiteSummary {
  code: string;
  name: string;
  city?: string | null;
  district?: string | null;
  logoUrl?: string | null;
}

export interface UpdateSiteBrandingInput {
  primaryColor: string;
  accentColor: string;
  tagline?: string | null;
  loginTitle?: string | null;
  loginSubtitle?: string | null;
  welcomeText?: string | null;
  supportEmail?: string | null;
  supportPhone?: string | null;
  address?: string | null;
  websiteUrl?: string | null;
}

export interface GeoLookup {
  latitude: number;
  longitude: number;
  name?: string | null;
  displayName?: string | null;
}
