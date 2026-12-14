import type { Gender, EmployeeStatus } from './enums';

export interface EmployeeDto {
  id: string;
  code: string;
  fullName: string;
  dateOfBirth: string;
  gender: Gender;
  phoneNumber: string;
  email: string;
  address: string;
  departmentId: string;
  departmentName: string;
  positionId: string;
  positionName: string;
  joinDate: string;
  status: EmployeeStatus;
  createDate?: string;
  updatedDate?: string;

  citizenId?: string;
  citizenIdIssueDate?: string;
  citizenIdIssuePlace?: string;
  taxCode?: string;
  socialInsuranceNumber?: string;
  dependentsCount: number;

  bankAccountNumber?: string;
  bankName?: string;
  bankBranch?: string;

  emergencyContactName?: string;
  emergencyContactPhone?: string;
  emergencyContactRelationship?: string;

  managerId?: string;
  managerName?: string;

  workShiftId?: string;
  workShiftName?: string;
  workShiftStart?: string;
  workShiftEnd?: string;
}

export interface AddEmployeeDto {
  fullName: string;
  dateOfBirth: string;
  gender: Gender;
  phoneNumber: string;
  email: string;
  address: string;
  departmentId: string;
  positionId: string;
  joinDate: string;
  status: EmployeeStatus;

  citizenId?: string;
  citizenIdIssueDate?: string;
  citizenIdIssuePlace?: string;
  taxCode?: string;
  socialInsuranceNumber?: string;
  dependentsCount?: number;

  bankAccountNumber?: string;
  bankName?: string;
  bankBranch?: string;

  emergencyContactName?: string;
  emergencyContactPhone?: string;
  emergencyContactRelationship?: string;

  managerId?: string;
  workShiftId?: string;
}

export interface WorkShiftDto {
  id: string;
  name: string;
  startTime: string;
  endTime: string;
  breakMinutes: number;
  isDefault: boolean;
  employeeCount: number;
}

export interface SaveWorkShiftDto {
  name: string;
  startTime: string;
  endTime: string;
  breakMinutes: number;
  isDefault: boolean;
}

export interface ExcelImportResultDto {
  importedCount: number;
  skippedCount: number;
  errors: string[];
}

export interface DepartmentDto {
  id: string;
  departmentName: string;
  code?: string;
  description?: string;
  createDate?: string;
  managerEmployeeId?: string | null;
  managerEmployeeName?: string | null;
  employeeCount?: number;
}

export interface AddDepartmentDto {
  departmentName: string;
  description?: string;
  managerEmployeeId?: string | null;
}

export interface PositionDto {
  id: string;
  positionName: string;
  baseSalary: number;
  description?: string;
  isSystemDefault?: boolean;
}

export interface AddPositionDto {
  positionName: string;
  baseSalary: number;
  description?: string;
}
