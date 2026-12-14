import apiClient from './client';
import type { ApiResponse, WorkShiftDto, SaveWorkShiftDto } from '@/types';
import type { OvertimeCompensationType } from '@/types';

export interface CompanySettingApiDto {
  id: string;
  defaultOtMode: OvertimeCompensationType;
  allowEmployeeChooseOtMode: boolean;
  allowApproverOverrideOtMode: boolean;
  maxMonthlyOtHours: number;
  hoursPerCompDay: number;
  weekdayMultiplier: number;
  weekendMultiplier: number;
  holidayMultiplier: number;
  customOtRates: number[];
  monthlyPaidLeaveDays: number;
  unpaidLeavePenaltyAmount: number;
  lateGraceMinutes: number;
  updatedAt?: string;
}

export type UpdateCompanySettingApiDto = Partial<Omit<CompanySettingApiDto, 'id' | 'updatedAt'>>;

export const companySettingsApi = {
  getSettings: async (): Promise<ApiResponse<CompanySettingApiDto>> => {
    const res = await apiClient.get<ApiResponse<CompanySettingApiDto>>('/CompanySettings');
    return res.data;
  },

  updateSettings: async (
    dto: UpdateCompanySettingApiDto
  ): Promise<ApiResponse<CompanySettingApiDto>> => {
    const res = await apiClient.put<ApiResponse<CompanySettingApiDto>>('/CompanySettings', dto);
    return res.data;
  },

  getShifts: async (): Promise<ApiResponse<WorkShiftDto[]>> => {
    const res = await apiClient.get<ApiResponse<WorkShiftDto[]>>('/CompanySettings/shifts');
    return res.data;
  },

  addShift: async (dto: SaveWorkShiftDto): Promise<ApiResponse<WorkShiftDto>> => {
    const res = await apiClient.post<ApiResponse<WorkShiftDto>>('/CompanySettings/shifts', dto);
    return res.data;
  },

  updateShift: async (id: string, dto: SaveWorkShiftDto): Promise<ApiResponse<WorkShiftDto>> => {
    const res = await apiClient.put<ApiResponse<WorkShiftDto>>(
      `/CompanySettings/shifts/${id}`,
      dto
    );
    return res.data;
  },

  deleteShift: async (id: string): Promise<ApiResponse<boolean>> => {
    const res = await apiClient.delete<ApiResponse<boolean>>(`/CompanySettings/shifts/${id}`);
    return res.data;
  },
};
