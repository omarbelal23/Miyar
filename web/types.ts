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
