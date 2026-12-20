// Types mirroring the OpenAPI document at https://miyar.runasp.net/openapi/v1.json.
// Enums are serialized as strings (JsonStringEnumConverter) and integers as JSON numbers.

export type CalibrationState = 'InService' | 'DueSoon' | 'Overdue' | 'OutOfService';
export type Role = 'Admin' | 'User';

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages?: number;
}

export interface Equipment {
  id: number;
  label: string;
  partNumber: string;
  serialNumber: string;
  range: string;
  accuracy: string;
  imagePath: string | null;
  qrToken: string;
  departmentId: number;
  departmentNameAr: string;
  departmentNameEn: string;
  calibrationIntervalDays: number;
  lastCalibratedAtUtc: string | null;
  nextDueAtUtc: string | null;
  isOutOfService: boolean;
  state: CalibrationState;
  stateAr: string;
  stateEn: string;
  version: number;
  daysUntilDue: number | null;
}

export interface Department {
  id: number;
  nameAr: string;
  nameEn: string;
  code: string;
  isActive: boolean;
  equipmentCount: number;
  userCount: number;
}

export interface User {
  id: number;
  fullName: string;
  email: string;
  role: Role;
  roleAr: string;
  roleEn: string;
  departmentId: number | null;
  departmentNameAr: string | null;
  departmentNameEn: string | null;
  isActive: boolean;
  lastLoginAtUtc: string | null;
}

export interface SessionUser {
  userId: number;
  fullName: string;
  email: string;
  role: Role;
  roleAr: string;
  roleEn: string;
  departmentId: number | null;
  departmentNameAr: string | null;
  departmentNameEn: string | null;
}

export interface LoginResponse extends SessionUser {
  accessToken: string;
  expiresAtUtc: string;
}

export interface QrPayload {
  equipmentId: number;
  label: string;
  qrToken: string;
  scanUrl: string;
}

export interface CreateEquipmentRequest {
  label: string;
  partNumber: string;
  serialNumber: string;
  range: string;
  accuracy: string;
  departmentId: number | null;
  calibrationIntervalDays: number;
  lastCalibratedAtUtc: string | null;
}

export interface UpdateEquipmentRequest {
  label: string;
  partNumber: string;
  serialNumber: string;
  range: string;
  accuracy: string;
  calibrationIntervalDays: number;
  lastCalibratedAtUtc: string | null;
  /** The version this screen was showing. The API refuses the edit if the device moved on. */
  version?: number;
}

export interface CreateDepartmentRequest {
  nameAr: string;
  nameEn: string;
  code: string;
}

export interface UpdateDepartmentRequest {
  nameAr: string;
  nameEn: string;
  code: string;
  isActive: boolean;
}

export interface CreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  role: Role;
  departmentId: number | null;
}

export interface UpdateUserRequest {
  fullName: string;
  email: string;
  role: Role;
  departmentId: number | null;
  isActive: boolean;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface ResetPasswordRequest {
  newPassword: string;
}

// ---- inspections ----
export interface Inspection {
  id: number;
  equipmentId: number;
  equipmentLabel: string;
  equipmentSerial: string;
  equipmentRange: string;
  equipmentAccuracy: string;
  departmentId: number;
  departmentNameAr: string;
  departmentNameEn: string;
  inspectorName: string;
  inspectedAtUtc: string;
  passed: boolean;
  validityDays: number;
  nextDueAtUtc: string;
  notes: string | null;
  certificateNumber: string;
  deviceWasOutOfService: boolean;
  isCurrent: boolean;
  daysUntilDue: number;
}

export interface CreateInspectionRequest {
  equipmentId: number;
  inspectedAtUtc?: string | null;
  passed: boolean;
  validityDays?: number | null;
  notes?: string | null;
}

export interface InspectionStats {
  last30Days: number;
  passedLast30Days: number;
  failedLast30Days: number;
  devicesInspectedThisYear: number;
}

// ---- dashboard ----
export interface DepartmentBreakdown {
  departmentId: number;
  code: string;
  nameAr: string;
  nameEn: string;
  total: number;
  inService: number;
  dueSoon: number;
  overdue: number;
  outOfService: number;
  complianceRate: number;
}

export interface DashboardDevice {
  id: number;
  label: string;
  serialNumber: string;
  departmentNameAr: string;
  departmentNameEn: string;
  nextDueAtUtc: string | null;
  daysUntilDue: number | null;
  state: CalibrationState;
  stateAr: string;
  stateEn: string;
  isOutOfService: boolean;
}

export interface MonthlyTrend {
  month: string;
  passed: number;
  failed: number;
  total: number;
  passRate: number;
}

export interface Dashboard {
  totalEquipment: number;
  inService: number;
  dueSoon: number;
  overdue: number;
  outOfService: number;
  complianceRate: number;
  dueThisWeek: number;
  departments: DepartmentBreakdown[];
  dueThisWeekList: DashboardDevice[];
  outOfServiceList: DashboardDevice[];
  recentInspections: Inspection[];
  inspections: InspectionStats;
  trend: MonthlyTrend[];
}

// ---- faults ----
export type FaultSeverity = 'Low' | 'Medium' | 'High';

export interface Fault {
  id: number;
  equipmentId: number;
  equipmentLabel: string;
  equipmentSerial: string;
  departmentId: number;
  departmentNameAr: string;
  departmentNameEn: string;
  reportedByName: string;
  reportedAtUtc: string;
  description: string;
  severity: FaultSeverity;
  isClosed: boolean;
  closedAtUtc: string | null;
  closedByName: string | null;
  resolution: string | null;
  daysOpen: number;
}

export interface CreateFaultRequest {
  equipmentId: number;
  description: string;
  severity?: string;
}

export interface CloseFaultRequest {
  resolution?: string | null;
}

export interface SmtpSettings {
  host: string;
  port: number;
  security: 'None' | 'StartTls' | 'Ssl';
  userName: string | null;
  hasPassword: boolean;
  fromAddress: string;
  fromName: string;
  enabled: boolean;
  updatedAtUtc: string | null;
}

export interface UpdateSmtpSettingsRequest {
  host: string;
  port: number;
  security: 'None' | 'StartTls' | 'Ssl';
  userName: string | null;
  password: string | null;
  fromAddress: string;
  fromName: string;
  enabled: boolean;
}

export interface AuditEntry {
  id: number;
  atUtc: string;
  userEmail: string | null;
  entity: string;
  entityId: string | null;
  action: 'Added' | 'Modified' | 'Deleted' | string;
  summary: string;
}
