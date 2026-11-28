import { api } from './apiClient';
import type {
  AdvanceRequestItem, AnnouncementDetail, AnnouncementItem, AppUser, AssetDetail, AssetItem,
  BankAccount, BlockDetail, BlockDto, BudgetComparison, CashAccount, CategoryDto, CollectionDetail,
  CollectionItem, CollectionReport, DashboardSummary, DebtorItem, DocumentFolder, DocumentItem, DueDefinition,
  DueItem, DuePreview, EmployeeItem, ExpenseItem, GenerateResult, IncomeExpenseReport, IncomeItem, LeaveRequestItem,
  LoginResponse, MaintenancePlan, MaintenanceRecord, OwnerDetail, OwnerListItem, PagedResult, RoleInfo, SiteInfo,
  Statement, TenantListItem, TicketDetail, TicketItem, TicketStats, UserSession, VillaDetail, VillaListItem,
} from '../types';

const unwrap = <T>(promise: Promise<{ data: T }>) => promise.then((r) => r.data);
const paged = <T>(promise: Promise<{ data: PagedResult<T> }>) => promise.then((r) => r.data);

export const authApi = {
  login: (email: string, password: string, siteCode?: string) =>
    unwrap<LoginResponse>(api.post('/api/v1/auth/login', { email, password, siteCode })),
  refresh: (refreshToken: string) => unwrap<LoginResponse>(api.post('/api/v1/auth/refresh', { refreshToken })),
  logout: (refreshToken: string) => api.post('/api/v1/auth/logout', { refreshToken }),
  me: () => unwrap<UserSession>(api.get('/api/v1/auth/me')),
};

export const dashboardApi = {
  summary: (siteId?: number) => unwrap<DashboardSummary>(api.get('/api/v1/dashboard/summary', { params: { siteId } })),
};

export const villaApi = {
  list: (params: Record<string, unknown>) => paged<VillaListItem>(api.get('/api/v1/villas', { params })),
  lookup: (search?: string) => unwrap<{ villaId: number; villaNo: string; blockName?: string }[]>(
    api.get('/api/v1/villas/lookup', { params: { search } })),
  blocks: () => unwrap<BlockDto[]>(api.get('/api/v1/villas/blocks')),
  get: (id: number) => unwrap<VillaDetail>(api.get(`/api/v1/villas/${id}`)),
  create: (data: Record<string, unknown>) => unwrap<VillaDetail>(api.post('/api/v1/villas', data)),
  update: (id: number, data: Record<string, unknown>) => unwrap<VillaDetail>(api.put(`/api/v1/villas/${id}`, data)),
  remove: (id: number) => api.delete(`/api/v1/villas/${id}`),
  accounts: (id: number) => unwrap<VillaDetail['accounts']>(api.get(`/api/v1/villas/${id}/accounts`)),
  statement: (id: number, start?: string, end?: string) => unwrap<Statement>(api.get(`/api/v1/villas/${id}/statement`, { params: { start, end } })),
  dues: (id: number, onlyOpen = false) => unwrap<DueItem[]>(api.get(`/api/v1/villas/${id}/dues`, { params: { onlyOpen } })),
  assignOwner: (villaId: number, data: { ownerId: number; shareRatio: number; startDate?: string }) =>
    api.post(`/api/v1/villas/${villaId}/owners`, data),
  endOwner: (villaId: number, villaOwnerId: number, endDate?: string) =>
    api.delete(`/api/v1/villas/${villaId}/owners/${villaOwnerId}`, { params: { endDate } }),
  assignTenant: (villaId: number, data: { tenantId: number; startDate?: string; rentAmount?: number; depositAmount?: number }) =>
    api.post(`/api/v1/villas/${villaId}/tenants`, data),
  endTenant: (villaId: number, villaTenantId: number, endDate?: string) =>
    api.delete(`/api/v1/villas/${villaId}/tenants/${villaTenantId}`, { params: { endDate } }),
};

export const ownerApi = {
  list: (params: Record<string, unknown>) => paged<OwnerListItem>(api.get('/api/v1/owners', { params })),
  get: (id: number) => unwrap<OwnerDetail>(api.get(`/api/v1/owners/${id}`)),
  create: (data: Record<string, unknown>) => unwrap<OwnerDetail>(api.post('/api/v1/owners', data)),
  update: (id: number, data: Record<string, unknown>) => unwrap<OwnerDetail>(api.put(`/api/v1/owners/${id}`, data)),
  remove: (id: number) => api.delete(`/api/v1/owners/${id}`),
};

export const tenantApi = {
  list: (params: Record<string, unknown>) => paged<TenantListItem>(api.get('/api/v1/tenants', { params })),
  get: (id: number) => unwrap<Record<string, unknown>>(api.get(`/api/v1/tenants/${id}`)),
  create: (data: Record<string, unknown>) => unwrap<Record<string, unknown>>(api.post('/api/v1/tenants', data)),
  update: (id: number, data: Record<string, unknown>) => unwrap<Record<string, unknown>>(api.put(`/api/v1/tenants/${id}`, data)),
  remove: (id: number) => api.delete(`/api/v1/tenants/${id}`),
};

export const accountApi = {
  statement: (accountId: number, start?: string, end?: string) =>
    unwrap<Statement>(api.get(`/api/v1/accounts/${accountId}/statement`, { params: { start, end } })),
  transactionTypes: () => unwrap<{ transactionTypeId: number; code: string; name: string; direction: string }[]>(
    api.get('/api/v1/accounts/transaction-types')),
  createTransaction: (data: Record<string, unknown>) => unwrap<unknown>(api.post('/api/v1/accounts/transactions', data)),
};

export const dueApi = {
  list: (params: Record<string, unknown>) => paged<DueItem>(api.get('/api/v1/dues', { params })),
  createManual: (data: Record<string, unknown>) => unwrap<DueItem>(api.post('/api/v1/dues', data)),
  applyInterest: () => unwrap<{ affectedCount: number; totalInterest: number }>(api.post('/api/v1/dues/apply-interest')),
};

export const dueDefinitionApi = {
  list: () => unwrap<DueDefinition[]>(api.get('/api/v1/due-definitions')),
  create: (data: Record<string, unknown>) => unwrap<DueDefinition>(api.post('/api/v1/due-definitions', data)),
  update: (id: number, data: Record<string, unknown>) => unwrap<DueDefinition>(api.put(`/api/v1/due-definitions/${id}`, data)),
  remove: (id: number) => api.delete(`/api/v1/due-definitions/${id}`),
  preview: (id: number) => unwrap<DuePreview>(api.get(`/api/v1/due-definitions/${id}/preview`)),
  generate: (id: number) => unwrap<GenerateResult>(api.post(`/api/v1/due-definitions/${id}/generate`, {})),
};

export const collectionApi = {
  list: (params: Record<string, unknown>) => paged<CollectionItem>(api.get('/api/v1/collections', { params })),
  get: (id: number) => unwrap<CollectionDetail>(api.get(`/api/v1/collections/${id}`)),
  create: (data: Record<string, unknown>) => unwrap<CollectionDetail>(api.post('/api/v1/collections', data, {
    headers: { 'Idempotency-Key': crypto.randomUUID() },
  })),
  cancel: (id: number, reason: string) => unwrap<CollectionDetail>(api.post(`/api/v1/collections/${id}/cancel`, { reason })),
};

export const financeApi = {
  cashAccounts: () => unwrap<CashAccount[]>(api.get('/api/v1/cash-accounts')),
  bankAccounts: () => unwrap<BankAccount[]>(api.get('/api/v1/bank-accounts')),
  incomeCategories: () => unwrap<CategoryDto[]>(api.get('/api/v1/income-categories')),
  expenseCategories: () => unwrap<CategoryDto[]>(api.get('/api/v1/expense-categories')),
  incomes: (params: Record<string, unknown>) => paged<IncomeItem>(api.get('/api/v1/incomes', { params })),
  expenses: (params: Record<string, unknown>) => paged<ExpenseItem>(api.get('/api/v1/expenses', { params })),
  createIncome: (data: Record<string, unknown>) => unwrap<IncomeItem>(api.post('/api/v1/incomes', data)),
  createExpense: (data: Record<string, unknown>) => unwrap<ExpenseItem>(api.post('/api/v1/expenses', data)),
  deleteIncome: (id: number) => api.delete(`/api/v1/incomes/${id}`),
  deleteExpense: (id: number) => api.delete(`/api/v1/expenses/${id}`),
  transfer: (data: Record<string, unknown>) => api.post('/api/v1/transfers', data),
};

export const hrApi = {
  employees: (params: Record<string, unknown>) => paged<EmployeeItem>(api.get('/api/v1/employees', { params })),
  employee: (id: number) => unwrap<Record<string, unknown>>(api.get(`/api/v1/employees/${id}`)),
  createEmployee: (data: Record<string, unknown>) => unwrap<Record<string, unknown>>(api.post('/api/v1/employees', data)),
  updateEmployee: (id: number, data: Record<string, unknown>) => unwrap<Record<string, unknown>>(api.put(`/api/v1/employees/${id}`, data)),
  deleteEmployee: (id: number) => api.delete(`/api/v1/employees/${id}`),
  departments: () => unwrap<{ departmentId: number; name: string; employeeCount: number }[]>(api.get('/api/v1/departments')),
  positions: () => unwrap<{ positionId: number; name: string }[]>(api.get('/api/v1/positions')),
  leaveTypes: () => unwrap<{ leaveTypeId: number; name: string; defaultDays: number; isPaid: boolean }[]>(api.get('/api/v1/leave-types')),
  leaves: (status?: string) => unwrap<LeaveRequestItem[]>(api.get('/api/v1/leave-requests', { params: { status } })),
  createLeave: (data: Record<string, unknown>) => unwrap<LeaveRequestItem>(api.post('/api/v1/leave-requests', data)),
  decideLeave: (id: number, approve: boolean, note?: string) =>
    unwrap<LeaveRequestItem>(api.post(`/api/v1/leave-requests/${id}/decide`, null, { params: { approve, note } })),
  advances: (status?: string) => unwrap<AdvanceRequestItem[]>(api.get('/api/v1/advance-requests', { params: { status } })),
  createAdvance: (data: Record<string, unknown>) => unwrap<AdvanceRequestItem>(api.post('/api/v1/advance-requests', data)),
  decideAdvance: (id: number, approve: boolean, note?: string) =>
    unwrap<AdvanceRequestItem>(api.post(`/api/v1/advance-requests/${id}/decide`, null, { params: { approve, note } })),
  payroll: (year?: number, month?: number) => unwrap<Record<string, unknown>>(api.get('/api/v1/payroll-summary', { params: { year, month } })),
};

export const assetApi = {
  categories: () => unwrap<{ assetCategoryId: number; categoryName: string; assetCount: number }[]>(api.get('/api/v1/assets/categories')),
  list: (params: Record<string, unknown>) => paged<AssetItem>(api.get('/api/v1/assets', { params })),
  get: (id: number) => unwrap<AssetDetail>(api.get(`/api/v1/assets/${id}`)),
  create: (data: Record<string, unknown>) => unwrap<AssetDetail>(api.post('/api/v1/assets', data)),
  update: (id: number, data: Record<string, unknown>) => unwrap<AssetDetail>(api.put(`/api/v1/assets/${id}`, data)),
  remove: (id: number) => api.delete(`/api/v1/assets/${id}`),
  plans: (onlyDue?: boolean) => unwrap<MaintenancePlan[]>(api.get('/api/v1/assets/maintenance-plans', { params: { onlyDue } })),
  createPlan: (data: Record<string, unknown>) => unwrap<MaintenancePlan>(api.post('/api/v1/assets/maintenance-plans', data)),
  records: (assetId?: number) => unwrap<MaintenanceRecord[]>(api.get('/api/v1/assets/maintenance-records', { params: { assetId } })),
  createRecord: (data: Record<string, unknown>) => unwrap<MaintenanceRecord>(api.post('/api/v1/assets/maintenance-records', data)),
};

export const ticketApi = {
  categories: () => unwrap<{ ticketCategoryId: number; name: string; color?: string }[]>(api.get('/api/v1/tickets/categories')),
  stats: () => unwrap<TicketStats>(api.get('/api/v1/tickets/stats')),
  list: (params: Record<string, unknown>) => paged<TicketItem>(api.get('/api/v1/tickets', { params })),
  get: (id: number) => unwrap<TicketDetail>(api.get(`/api/v1/tickets/${id}`)),
  create: (data: Record<string, unknown>) => unwrap<TicketDetail>(api.post('/api/v1/tickets', data)),
  assign: (id: number, employeeId: number, note?: string) =>
    unwrap<TicketDetail>(api.post(`/api/v1/tickets/${id}/assign`, { employeeId, note })),
  changeStatus: (id: number, status: string, note?: string) =>
    unwrap<TicketDetail>(api.post(`/api/v1/tickets/${id}/status`, { status, note })),
  rate: (id: number, rating: number, comment?: string) =>
    unwrap<TicketDetail>(api.post(`/api/v1/tickets/${id}/rate`, { rating, comment })),
};

export const announcementApi = {
  list: (params: Record<string, unknown>) => paged<AnnouncementItem>(api.get('/api/v1/announcements', { params })),
  portal: () => unwrap<AnnouncementItem[]>(api.get('/api/v1/announcements/portal')),
  get: (id: number) => unwrap<AnnouncementDetail>(api.get(`/api/v1/announcements/${id}`)),
  create: (data: Record<string, unknown>) => unwrap<AnnouncementDetail>(api.post('/api/v1/announcements', data)),
  update: (id: number, data: Record<string, unknown>) => unwrap<AnnouncementDetail>(api.put(`/api/v1/announcements/${id}`, data)),
  remove: (id: number) => api.delete(`/api/v1/announcements/${id}`),
  markRead: (id: number) => api.post(`/api/v1/announcements/${id}/read`),
};

export const reportApi = {
  debtors: (params: Record<string, unknown>) => paged<DebtorItem>(api.get('/api/v1/reports/debtors', { params })),
  collections: (start?: string, end?: string) => unwrap<CollectionReport>(api.get('/api/v1/reports/collections', { params: { start, end } })),
  incomeExpense: (start?: string, end?: string) => unwrap<IncomeExpenseReport>(api.get('/api/v1/reports/income-expense', { params: { start, end } })),
  budgetComparison: (year?: number) => unwrap<BudgetComparison>(api.get('/api/v1/reports/budget-comparison', { params: { year } })),
  exportDebtors: (params: Record<string, unknown>) =>
    api.get('/api/v1/reports/debtors/export', { params, responseType: 'blob' }).then((r) => r.data as Blob),
};

export const documentApi = {
  folders: () => unwrap<DocumentFolder[]>(api.get('/api/v1/documents/folders')),
  createFolder: (name: string) => unwrap<DocumentFolder>(api.post('/api/v1/documents/folders', { name })),
  list: (params: Record<string, unknown>) => unwrap<DocumentItem[]>(api.get('/api/v1/documents', { params })),
  upload: (formData: FormData) => unwrap<DocumentItem>(api.post('/api/v1/documents', formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })),
  download: (id: number) => api.get(`/api/v1/documents/${id}/download`, { responseType: 'blob' }).then((r) => r.data as Blob),
  remove: (id: number) => api.delete(`/api/v1/documents/${id}`),
};

export const publicApi = {
  branding: (code?: string) =>
    unwrap<import('../types').SiteBranding>(api.get('/api/v1/public/site-branding', { params: { code } })),
  sites: () => unwrap<import('../types').PublicSiteSummary[]>(api.get('/api/v1/public/sites')),
  geocode: (query: string) =>
    unwrap<import('../types').GeoLookup | null>(api.get('/api/v1/public/geocode', { params: { query } })),
};

export const brandingApi = {
  get: () => unwrap<import('../types').SiteBranding>(api.get('/api/v1/settings/branding')),
  update: (data: import('../types').UpdateSiteBrandingInput) =>
    unwrap<import('../types').SiteBranding>(api.put('/api/v1/settings/branding', data)),
  upload: (kind: 'logo' | 'hero', file: File) => {
    const formData = new FormData();
    formData.append('file', file);
    return unwrap<import('../types').SiteBranding>(api.post(`/api/v1/settings/branding/${kind}/upload`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    }));
  },
  remove: (kind: 'logo' | 'hero') =>
    unwrap<import('../types').SiteBranding>(api.delete(`/api/v1/settings/branding/${kind}`)),
};

export const integrationsApi = {
  pulse: (force = false, siteId?: number) =>
    unwrap<import('../types').DashboardPulse>(api.get('/api/v1/integrations/dashboard-pulse', { params: { force, siteId } })),
};

export const settingsApi = {
  site: () => unwrap<SiteInfo>(api.get('/api/v1/settings/site')),
  updateSite: (data: Record<string, unknown>) => unwrap<SiteInfo>(api.put('/api/v1/settings/site', data)),
  blocks: () => unwrap<BlockDetail[]>(api.get('/api/v1/settings/blocks')),
  createBlock: (data: Record<string, unknown>) => unwrap<BlockDetail>(api.post('/api/v1/settings/blocks', data)),
  updateBlock: (id: number, data: Record<string, unknown>) => unwrap<BlockDetail>(api.put(`/api/v1/settings/blocks/${id}`, data)),
  deleteBlock: (id: number) => api.delete(`/api/v1/settings/blocks/${id}`),
  users: () => unwrap<AppUser[]>(api.get('/api/v1/settings/users')),
  createUser: (data: Record<string, unknown>) => unwrap<AppUser>(api.post('/api/v1/settings/users', data)),
  updateUser: (id: number, data: Record<string, unknown>) => unwrap<AppUser>(api.put(`/api/v1/settings/users/${id}`, data)),
  deleteUser: (id: number) => api.delete(`/api/v1/settings/users/${id}`),
  roles: () => unwrap<RoleInfo[]>(api.get('/api/v1/settings/roles')),
  permissions: () => unwrap<import('../types').PermissionInfo[]>(api.get('/api/v1/settings/permissions')),
  createRole: (data: Record<string, unknown>) => unwrap<RoleInfo>(api.post('/api/v1/settings/roles', data)),
  updateRole: (id: number, data: Record<string, unknown>) => unwrap<RoleInfo>(api.put(`/api/v1/settings/roles/${id}`, data)),
  deleteRole: (id: number) => api.delete(`/api/v1/settings/roles/${id}`),
  setRoleUsers: (id: number, userIds: number[]) =>
    unwrap<RoleInfo>(api.post(`/api/v1/settings/roles/${id}/users`, { userIds })),
  changePassword: (data: Record<string, unknown>) => api.post('/api/v1/settings/change-password', data),
};

export const siteMapApi = {
  get: (siteId?: number) => unwrap<import('../types').SiteMapData>(api.get('/api/v1/site-map', { params: { siteId } })),
  createRow: (data: Record<string, unknown>) => unwrap<import('../types').SiteMapRow>(api.post('/api/v1/site-map/rows', data)),
  updateRow: (id: number, data: Record<string, unknown>) => unwrap<import('../types').SiteMapRow>(api.put(`/api/v1/site-map/rows/${id}`, data)),
  moveRow: (id: number, data: { x: number; y: number; rotation?: number }) =>
    unwrap<import('../types').SiteMapRow>(api.put(`/api/v1/site-map/rows/${id}/position`, data)),
  swapRows: (id: number, otherRowId: number) =>
    unwrap<import('../types').SiteMapData>(api.post(`/api/v1/site-map/rows/${id}/swap`, { otherRowId })),
  deleteRow: (id: number) => api.delete(`/api/v1/site-map/rows/${id}`),
  assign: (unitId: number, data: { villaId: number; newVillaNo?: string }) =>
    unwrap<import('../types').SiteMapUnit>(api.post(`/api/v1/site-map/units/${unitId}/assign`, data)),
  unassign: (unitId: number) => unwrap<import('../types').SiteMapUnit>(api.post(`/api/v1/site-map/units/${unitId}/unassign`)),
  autoLayout: (unitsPerRow = 7, columns = 5) =>
    unwrap<import('../types').SiteMapData>(api.post('/api/v1/site-map/auto-layout', { unitsPerRow, columns })),
  updatePlan: (data: Record<string, unknown>) => unwrap<import('../types').SiteMapPlanInfo>(api.put('/api/v1/site-map/plan', data)),
  generateLayout: (data: import('../types').GenerateLayoutInput) =>
    unwrap<import('../types').SiteMapData>(api.post('/api/v1/site-map/generate', data)),
  createObject: (data: import('../types').SitePlanObjectInput) =>
    unwrap<import('../types').SitePlanObject>(api.post('/api/v1/site-map/objects', data)),
  updateObject: (id: number, data: import('../types').SitePlanObjectInput) =>
    unwrap<import('../types').SitePlanObject>(api.put('/api/v1/site-map/objects/' + id, data)),
  moveObject: (id: number, data: { x: number; y: number; width?: number; height?: number; rotation?: number }) =>
    unwrap<import('../types').SitePlanObject>(api.put('/api/v1/site-map/objects/' + id + '/position', data)),
  deleteObject: (id: number) => api.delete('/api/v1/site-map/objects/' + id),
};
