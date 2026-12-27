// Types mirroring the OpenAPI document at https://miyar.runasp.net/openapi/v1.json.
// Enums are serialized as strings (JsonStringEnumConverter) and integers as JSON numbers.

export type CalibrationState = 'InService' | 'DueSoon' | 'Overdue' | 'OutOfService' | 'NotRecorded';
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
  deviceType?: string | null;
  modelType?: string | null;
  manufacture?: string | null;
  resolution?: string | null;
  referenceStandardName?: string | null;
  referenceStandardCertificate?: string | null;
  referenceStandardDueAtUtc?: string | null;
  acceptancePercentFs?: number | null;
  currentCertificateNumber?: string | null;
  currentCertificateVerifyUrl?: string | null;
  // ---- the old system's البيانات الأساسية screen ----
  deviceCode?: string | null;
  classificationCode?: string | null;
  activityCode?: string | null;
  rankCode?: string | null;
  centreCode?: string | null;
  responsibleName?: string | null;
  responsibleRegisterNumber?: string | null;
  calibrationLocation?: string | null;
  calibrationLocation2?: string | null;
  calibrationWeek?: number | null;
  calibrationYear?: number | null;
  calibrationWeek2?: number | null;
  calibrationYear2?: number | null;
  lastCalibrationDate?: string | null;
  lastCalibrationDate2?: string | null;
  lastReportDate?: string | null;
  purchaseDate?: string | null;
  serviceStartDate?: string | null;
  repairCode?: string | null;
  repairState?: string | null;
  calibratingEngineer?: string | null;
  supplierName?: string | null;
  itemName?: string | null;
  notes?: string | null;
  workshop?: string | null;
  acceptanceCriteria?: string | null;
}

export interface CertificateTemplateSlot {
  slot: number;
  role: string;
  position?: string | null;
}

export interface CertificateTemplate {
  code: string;
  name: string;
  accreditationBody?: string | null;
  accreditationNumber?: string | null;
  requiresTwoRuns: boolean;
  requiresDrift: boolean;
  requiresUncertaintyBudget: boolean;
  environmentMode: number;
  toleranceBasis: string;
  defaultProcedure?: string | null;
  signatures: CertificateTemplateSlot[];
}

/** A lab's reference standard as a record of its own, with its own certificate and calibrator. */
export interface ReferenceStandard {
  id: number;
  name: string;
  description: string | null;
  modelType: string | null;
  serialNumber: string | null;
  range: string | null;
  resolution: string | null;
  uncertainty: number | null;
  uncertaintyUnit: string | null;
  accuracy: number | null;
  accuracyUnit: string | null;
  certificateNumber: string | null;
  certificateIssuedAtUtc: string | null;
  certificateDueAtUtc: string | null;
  calibratedBy: string | null;
  calibratorAccreditation: string | null;
  equipmentId: number | null;
  departmentId: number | null;
  departmentNameAr: string | null;
  isArchived: boolean;
}

export interface DeviceType {
  name: string;
  displayName: string;
  deviceCount: number;
  acceptancePercentFs?: number | null;
  englishName?: string | null;
}

export interface Department {
  id: number;
  nameAr: string;
  nameEn: string;
  code: string;
  isActive: boolean;
  isArchived: boolean;
  archivedAtUtc?: string | null;
  equipmentCount: number;
  userCount: number;
  referenceStandardName?: string | null;
  referenceStandardCertificate?: string | null;
  referenceStandardDueAtUtc?: string | null;
}

export interface User {
  id: number;
  fullName: string;
  username: string;
  email: string | null;
  role: Role;
  roleAr: string;
  roleEn: string;
  departmentId: number | null;
  departmentNameAr: string | null;
  departmentNameEn: string | null;
  isActive: boolean;
  lastLoginAtUtc: string | null;
  address: string | null;
  hireYear: number | null;
  complaintCount: number;
  openComplaintCount: number;
  hasComplaints: boolean;
}

export interface Complaint {
  id: number;
  title: string;
  details: string;
  reportedAtUtc: string;
  reportedBy: string | null;
  isResolved: boolean;
  resolvedAtUtc: string | null;
  resolution: string | null;
}

export interface UserProfile {
  user: User;
  complaints: Complaint[];
}

export interface SessionUser {
  userId: number;
  fullName: string;
  username: string;
  email: string | null;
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
  acceptancePercentFs?: number | null;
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
  acceptancePercentFs?: number | null;
  referenceStandardName?: string | null;
  referenceStandardCertificate?: string | null;
  referenceStandardDueAtUtc?: string | null;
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
  referenceStandardName?: string | null;
  referenceStandardCertificate?: string | null;
  referenceStandardDueAtUtc?: string | null;
}

export interface CreateUserRequest {
  fullName: string;
  username: string;
  password: string;
  role: Role;
  departmentId: number | null;
  address?: string | null;
  hireYear?: number | null;
}

export interface UpdateUserRequest {
  fullName: string;
  username: string;
  role: Role;
  departmentId: number | null;
  isActive: boolean;
  address?: string | null;
  hireYear?: number | null;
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
  certificateTemplateCode?: string | null;
  certificateForm?: 'accredited' | 'unaccredited' | 'internal' | null;
  // Cancelled: the row stays, its number is never reissued, and it counts for nothing.
  isVoided?: boolean;
  voidedAtUtc?: string | null;
  voidedByName?: string | null;
  voidReason?: string | null;
}

export interface CreateReadingRequest {
  point: string;
  referenceValue?: number | null;
  measuredValue?: number | null;
  tolerance?: number | null;
  unit?: string | null;
  /** The device's acceptance percentage when that is where the limit came from. */
  acceptancePercent?: number | null;
  /** The second run (M2), on the forms that take two runs per point. */
  measuredValue2?: number | null;
  /** What the reference standard read at this nominal point. */
  standardValue?: number | null;
}

export interface CreateSignatureRequest {
  slot: number;
  role?: string | null;
  position?: string | null;
  name?: string | null;
}

export interface CreateInspectionRequest {
  equipmentId: number;
  inspectedAtUtc?: string | null;
  passed: boolean;
  validityDays?: number | null;
  notes?: string | null;
  referenceStandardName?: string | null;
  referenceStandardCertificate?: string | null;
  referenceStandardDueAtUtc?: string | null;
  procedureRef?: string | null;
  temperatureC?: number | null;
  humidityPercent?: number | null;
  uncertaintyValue?: number | null;
  uncertaintyUnit?: string | null;
  coverageFactor?: number | null;
  decisionRule?: string | null;
  approvedByName?: string | null;
  overrideReason?: string | null;
  readings?: CreateReadingRequest[] | null;
  certificateTemplateCode?: string | null;
  temperatureStartC?: number | null;
  temperatureEndC?: number | null;
  zeroBeforeM1?: number | null;
  zeroBeforeM2?: number | null;
  zeroAfterThirdRun?: number | null;
  referenceZeroDeviation?: number | null;
  previousCertificateNumber?: string | null;
  previousCertificateDateUtc?: string | null;
  signatures?: CreateSignatureRequest[] | null;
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
  complianceRate: number | null;
  notRecorded?: number;
  // Devices the plan gives a due date: the denominator behind the department's dates.
  planned?: number;
  // Calibrations recorded in the plan year: the numerator of the progress figure.
  executedInPlanYear?: number;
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
  complianceRate: number | null;
  notRecorded?: number;
  recordedEquipment?: number;
  dueThisWeek: number;
  departments: DepartmentBreakdown[];
  dueThisWeekList: DashboardDevice[];
  outOfServiceList: DashboardDevice[];
  recentInspections: Inspection[];
  inspections: InspectionStats;
  trend: MonthlyTrend[];
  // The lab's three sheets: the inventory, the plan, what has actually happened.
  planYear?: number;
  plannedTotal?: number;
  executedTotal?: number;
  planByMonth?: PlanMonth[];
  byType?: DeviceTypeCount[];
  planLoaded?: boolean;
  // How many days before its due date a device enters the queue: the rule printed on the page.
  dueSoonWindowDays?: number;
  // How much of the device record the register holds, per device and in total.
  recordFieldsPerDevice?: number;
  recordFieldsFilled?: number;
  recordFieldsPossible?: number;
  recordCompletenessPercent?: number | null;
}

export interface PlanMonth {
  month: number;
  planned: number;
  executed: number;
}

export interface DeviceTypeCount {
  deviceType: string;
  total: number;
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

export interface AuditEntry {
  id: number;
  atUtc: string;
  userEmail: string | null;
  entity: string;
  entityId: string | null;
  action: 'Added' | 'Modified' | 'Deleted' | string;
  summary: string;
  isBatch?: boolean;
  batchId?: string | null;
  itemCount?: number;
  subject?: string | null;
}

/** The laboratory's own identity, as it prints on every certificate. */
export interface LabProfile {
  nameAr?: string | null;
  nameEn?: string | null;
  addressAr?: string | null;
  addressEn?: string | null;
  telephones?: string | null;
  faxes?: string | null;
}
