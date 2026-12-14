<script setup lang="ts">
import { ref, reactive, computed, onMounted, watch } from 'vue';
import { useAuthStore } from '@/stores/auth';
import { useToastStore } from '@/stores/toast';
import { useCompanySettingsStore, type CompanyPolicySettings } from '@/stores/companySettings';
import type { UpdateCompanySettingApiDto } from '@/api/companySettings.api';
import { useI18n } from '@/locales';
import CompanyOtSettingsTab from './settings/components/CompanyOtSettingsTab.vue';
import CompanyWorkShiftsSection from './settings/components/CompanyWorkShiftsSection.vue';
import ConfirmModal from '@/components/ConfirmModal.vue';
import {
  Settings,
  ShieldCheck,
  CheckCircle2,
  RotateCcw,
  CalendarOff,
  Clock,
} from 'lucide-vue-next';

const authStore = useAuthStore();
const toastStore = useToastStore();
const settingsStore = useCompanySettingsStore();
const { t } = useI18n();

const canEditPolicy = computed(() => authStore.canManageRolesAndPositions);

const form = reactive<CompanyPolicySettings>({
  ...settingsStore.settings,
  customOtRates: [...(settingsStore.settings.customOtRates || [])],
});

const syncFormFromStore = () => {
  Object.assign(form, {
    ...settingsStore.settings,
    customOtRates: [...(settingsStore.settings.customOtRates || [])],
  });
};

watch(
  () => ({
    ...settingsStore.settings,
    customOtRates: [...(settingsStore.settings.customOtRates || [])],
  }),
  () => syncFormFromStore(),
  { deep: true }
);

onMounted(async () => {
  await settingsStore.fetchSettings();
  syncFormFromStore();
});

const isOtDirty = computed(() => {
  const s = settingsStore.settings;
  return (
    form.defaultOtMode !== s.defaultOtMode ||
    form.allowEmployeeChooseOtMode !== s.allowEmployeeChooseOtMode ||
    form.allowApproverOverrideOtMode !== s.allowApproverOverrideOtMode ||
    Number(form.maxMonthlyOtHours) !== Number(s.maxMonthlyOtHours) ||
    Number(form.hoursPerCompDay) !== Number(s.hoursPerCompDay) ||
    Number(form.weekdayMultiplier) !== Number(s.weekdayMultiplier) ||
    Number(form.weekendMultiplier) !== Number(s.weekendMultiplier) ||
    Number(form.holidayMultiplier) !== Number(s.holidayMultiplier) ||
    JSON.stringify(form.customOtRates || []) !== JSON.stringify(s.customOtRates || [])
  );
});

const isLeaveDirty = computed(() => {
  const s = settingsStore.settings;
  return (
    Number(form.monthlyPaidLeaveDays) !== Number(s.monthlyPaidLeaveDays) ||
    Number(form.unpaidLeavePenaltyAmount) !== Number(s.unpaidLeavePenaltyAmount)
  );
});

const isGraceDirty = computed(
  () => Number(form.lateGraceMinutes) !== Number(settingsStore.settings.lateGraceMinutes)
);

// Per-section confirm modal
const showConfirmModal = ref(false);
const savingSection = ref(false);
const pendingPayload = ref<UpdateCompanySettingApiDto | null>(null);

const requestSectionSave = (section: 'ot' | 'leave' | 'grace') => {
  if (!canEditPolicy.value) return;
  if (section === 'ot') {
    pendingPayload.value = {
      defaultOtMode: form.defaultOtMode,
      allowEmployeeChooseOtMode: form.allowEmployeeChooseOtMode,
      allowApproverOverrideOtMode: form.allowApproverOverrideOtMode,
      maxMonthlyOtHours: form.maxMonthlyOtHours,
      hoursPerCompDay: form.hoursPerCompDay,
      weekdayMultiplier: form.weekdayMultiplier,
      weekendMultiplier: form.weekendMultiplier,
      holidayMultiplier: form.holidayMultiplier,
      customOtRates: [...(form.customOtRates || [])],
    };
  } else if (section === 'leave') {
    pendingPayload.value = {
      monthlyPaidLeaveDays: form.monthlyPaidLeaveDays,
      unpaidLeavePenaltyAmount: form.unpaidLeavePenaltyAmount,
    };
  } else {
    pendingPayload.value = {
      lateGraceMinutes: form.lateGraceMinutes,
    };
  }
  showConfirmModal.value = true;
};

const confirmSaveSection = async () => {
  if (!pendingPayload.value) return;
  savingSection.value = true;
  try {
    const ok = await settingsStore.savePartialSettings(pendingPayload.value);
    if (ok) {
      toastStore.success(t('t_settings_saved'));
      showConfirmModal.value = false;
      pendingPayload.value = null;
    }
  } catch (err: unknown) {
    const msg =
      (err as { response?: { data?: { message?: string } } })?.response?.data?.message ||
      t('e_save_failed');
    toastStore.error(msg);
  } finally {
    savingSection.value = false;
  }
};

const resetSection = (section: 'ot' | 'leave' | 'grace') => {
  const s = settingsStore.settings;
  if (section === 'ot') {
    form.defaultOtMode = s.defaultOtMode;
    form.allowEmployeeChooseOtMode = s.allowEmployeeChooseOtMode;
    form.allowApproverOverrideOtMode = s.allowApproverOverrideOtMode;
    form.maxMonthlyOtHours = s.maxMonthlyOtHours;
    form.hoursPerCompDay = s.hoursPerCompDay;
    form.weekdayMultiplier = s.weekdayMultiplier;
    form.weekendMultiplier = s.weekendMultiplier;
    form.holidayMultiplier = s.holidayMultiplier;
    form.customOtRates = [...(s.customOtRates || [])];
  } else if (section === 'leave') {
    form.monthlyPaidLeaveDays = s.monthlyPaidLeaveDays;
    form.unpaidLeavePenaltyAmount = s.unpaidLeavePenaltyAmount;
  } else {
    form.lateGraceMinutes = s.lateGraceMinutes;
  }
};
</script>

<template>
  <div class="space-y-5">
    <!-- Top Header -->
    <div class="bg-white rounded-2xl border border-slate-200/80 p-4 sm:p-5 shadow-2xs flex items-start gap-3">
      <div class="w-10 h-10 rounded-xl bg-indigo-600 text-white flex items-center justify-center shrink-0 shadow-sm shadow-indigo-500/25">
        <Settings class="w-5 h-5" />
      </div>
      <div>
        <h1 class="text-base sm:text-lg font-bold text-slate-900">
          {{ t('l_settings_page_title') }}
        </h1>
        <p class="text-xs text-slate-500 mt-0.5">
          {{ t('l_settings_page_subtitle') }}
        </p>
      </div>
    </div>

    <!-- Read-only notice -->
    <div
      v-if="!canEditPolicy"
      class="p-3.5 rounded-xl bg-amber-50 border border-amber-200/80 flex items-center gap-2.5 text-xs text-amber-800"
    >
      <ShieldCheck class="w-4 h-4 text-amber-600 shrink-0" />
      <span>{{ t('l_readonly_policy_notice') }}</span>
    </div>

    <!-- Section 1: Overtime (OT) Policy (all OT settings preserved, single page) -->
    <div class="space-y-2.5">
      <CompanyOtSettingsTab :form="form" :can-edit-policy="canEditPolicy" />

      <div
        v-if="canEditPolicy && isOtDirty"
        class="p-3.5 rounded-2xl bg-indigo-50 border border-indigo-200 flex flex-wrap items-center justify-between gap-3"
      >
        <span class="text-xs font-semibold text-indigo-900">{{ t('l_unsaved_changes_badge') }}</span>
        <div class="flex items-center gap-2">
          <button
            type="button"
            @click="resetSection('ot')"
            class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-semibold text-slate-700 bg-white border border-slate-200 hover:bg-slate-50"
          >
            <RotateCcw class="w-3.5 h-3.5" />
            {{ t('b_cancel') }}
          </button>
          <button
            type="button"
            @click="requestSectionSave('ot')"
            class="inline-flex items-center gap-1.5 px-4 py-1.5 rounded-xl text-xs font-semibold text-white bg-indigo-600 hover:bg-indigo-700 shadow-xs"
          >
            <CheckCircle2 class="w-3.5 h-3.5" />
            {{ t('b_confirm_update_setting') }}
          </button>
        </div>
      </div>
    </div>

    <!-- Section 2: Monthly Paid Leave Quota & Unpaid Leave Penalty -->
    <div class="bg-white rounded-2xl border border-slate-200/80 p-5 shadow-2xs space-y-4">
      <div class="flex items-start justify-between gap-3">
        <div>
          <h2 class="text-sm sm:text-base font-bold text-slate-900 flex items-center gap-2">
            <CalendarOff class="w-4 h-4 text-indigo-600" />
            {{ t('l_policy_leave_penalty_title') }}
          </h2>
          <p class="text-xs text-slate-500 mt-0.5">{{ t('l_policy_leave_penalty_desc') }}</p>
        </div>
      </div>

      <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div class="p-4 rounded-xl bg-slate-50 border border-slate-200/80 space-y-1.5">
          <label class="block text-xs font-bold text-slate-700">
            {{ t('l_policy_monthly_paid_leave') }}
          </label>
          <input
            v-model.number="form.monthlyPaidLeaveDays"
            :disabled="!canEditPolicy"
            type="number"
            min="0"
            max="15"
            step="0.5"
            class="w-full px-3.5 py-2 bg-white border border-slate-200 rounded-xl text-xs font-mono font-bold text-indigo-700"
          />
          <p class="text-[11px] text-slate-500">{{ t('l_policy_monthly_paid_leave_hint') }}</p>
        </div>

        <div class="p-4 rounded-xl bg-slate-50 border border-slate-200/80 space-y-1.5">
          <label class="block text-xs font-bold text-slate-700">
            {{ t('l_policy_unpaid_leave_penalty') }}
          </label>
          <input
            v-model.number="form.unpaidLeavePenaltyAmount"
            :disabled="!canEditPolicy"
            type="number"
            min="0"
            step="10000"
            class="w-full px-3.5 py-2 bg-white border border-slate-200 rounded-xl text-xs font-mono font-bold text-rose-700"
          />
          <p class="text-[11px] text-slate-500">{{ t('l_policy_unpaid_leave_penalty_hint') }}</p>
        </div>
      </div>

      <div
        v-if="canEditPolicy && isLeaveDirty"
        class="p-3 rounded-xl bg-indigo-50 border border-indigo-200 flex flex-wrap items-center justify-between gap-3"
      >
        <span class="text-xs font-semibold text-indigo-900">{{ t('l_unsaved_changes_badge') }}</span>
        <div class="flex items-center gap-2">
          <button
            type="button"
            @click="resetSection('leave')"
            class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-semibold text-slate-700 bg-white border border-slate-200 hover:bg-slate-50"
          >
            <RotateCcw class="w-3.5 h-3.5" />
            {{ t('b_cancel') }}
          </button>
          <button
            type="button"
            @click="requestSectionSave('leave')"
            class="inline-flex items-center gap-1.5 px-4 py-1.5 rounded-xl text-xs font-semibold text-white bg-indigo-600 hover:bg-indigo-700 shadow-xs"
          >
            <CheckCircle2 class="w-3.5 h-3.5" />
            {{ t('b_confirm_update_setting') }}
          </button>
        </div>
      </div>
    </div>

    <!-- Section 3: Attendance Late Grace Minutes & Work Shifts -->
    <div class="bg-white rounded-2xl border border-slate-200/80 p-5 shadow-2xs space-y-4">
      <div>
        <h2 class="text-sm sm:text-base font-bold text-slate-900 flex items-center gap-2">
          <Clock class="w-4 h-4 text-indigo-600" />
          {{ t('l_policy_attendance_grace_title') }}
        </h2>
        <p class="text-xs text-slate-500 mt-0.5">{{ t('l_policy_attendance_grace_desc') }}</p>
      </div>

      <div class="max-w-lg p-4 rounded-xl bg-slate-50 border border-slate-200/80 space-y-1.5">
        <label class="block text-xs font-bold text-slate-700">
          {{ t('l_policy_late_grace_minutes') }}
        </label>
        <input
          v-model.number="form.lateGraceMinutes"
          :disabled="!canEditPolicy"
          type="number"
          min="0"
          max="120"
          class="w-full px-3.5 py-2 bg-white border border-slate-200 rounded-xl text-xs font-mono font-bold text-amber-700"
        />
        <p class="text-[11px] text-slate-500">{{ t('l_policy_late_grace_example') }}</p>
      </div>

      <div
        v-if="canEditPolicy && isGraceDirty"
        class="p-3 rounded-xl bg-indigo-50 border border-indigo-200 flex flex-wrap items-center justify-between gap-3"
      >
        <span class="text-xs font-semibold text-indigo-900">{{ t('l_unsaved_changes_badge') }}</span>
        <div class="flex items-center gap-2">
          <button
            type="button"
            @click="resetSection('grace')"
            class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-semibold text-slate-700 bg-white border border-slate-200 hover:bg-slate-50"
          >
            <RotateCcw class="w-3.5 h-3.5" />
            {{ t('b_cancel') }}
          </button>
          <button
            type="button"
            @click="requestSectionSave('grace')"
            class="inline-flex items-center gap-1.5 px-4 py-1.5 rounded-xl text-xs font-semibold text-white bg-indigo-600 hover:bg-indigo-700 shadow-xs"
          >
            <CheckCircle2 class="w-3.5 h-3.5" />
            {{ t('b_confirm_update_setting') }}
          </button>
        </div>
      </div>

      <!-- Work Shifts Manager -->
      <CompanyWorkShiftsSection :can-edit-policy="canEditPolicy" />
    </div>

    <ConfirmModal
      v-model="showConfirmModal"
      :title="t('l_confirm_update_setting_title')"
      :message="t('l_confirm_update_setting_msg')"
      :loading="savingSection"
      @confirm="confirmSaveSection"
    />
  </div>
</template>
