<script setup lang="ts">
import { ref } from 'vue';
import type { CompanyPolicySettings } from '@/stores/companySettings';
import { OvertimeCompensationType } from '@/types';
import { useToastStore } from '@/stores/toast';
import { useI18n } from '@/locales';
import { CheckCircle2, CalendarPlus, Award, DollarSign, Plus, X } from 'lucide-vue-next';

const props = defineProps<{
  form: CompanyPolicySettings;
  canEditPolicy: boolean;
}>();

const toastStore = useToastStore();
const { t } = useI18n();
const newCustomRate = ref<number | string>('');

const handleAddCustomRate = () => {
  if (!props.canEditPolicy) return;
  const val = Math.round(Number(newCustomRate.value));
  if (Number.isNaN(val) || val < 50 || val > 500) {
    toastStore.warning(t('e_ot_invalid_rate'));
    return;
  }
  const existing = props.form.customOtRates || [];
  if (![100, 150, 200].includes(val) && !existing.includes(val)) {
    props.form.customOtRates = [...existing, val].sort((a, b) => a - b);
  }
  newCustomRate.value = '';
};

const handleRemoveCustomRate = (rate: number) => {
  if (!props.canEditPolicy) return;
  props.form.customOtRates = (props.form.customOtRates || []).filter((r) => r !== rate);
};
</script>

<template>
  <div class="bg-white rounded-2xl border border-slate-200/80 p-5 shadow-2xs space-y-5">
    <div>
      <h2 class="text-sm sm:text-base font-bold text-slate-900">{{ t('l_policy_ot_section_title') }}</h2>
      <p class="text-xs text-slate-500 mt-0.5">{{ t('l_policy_ot_section_desc') }}</p>
    </div>

    <!-- Default OT Mode Cards -->
    <div>
      <label class="block text-xs font-bold text-slate-700 mb-2">
        {{ t('l_policy_default_ot_mode') }}
      </label>
      <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
        <button
          type="button"
          :disabled="!canEditPolicy"
          @click="form.defaultOtMode = OvertimeCompensationType.CompensatoryLeave"
          :class="[
            'p-4 rounded-xl border text-left transition-all flex flex-col justify-between gap-2 disabled:opacity-75',
            form.defaultOtMode === OvertimeCompensationType.CompensatoryLeave
              ? 'bg-emerald-50/80 border-emerald-500 ring-2 ring-emerald-500/20'
              : 'bg-slate-50/60 border-slate-200 hover:bg-slate-100',
          ]"
        >
          <div class="flex items-center justify-between">
            <div class="flex items-center gap-2 font-bold text-xs sm:text-sm text-emerald-800">
              <CalendarPlus class="w-4 h-4 text-emerald-600" />
              <span>{{ t('l_ot_comp_leave') }}</span>
            </div>
            <CheckCircle2
              v-if="form.defaultOtMode === OvertimeCompensationType.CompensatoryLeave"
              class="w-4 h-4 text-emerald-600"
            />
          </div>
          <p class="text-xs text-slate-600 leading-relaxed">{{ t('l_ot_comp_leave_desc') }}</p>
        </button>

        <button
          type="button"
          :disabled="!canEditPolicy"
          @click="form.defaultOtMode = OvertimeCompensationType.RecognitionOnly"
          :class="[
            'p-4 rounded-xl border text-left transition-all flex flex-col justify-between gap-2 disabled:opacity-75',
            form.defaultOtMode === OvertimeCompensationType.RecognitionOnly
              ? 'bg-indigo-50/80 border-indigo-500 ring-2 ring-indigo-500/20'
              : 'bg-slate-50/60 border-slate-200 hover:bg-slate-100',
          ]"
        >
          <div class="flex items-center justify-between">
            <div class="flex items-center gap-2 font-bold text-xs sm:text-sm text-indigo-800">
              <Award class="w-4 h-4 text-indigo-600" />
              <span>{{ t('l_ot_comp_recognition') }}</span>
            </div>
            <CheckCircle2
              v-if="form.defaultOtMode === OvertimeCompensationType.RecognitionOnly"
              class="w-4 h-4 text-indigo-600"
            />
          </div>
          <p class="text-xs text-slate-600 leading-relaxed">{{ t('l_ot_comp_recognition_desc') }}</p>
        </button>

        <button
          type="button"
          :disabled="!canEditPolicy"
          @click="form.defaultOtMode = OvertimeCompensationType.Paid"
          :class="[
            'p-4 rounded-xl border text-left transition-all flex flex-col justify-between gap-2 disabled:opacity-75',
            form.defaultOtMode === OvertimeCompensationType.Paid
              ? 'bg-amber-50/80 border-amber-500 ring-2 ring-amber-500/20'
              : 'bg-slate-50/60 border-slate-200 hover:bg-slate-100',
          ]"
        >
          <div class="flex items-center justify-between">
            <div class="flex items-center gap-2 font-bold text-xs sm:text-sm text-amber-800">
              <DollarSign class="w-4 h-4 text-amber-600" />
              <span>{{ t('l_ot_comp_paid') }}</span>
            </div>
            <CheckCircle2
              v-if="form.defaultOtMode === OvertimeCompensationType.Paid"
              class="w-4 h-4 text-amber-600"
            />
          </div>
          <p class="text-xs text-slate-600 leading-relaxed">{{ t('l_ot_comp_paid_desc') }}</p>
        </button>
      </div>
    </div>

    <!-- Policy Lock Toggles -->
    <div class="grid grid-cols-1 md:grid-cols-2 gap-4 pt-2 border-t border-slate-100">
      <label class="flex items-start gap-3 p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 cursor-pointer">
        <input
          v-model="form.allowEmployeeChooseOtMode"
          :disabled="!canEditPolicy"
          type="checkbox"
          class="mt-0.5 w-4 h-4 rounded-sm text-indigo-600 focus:ring-indigo-500"
        />
        <div>
          <span class="block text-xs font-bold text-slate-800">
            {{ t('l_policy_allow_employee_ot_choice') }}
          </span>
          <span class="block text-[11px] text-slate-500 mt-0.5 leading-relaxed">
            {{ t('l_policy_allow_employee_ot_choice_desc') }}
          </span>
        </div>
      </label>

      <label class="flex items-start gap-3 p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 cursor-pointer">
        <input
          v-model="form.allowApproverOverrideOtMode"
          :disabled="!canEditPolicy"
          type="checkbox"
          class="mt-0.5 w-4 h-4 rounded-sm text-indigo-600 focus:ring-indigo-500"
        />
        <div>
          <span class="block text-xs font-bold text-slate-800">
            {{ t('l_policy_allow_approver_ot_override') }}
          </span>
          <span class="block text-[11px] text-slate-500 mt-0.5 leading-relaxed">
            {{ t('l_policy_allow_approver_ot_override_desc') }}
          </span>
        </div>
      </label>
    </div>

    <!-- Numeric Rules & Default 100/150/200 Multipliers -->
    <div class="grid grid-cols-2 sm:grid-cols-5 gap-3 pt-2 border-t border-slate-100">
      <div>
        <label class="block text-[11px] font-semibold text-slate-600 mb-1">
          {{ t('l_policy_max_monthly_ot') }}
        </label>
        <input
          v-model.number="form.maxMonthlyOtHours"
          :disabled="!canEditPolicy"
          type="number"
          min="10"
          max="100"
          class="w-full px-3 py-2 bg-slate-50 border border-slate-200 rounded-xl text-xs font-mono font-bold text-slate-800"
        />
      </div>
      <div>
        <label class="block text-[11px] font-semibold text-slate-600 mb-1">
          {{ t('l_policy_hours_per_comp_day') }}
        </label>
        <input
          v-model.number="form.hoursPerCompDay"
          :disabled="!canEditPolicy"
          type="number"
          min="4"
          max="12"
          class="w-full px-3 py-2 bg-slate-50 border border-slate-200 rounded-xl text-xs font-mono font-bold text-emerald-700"
        />
      </div>
      <div>
        <label class="block text-[11px] font-semibold text-slate-600 mb-1">
          {{ t('l_policy_weekday_multiplier') }}
        </label>
        <input
          v-model.number="form.weekdayMultiplier"
          :disabled="!canEditPolicy"
          type="number"
          step="0.1"
          min="0.5"
          max="5"
          class="w-full px-3 py-2 bg-slate-50 border border-slate-200 rounded-xl text-xs font-mono font-bold text-indigo-700"
        />
      </div>
      <div>
        <label class="block text-[11px] font-semibold text-slate-600 mb-1">
          {{ t('l_policy_weekend_multiplier') }}
        </label>
        <input
          v-model.number="form.weekendMultiplier"
          :disabled="!canEditPolicy"
          type="number"
          step="0.1"
          min="0.5"
          max="5"
          class="w-full px-3 py-2 bg-slate-50 border border-slate-200 rounded-xl text-xs font-mono font-bold text-amber-700"
        />
      </div>
      <div>
        <label class="block text-[11px] font-semibold text-slate-600 mb-1">
          {{ t('l_policy_holiday_multiplier') }}
        </label>
        <input
          v-model.number="form.holidayMultiplier"
          :disabled="!canEditPolicy"
          type="number"
          step="0.1"
          min="0.5"
          max="5"
          class="w-full px-3 py-2 bg-slate-50 border border-slate-200 rounded-xl text-xs font-mono font-bold text-rose-700"
        />
      </div>
    </div>

    <!-- Custom OT Rates Presets Section -->
    <div class="pt-3 border-t border-slate-100 space-y-2.5">
      <div>
        <h3 class="text-xs font-bold text-slate-800">{{ t('l_policy_custom_ot_rates_title') }}</h3>
        <p class="text-[11px] text-slate-500 mt-0.5">{{ t('l_policy_custom_ot_rates_desc') }}</p>
      </div>

      <div class="flex flex-wrap items-center gap-2">
        <span class="px-2.5 py-1 rounded-lg bg-slate-100 text-slate-700 text-xs font-mono font-bold border border-slate-200">
          100%
        </span>
        <span class="px-2.5 py-1 rounded-lg bg-slate-100 text-slate-700 text-xs font-mono font-bold border border-slate-200">
          150%
        </span>
        <span class="px-2.5 py-1 rounded-lg bg-slate-100 text-slate-700 text-xs font-mono font-bold border border-slate-200">
          200%
        </span>

        <span
          v-for="rate in form.customOtRates"
          :key="rate"
          class="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg bg-indigo-50 text-indigo-700 text-xs font-mono font-bold border border-indigo-200"
        >
          {{ rate }}%
          <button
            v-if="canEditPolicy"
            type="button"
            @click="handleRemoveCustomRate(rate)"
            class="text-indigo-400 hover:text-rose-600 transition-colors"
          >
            <X class="w-3.5 h-3.5" />
          </button>
        </span>
      </div>

      <div v-if="canEditPolicy" class="flex items-center gap-2 max-w-xs">
        <input
          v-model="newCustomRate"
          type="number"
          min="50"
          max="500"
          step="5"
          :placeholder="t('l_policy_custom_ot_rate_placeholder')"
          @keyup.enter.prevent="handleAddCustomRate"
          class="flex-1 px-3 py-1.5 bg-slate-50 border border-slate-200 rounded-xl text-xs font-mono"
        />
        <button
          type="button"
          @click="handleAddCustomRate"
          class="inline-flex items-center gap-1 px-3 py-1.5 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl text-xs font-semibold transition-colors"
        >
          <Plus class="w-3.5 h-3.5" />
          {{ t('b_add_custom_ot_rate') }}
        </button>
      </div>

      <p v-if="!form.customOtRates || form.customOtRates.length === 0" class="text-[11px] text-slate-400">
        {{ t('l_policy_no_custom_ot_rates') }}
      </p>
    </div>
  </div>
</template>
