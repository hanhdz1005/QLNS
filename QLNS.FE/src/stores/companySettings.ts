import { reactive, ref, computed } from 'vue';
import { defineStore } from 'pinia';
import { OvertimeCompensationType, type WorkShiftDto, type SaveWorkShiftDto } from '@/types';
import {
  companySettingsApi,
  type UpdateCompanySettingApiDto,
} from '@/api/companySettings.api';
import type { LocaleSchema } from '@/locales/vi';

export type AppThemeId = 'classic_slate';

export interface ThemePreset {
  id: AppThemeId;
  nameKey: keyof LocaleSchema;
  descKey: keyof LocaleSchema;
  appBgClass: string;
  navbarBgClass: string;
  sidebarBgClass: string;
  sidebarHeaderClass: string;
  sidebarFooterClass: string;
  sidebarActiveClass: string;
  sidebarHoverClass: string;
  brandBadgeClass: string;
  brandSubtitleClass: string;
  previewSidebar: string;
  previewBg: string;
  previewAccent: string;
}

export interface CompanyPolicySettings {
  themeId: AppThemeId;
  // OT Policy
  defaultOtMode: OvertimeCompensationType;
  allowEmployeeChooseOtMode: boolean;
  allowApproverOverrideOtMode: boolean;
  maxMonthlyOtHours: number;
  hoursPerCompDay: number;
  weekdayMultiplier: number;
  weekendMultiplier: number;
  holidayMultiplier: number;
  customOtRates: number[];
  // Leave & Penalty Policy
  monthlyPaidLeaveDays: number;
  unpaidLeavePenaltyAmount: number;
  // Attendance Grace Policy
  lateGraceMinutes: number;
  // Legacy & shift-derived defaults for OT / payroll compatibility
  afternoonEnd: string;
  excludeSaturday: boolean;
  standardWorkingDays: number;
  includeOvertimePayInPayroll: boolean;
  includeInsuranceByDefault: boolean;
  includeTaxByDefault: boolean;
}

const DEFAULT_THEME: ThemePreset = {
  id: 'classic_slate',
  nameKey: 'l_theme_classic_slate_name',
  descKey: 'l_theme_classic_slate_desc',
  appBgClass: 'bg-slate-50',
  navbarBgClass: 'bg-white border-b border-slate-200/80',
  sidebarBgClass: 'bg-slate-900 text-slate-300',
  sidebarHeaderClass: 'border-slate-800 bg-slate-950/40',
  sidebarFooterClass: 'border-slate-800 bg-slate-950/20',
  sidebarActiveClass: 'bg-indigo-600 text-white shadow-md shadow-indigo-600/30',
  sidebarHoverClass: 'text-slate-400 hover:text-slate-100 hover:bg-slate-800/60',
  brandBadgeClass: 'bg-gradient-to-tr from-indigo-600 via-indigo-500 to-cyan-400 shadow-indigo-500/20',
  brandSubtitleClass: 'text-indigo-400',
  previewSidebar: 'bg-slate-900',
  previewBg: 'bg-slate-100',
  previewAccent: 'bg-indigo-600',
};

export const getDefaultCompanySettings = (): CompanyPolicySettings => ({
  themeId: 'classic_slate',
  defaultOtMode: OvertimeCompensationType.CompensatoryLeave,
  allowEmployeeChooseOtMode: false,
  allowApproverOverrideOtMode: true,
  maxMonthlyOtHours: 40,
  hoursPerCompDay: 8,
  weekdayMultiplier: 1.0,
  weekendMultiplier: 1.5,
  holidayMultiplier: 2.0,
  customOtRates: [],
  monthlyPaidLeaveDays: 1,
  unpaidLeavePenaltyAmount: 200000,
  lateGraceMinutes: 15,
  afternoonEnd: '17:30',
  excludeSaturday: true,
  standardWorkingDays: 22,
  includeOvertimePayInPayroll: true,
  includeInsuranceByDefault: true,
  includeTaxByDefault: true,
});

export const useCompanySettingsStore = defineStore('companySettings', () => {
  const settings = reactive<CompanyPolicySettings>(getDefaultCompanySettings());
  const shifts = ref<WorkShiftDto[]>([]);
  const loading = ref(false);
  const loaded = ref(false);

  const currentTheme = computed<ThemePreset>(() => DEFAULT_THEME);

  const fetchSettings = async () => {
    loading.value = true;
    try {
      const [settingRes, shiftRes] = await Promise.all([
        companySettingsApi.getSettings(),
        companySettingsApi.getShifts(),
      ]);
      if (settingRes.isSuccess && settingRes.data) {
        const d = settingRes.data;
        Object.assign(settings, {
          defaultOtMode: d.defaultOtMode,
          allowEmployeeChooseOtMode: d.allowEmployeeChooseOtMode,
          allowApproverOverrideOtMode: d.allowApproverOverrideOtMode,
          maxMonthlyOtHours: d.maxMonthlyOtHours,
          hoursPerCompDay: d.hoursPerCompDay,
          weekdayMultiplier: d.weekdayMultiplier,
          weekendMultiplier: d.weekendMultiplier,
          holidayMultiplier: d.holidayMultiplier,
          customOtRates: [...(d.customOtRates || [])],
          monthlyPaidLeaveDays: d.monthlyPaidLeaveDays,
          unpaidLeavePenaltyAmount: d.unpaidLeavePenaltyAmount,
          lateGraceMinutes: d.lateGraceMinutes,
        });
      }
      if (shiftRes.isSuccess && shiftRes.data) {
        shifts.value = shiftRes.data;
        const defShift = shiftRes.data.find((s) => s.isDefault) || shiftRes.data[0];
        if (defShift?.endTime) {
          settings.afternoonEnd = defShift.endTime.slice(0, 5);
        }
      }
      loaded.value = true;
    } catch {
      // keep defaults when unauthenticated
    } finally {
      loading.value = false;
    }
  };

  const savePartialSettings = async (partial: UpdateCompanySettingApiDto): Promise<boolean> => {
    const res = await companySettingsApi.updateSettings(partial);
    if (res.isSuccess && res.data) {
      const d = res.data;
      Object.assign(settings, {
        defaultOtMode: d.defaultOtMode,
        allowEmployeeChooseOtMode: d.allowEmployeeChooseOtMode,
        allowApproverOverrideOtMode: d.allowApproverOverrideOtMode,
        maxMonthlyOtHours: d.maxMonthlyOtHours,
        hoursPerCompDay: d.hoursPerCompDay,
        weekdayMultiplier: d.weekdayMultiplier,
        weekendMultiplier: d.weekendMultiplier,
        holidayMultiplier: d.holidayMultiplier,
        customOtRates: [...(d.customOtRates || [])],
        monthlyPaidLeaveDays: d.monthlyPaidLeaveDays,
        unpaidLeavePenaltyAmount: d.unpaidLeavePenaltyAmount,
        lateGraceMinutes: d.lateGraceMinutes,
      });
      return true;
    }
    return false;
  };

  const addShift = async (dto: SaveWorkShiftDto) => {
    const res = await companySettingsApi.addShift(dto);
    if (res.isSuccess) {
      await fetchSettings();
    }
    return res;
  };

  const updateShift = async (id: string, dto: SaveWorkShiftDto) => {
    const res = await companySettingsApi.updateShift(id, dto);
    if (res.isSuccess) {
      await fetchSettings();
    }
    return res;
  };

  const deleteShift = async (id: string) => {
    const res = await companySettingsApi.deleteShift(id);
    if (res.isSuccess) {
      await fetchSettings();
    }
    return res;
  };

  const resetDefaults = async () => {
    const defaults = getDefaultCompanySettings();
    await savePartialSettings({
      defaultOtMode: defaults.defaultOtMode,
      allowEmployeeChooseOtMode: defaults.allowEmployeeChooseOtMode,
      allowApproverOverrideOtMode: defaults.allowApproverOverrideOtMode,
      maxMonthlyOtHours: defaults.maxMonthlyOtHours,
      hoursPerCompDay: defaults.hoursPerCompDay,
      weekdayMultiplier: defaults.weekdayMultiplier,
      weekendMultiplier: defaults.weekendMultiplier,
      holidayMultiplier: defaults.holidayMultiplier,
      customOtRates: [],
      monthlyPaidLeaveDays: defaults.monthlyPaidLeaveDays,
      unpaidLeavePenaltyAmount: defaults.unpaidLeavePenaltyAmount,
      lateGraceMinutes: defaults.lateGraceMinutes,
    });
  };

  return {
    settings,
    shifts,
    loading,
    loaded,
    currentTheme,
    fetchSettings,
    savePartialSettings,
    addShift,
    updateShift,
    deleteShift,
    resetDefaults,
  };
});
