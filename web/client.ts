import type {
  ChangePasswordRequest,
  CloseFaultRequest,
  CreateFaultRequest,
  Fault,
  CreateInspectionRequest,
  Dashboard,
  Inspection,
  InspectionStats,
  CreateDepartmentRequest,
  DeviceType,
  ReferenceStandard,
  CertificateTemplate,
  CreateEquipmentRequest,
  CreateUserRequest,
  Department,
  Equipment,
  LoginResponse,
  Paged,
  QrPayload,
  ResetPasswordRequest,
  Complaint,
  SessionUser,
  UserProfile,
  AuditEntry,
  UpdateDepartmentRequest,
  UpdateEquipmentRequest,
  UpdateUserRequest,
  User, LabProfile } from './types';

export type Lang = 'ar' | 'en';

/** What the API says about this build: whether it is the demo, and the open account it offers. */
export interface OrgMeta {
  nameAr: string;
  unitsAr: string;
  nameEn: string;
  unitsEn: string;
  logo: boolean;
}

export interface DemoInfo {
  enabled: boolean;
  username?: string | null;
  password?: string | null;
  noteAr?: string | null;
  noteEn?: string | null;
}

const TOKEN_KEY = 'miyar.token';
const LANG_KEY = 'miyar.lang';

function readLang(): Lang {
  try {
    return localStorage.getItem(LANG_KEY) === 'en' ? 'en' : 'ar';
  } catch {
    return 'ar';
  }
}

let lang: Lang = readLang();

/** Every request carries the UI language, so the API answers errors in the same language. */
export function setRequestLanguage(next: Lang): void {
  lang = next;
}

export function getToken(): string | null {
  try {
    return localStorage.getItem(TOKEN_KEY);
  } catch {
    return null;
  }
}

export function setToken(token: string): void {
  try {
    localStorage.setItem(TOKEN_KEY, token);
  } catch {
    /* private mode: the session simply does not survive a reload */
  }
}

export function clearToken(): void {
  try {
    localStorage.removeItem(TOKEN_KEY);
  } catch {
    /* ignore */
  }
}

export class ApiError extends Error {
  readonly status: number;
  readonly title: string;
  readonly detail: string;
  readonly correlationId?: string;

  constructor(status: number, title: string, detail: string, correlationId?: string) {
    super(detail);
    this.name = 'ApiError';
    this.status = status;
    this.title = title;
    this.detail = detail;
    this.correlationId = correlationId;
  }
}

let unauthorizedHandler: (() => void) | null = null;

/** Registered by the auth provider: a 401 anywhere drops the session back to the login screen. */
export function onUnauthorized(handler: (() => void) | null): void {
  unauthorizedHandler = handler;
}

interface RequestOptions {
  method?: string;
  body?: unknown;
  form?: FormData;
  /** The login call must not bounce the user around when the password is simply wrong. */
  skipAuthRedirect?: boolean;
}

async function toApiError(response: Response): Promise<ApiError> {
  let title = response.statusText || 'Error';
  let detail = lang === 'ar' ? 'تعذّر إكمال الطلب.' : 'The request could not be completed.';
  let correlationId: string | undefined;

  try {
    const payload = (await response.json()) as Record<string, unknown> | null;
    if (payload) {
      if (typeof payload.title === 'string' && payload.title) title = payload.title;
      if (typeof payload.detail === 'string' && payload.detail) {
        detail = payload.detail;
      } else if (payload.errors && typeof payload.errors === 'object') {
        const groups = Object.values(payload.errors as Record<string, unknown>);
        const first = groups.find((group) => Array.isArray(group) && group.length > 0) as string[] | undefined;
        if (first && first.length) detail = first[0];
      } else if (typeof payload.message === 'string' && payload.message) {
        detail = payload.message;
      }
      if (typeof payload.correlationId === 'string') correlationId = payload.correlationId;
    }
  } catch {
    /* not a JSON problem body */
  }

  return new ApiError(response.status, title, detail, correlationId);
}

/** A host that unloaded an idle process answers 502/503/504 while it starts it again, and a
 *  phone that just woke up can lose the first connection outright. Neither means the page failed;
 *  both mean "ask again in a moment". */
const TRANSIENT_STATUS = new Set([502, 503, 504]);

/** How many times a read is tried before the screen is allowed to show a failure. A GET can be
 *  repeated safely, so it is; a write never is, because sending it twice is worse than one error. */
const READ_ATTEMPTS = 3;

const wait = (ms: number) => new Promise<void>((resolve) => setTimeout(resolve, ms));

async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers = new Headers();
  headers.set('Accept', 'application/json');
  headers.set('Accept-Language', lang);

  const token = getToken();
  if (token) headers.set('Authorization', `Bearer ${token}`);

  let body: BodyInit | undefined;
  if (options.form) {
    body = options.form;
  } else if (options.body !== undefined) {
    headers.set('Content-Type', 'application/json');
    body = JSON.stringify(options.body);
  }

  const method = options.method ?? (body ? 'POST' : 'GET');
  const attempts = method === 'GET' ? READ_ATTEMPTS : 1;

  const offline = () =>
    new ApiError(
      0,
      lang === 'ar' ? 'تعذّر الاتصال' : 'Cannot reach the server',
      lang === 'ar' ? 'تحقق من اتصالك بالإنترنت ثم أعد المحاولة.' : 'Check your connection and try again.'
    );

  let failure: ApiError = offline();

  for (let attempt = 1; attempt <= attempts; attempt += 1) {
    let response: Response;
    try {
      response = await fetch(`/api${path}`, { method, headers, body });
    } catch {
      // The connection never opened: the phone was still waking up, or the host was restarting.
      failure = offline();
      if (attempt < attempts) await wait(attempt * 500);
      continue;
    }

    if (response.status === 401 && !options.skipAuthRedirect) {
      clearToken();
      unauthorizedHandler?.();
      throw new ApiError(
        401,
        lang === 'ar' ? 'انتهت الجلسة' : 'Session ended',
        lang === 'ar' ? 'سجّل الدخول مرة أخرى.' : 'Sign in again.'
      );
    }

    if (!response.ok && !TRANSIENT_STATUS.has(response.status) && response.status < 500) {
      throw await toApiError(response);
    }

    if (response.ok) {
      if (response.status === 204) return undefined as unknown as T;

      let text = '';
      try {
        text = await response.text();
      } catch {
        text = '';
      }

      if (text) {
        try {
          return JSON.parse(text) as T;
        } catch {
          // A body that stops halfway is a connection that dropped, not a bad answer.
          failure = new ApiError(
            response.status,
            lang === 'ar' ? 'وصل الرد ناقصًا' : 'The reply arrived incomplete',
            lang === 'ar' ? 'أعد المحاولة بعد لحظة.' : 'Try again in a moment.'
          );
        }
      } else {
        failure = offline();
      }

      if (attempt < attempts) await wait(attempt * 500);
      continue;
    }

    // 5xx: the host answered, but not with an answer. Worth one more ask.
    failure = await toApiError(response);
    if (attempt < attempts) await wait(attempt * 500);
  }

  throw failure;
}

async function fetchBlob(path: string): Promise<Blob> {
  const headers = new Headers();
  headers.set('Accept-Language', lang);
  const token = getToken();
  if (token) headers.set('Authorization', `Bearer ${token}`);

  // A file is a read, so the same three tries apply: a certificate that fails to download because
  // the host was starting a process is not a certificate that cannot be printed.
  let last: unknown = null;

  for (let attempt = 1; attempt <= READ_ATTEMPTS; attempt += 1) {
    try {
      const response = await fetch(`/api${path}`, { headers });
      if (!response.ok && !TRANSIENT_STATUS.has(response.status) && response.status < 500) {
        throw await toApiError(response);
      }
      if (!response.ok) {
        last = await toApiError(response);
      } else {
        return await response.blob();
      }
    } catch (caught) {
      if (caught instanceof ApiError && caught.status !== 0 && caught.status < 500) throw caught;
      last = caught;
    }

    if (attempt < READ_ATTEMPTS) await wait(attempt * 500);
  }

  throw last instanceof ApiError ? last : new ApiError(0, 'Cannot reach the server', 'Check your connection and try again.');
}

function query(params: Record<string, string | number | boolean | null | undefined>): string {
  const search = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value === null || value === undefined || value === '') return;
    search.set(key, String(value));
  });
  const serialised = search.toString();
  return serialised ? `?${serialised}` : '';
}

export interface ImportResultPayload {
  kind: 'register' | 'followup' | 'csv' | 'fill';
  sheet: string | null;
  rowsRead: number;
  created: number;
  updated: number;
  skipped: number;
  departments: number;
  matched: number;
  executedMarks: number;
  year: number;
  typesFilled: number;
  skippedRows: Array<{ row: number; code: string | null; reason: string; detail: string | null }>;
  warnings: string[];
}

export interface BackupFilePayload {
  name: string;
  bytes: number;
  modifiedUtc: string;
  devices: number;
  inspections: number;
  users: number;
  protected: boolean;
}

export interface PeriodPayload {
  from: string;
  to: string;
  done: number;
  passed: number;
  failed: number;
  devicesCalibrated: number;
  inspectors: Array<{ name: string; done: number; passed: number; failed: number }>;
  dueInPeriod: number;
  dueDone: number;
  dueMissed: number;
  carriedOver: number;
  rows: Array<{
    equipmentId: number; certificateNumber: string; label: string; serialNumber: string; departmentNameAr: string;
    departmentNameEn: string; passed: boolean; inspectorName: string; inspectedAtUtc: string;
  }>;
  pdfPages: number;
  missed: Array<{
    equipmentId: number; label: string; serialNumber: string; departmentNameAr: string;
    departmentNameEn: string; dueAtUtc: string;
  }>;
  carried: Array<{
    equipmentId: number; label: string; serialNumber: string; departmentNameAr: string;
    departmentNameEn: string; dueAtUtc: string;
  }>;
  generatedAtUtc: string;
}

export interface ReportPayload {
  year: number;
  issuedThisYear: number;
  passedThisYear: number;
  failedThisYear: number;
  issuedLastYear: number;
  passRate: number;
  devices: number;
  devicesCalibratedThisYear: number;
  overdueNow: number;
  outOfServiceNow: number;
  // Done against the plan for the reported year, with both numbers on the page.
  plannedThisYear?: number;
  executedThisYear?: number;
  planProgress?: number | null;
  months: Array<{ month: number; monthAr: string; monthEn: string; issued: number; passed: number; failed: number }>;
  departments: Array<{
    departmentId: number; code: string; nameAr: string; nameEn: string; devices: number;
    issuedThisYear: number; failedThisYear: number; overdueNow: number; outOfServiceNow: number;
    // Done against the plan for the reported year. Null when the year has nothing planned for the
    // department: there is no progress to report, which is not the same as 100%.
    plannedThisYear?: number;
    executedThisYear?: number;
    planProgress?: number | null;
  }>;
  failingDevices: Array<{
    equipmentId: number; label: string; serialNumber: string; departmentNameAr: string;
    departmentNameEn: string; failures: number; lastFailedAtUtc: string;
  }>;
  generatedAtUtc: string;
}

export interface EquipmentQuery {
  departmentId?: number | null;
  search?: string;
  state?: string;
  page?: number;
  pageSize?: number;
}

export interface UserQuery {
  departmentId?: number | null;
  search?: string;
  page?: number;
  pageSize?: number;
}

export const api = {
  // ---- demo ----
  /** Anonymous: the sign-in page asks before anyone is signed in. */
  demo: () => request<DemoInfo>('/demo', { skipAuthRedirect: true }),
  /** The organisation as this deployment names it; anonymous, like the demo flag. */
  meta: () => request<OrgMeta>('/meta', { skipAuthRedirect: true }),

  // ---- auth ----
  login: (username: string, password: string) =>
    request<LoginResponse>('/auth/login', {
      method: 'POST',
      body: { username, password },
      skipAuthRedirect: true
    }),
  me: () => request<SessionUser>('/auth/me'),
  changePassword: (payload: ChangePasswordRequest) =>
    request<{ accessToken: string }>('/auth/change-password', { method: 'POST', body: payload }),
  changeEmail: (payload: { currentPassword: string; newEmail: string }) =>
    request<{ user: SessionUser; accessToken: string | null }>('/auth/change-email', {
      method: 'POST',
      body: payload
    }),

  // ---- equipment ----
  /** The rule behind the queue: how many days before its due date a device is listed. */
  equipmentRules: () => request<{ dueSoonWindowDays: number }>('/equipment/rules'),
  listEquipment: (params: EquipmentQuery) =>
    request<Paged<Equipment>>(`/equipment${query({ ...params })}`),
  getEquipment: (id: number) => request<Equipment>(`/equipment/${id}`),
  createEquipment: (payload: CreateEquipmentRequest) =>
    request<Equipment>('/equipment', { method: 'POST', body: payload }),
  updateEquipment: (id: number, payload: UpdateEquipmentRequest) =>
    request<Equipment>(`/equipment/${id}`, { method: 'PUT', body: payload }),
  deleteEquipment: (id: number) => request<void>(`/equipment/${id}`, { method: 'DELETE' }),
  uploadImage: (id: number, file: File) => {
    const form = new FormData();
    form.append('file', file);
    return request<Equipment>(`/equipment/${id}/image`, { method: 'POST', form });
  },
  getQr: (id: number) => request<QrPayload>(`/equipment/${id}/qr`),

  // Onboarding and safety: the register import, and backups you can take and put back yourself.
  importInventory: (file: File, mode: 'register' | 'fill' = 'register') => {
    const form = new FormData();
    form.append('file', file);
    return request<ImportResultPayload>(`/import/inventory${query({ mode })}`, { method: 'POST', form });
  },
  listBackups: () => request<BackupFilePayload[]>('/backup'),
  runBackup: () => request<{ fileName: string; bytes: number; counts: Record<string, number> }>('/backup/run', { method: 'POST' }),
  downloadBackup: (name: string) => fetchBlob(`/backup/${encodeURIComponent(name)}`),
  restoreBackup: (name: string, replace: boolean, allowShrink = false) =>
    request<{ restored: boolean; counts: Record<string, number> }>(
      `/backup/restore/${encodeURIComponent(name)}${query({ replace, allowShrink })}`,
      { method: 'POST' }
    ),
  getQrImage: (id: number) => fetchBlob(`/equipment/${id}/qr.png`),

  // Paper: the two official forms and the annual plan are documents, not screens, so they come
  // back as files the browser saves.
  printRegister: (issueDate?: string, year?: number | null, month?: number | null) =>
    fetchBlob(`/printables/register${query({ issueDate, year: year ?? undefined, month: month ?? undefined })}`),
  printAnnualPlan: (year?: number, month?: number | null) =>
    fetchBlob(`/printables/annual-plan${query({ year, month: month ?? undefined })}`),
  // How many devices the paper would carry for this period, asked before offering the sheet.
  printCount: (year?: number | null, month?: number | null) =>
    request<{ count: number }>(`/printables/count${query({ year: year ?? undefined, month: month ?? undefined })}`),

  getReport: (year?: number) => request<ReportPayload>(`/reports${query({ year })}`),
  getPaperYears: () => request<{ years: number[]; defaultYear: number }>(`/reports/years`),
  listReferenceStandards: () => request<ReferenceStandard[]>(`/reference-standards`),
  saveReferenceStandard: (body: Record<string, unknown>, id?: number) =>
    request<ReferenceStandard>(id ? `/reference-standards/${id}` : `/reference-standards`, {
      method: id ? 'PUT' : 'POST',
      body
    }),
  getPeriod: (from: string, to: string) => request<PeriodPayload>(`/reports/period${query({ from, to })}`),
  exportPeriod: (from: string, to: string, format: 'pdf' | 'xlsx') =>
    fetchBlob(`/reports/period/export${query({ from, to, format })}`),

  // ---- inspections ----
  listInspections: (params: { equipmentId?: number; departmentId?: number; search?: string; result?: string; mine?: boolean; page?: number; pageSize?: number }) =>
    request<Paged<Inspection>>(`/inspections${query({ ...params })}`),
  getInspection: (id: number) => request<Inspection>(`/inspections/${id}`),
  getInspectionByCertificate: (certificateNumber: string) =>
    request<Inspection>(`/inspections/certificate/${encodeURIComponent(certificateNumber)}`),
  inspectionStats: () => request<InspectionStats>('/inspections/stats'),
  getCertificatePdf: (id: number) => fetchBlob(`/inspections/${id}/certificate.pdf`),
  getDeviceRecordPdf: (id: number) => fetchBlob(`/equipment/${id}/record.pdf`),
  /** One of the lab's three certificate forms, printed blank for this device. */
  deviceFormPdf: (id: number, form: 'accredited' | 'unaccredited' | 'internal') =>
    fetchBlob(`/equipment/${id}/form.pdf?form=${form}`),
  /** The lab's own form for this job, printed from the template it was issued under. */
  inspectionFormPdf: (id: number) => fetchBlob(`/inspections/${id}/form.pdf`),
  /** Records which form an already-issued certificate printed on. */
  setInspectionForm: (id: number, code: string) =>
    request<Inspection>(`/inspections/${id}/form`, { method: 'POST', body: { code } }),
  exportInspections: (params: { equipmentId?: number; departmentId?: number; search?: string; result?: string; format: 'xlsx' | 'pdf' }) =>
    fetchBlob(`/inspections/export${query({ ...params })}`),
  createInspection: (payload: CreateInspectionRequest) =>
    request<Inspection>('/inspections', { method: 'POST', body: payload }),

  // ---- faults ----
  listFaults: (params: { equipmentId?: number; departmentId?: number; status?: string; page?: number; pageSize?: number }) =>
    request<Paged<Fault>>(`/faults${query({ ...params })}`),
  createFault: (payload: CreateFaultRequest) => request<Fault>('/faults', { method: 'POST', body: payload }),
  closeFault: (id: number, payload: CloseFaultRequest) =>
    request<Fault>(`/faults/${id}/close`, { method: 'POST', body: payload }),

  // ---- dashboard ----
  listAudit: (params: { search?: string; entity?: string; action?: string; page?: number; pageSize?: number }) =>
    request<Paged<AuditEntry>>(`/audit${query({ ...params })}`),
  auditBatch: (batchId: string) => request<AuditEntry[]>(`/audit/batch/${encodeURIComponent(batchId)}`),

  voidInspection: (id: number, reason: string) =>
    request<Inspection>(`/inspections/${id}/void`, { method: 'POST', body: { reason } }),

  dashboard: () => request<Dashboard>('/dashboard'),

  // ---- departments ----
  listDeviceTypes: () => request<DeviceType[]>('/device-types'),
  getLabProfile: () => request<LabProfile>('/settings/lab'),
  setLabProfile: (payload: LabProfile) =>
    request<LabProfile>('/settings/lab', { method: 'PUT', body: payload }),
  listCertificateTemplates: () => request<CertificateTemplate[]>('/certificate-templates'),
  setDeviceType: (payload: { name: string; acceptancePercentFs: number | null; englishName: string | null }) =>
    request<DeviceType>('/device-types', { method: 'PUT', body: payload }),

  listDepartments: (includeArchived = false) =>
    request<Department[]>(`/departments${includeArchived ? '?includeArchived=true' : ''}`),
  archiveDepartment: (id: number) => request<void>(`/departments/${id}/archive`, { method: 'POST' }),
  restoreDepartment: (id: number) => request<void>(`/departments/${id}/restore`, { method: 'POST' }),
  getDepartment: (id: number) => request<Department>(`/departments/${id}`),
  createDepartment: (payload: CreateDepartmentRequest) =>
    request<Department>('/departments', { method: 'POST', body: payload }),
  updateDepartment: (id: number, payload: UpdateDepartmentRequest) =>
    request<Department>(`/departments/${id}`, { method: 'PUT', body: payload }),
  deactivateDepartment: (id: number) => request<void>(`/departments/${id}`, { method: 'DELETE' }),

  // ---- users (admin only) ----
  listUsers: (params: UserQuery) => request<Paged<User>>(`/users${query({ ...params })}`),
  getUser: (id: number) => request<User>(`/users/${id}`),
  getUserProfile: (id: number) => request<UserProfile>(`/users/${id}/profile`),
  addComplaint: (id: number, payload: { title: string; details: string }) =>
    request<Complaint>(`/users/${id}/complaints`, { method: 'POST', body: payload }),
  resolveComplaint: (id: number, complaintId: number, payload: { resolution: string }) =>
    request<Complaint>(`/users/${id}/complaints/${complaintId}/resolve`, { method: 'POST', body: payload }),
  createUser: (payload: CreateUserRequest) => request<User>('/users', { method: 'POST', body: payload }),
  updateUser: (id: number, payload: UpdateUserRequest) =>
    request<User>(`/users/${id}`, { method: 'PUT', body: payload }),
  resetUserPassword: (id: number, payload: ResetPasswordRequest) =>
    request<void>(`/users/${id}/reset-password`, { method: 'POST', body: payload })
};
