<script setup lang="ts">
import { reactive, watch } from 'vue';
import { useI18n } from '@/locales';
import type { AddSalariesDto, EmployeeDto } from '@/types';
import BaseModal from '@/components/BaseModal.vue';

const props = defineProps<{
  modelValue: boolean;
  isEditing: boolean;
  formData: AddSalariesDto;
  employees: EmployeeDto[];
  loading: boolean;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'submit'): void;
}>();

const { t } = useI18n();
const errors = reactive<Record<string, string>>({});
const clearErrors = () => Object.keys(errors).forEach((k) => delete errors[k]);

watch(
  () => props.modelValue,
  (open) => {
    if (open) clearErrors();
  }
);

const handleValidateAndSubmit = () => {
  clearErrors();
  const f = props.formData;
  if (!f.employeeId) errors.employeeId = t('e_select_employee');
  if (!f.year || f.year < 2000 || f.year > 2100) errors.year = t('e_val_year_invalid');
  if ((f.actualWorkDays ?? 0) < 0) errors.actualWorkDays = t('e_val_non_negative');
  if ((f.paidLeaveDays ?? 0) < 0) errors.paidLeaveDays = t('e_val_non_negative');
  if ((f.allowance ?? 0) < 0) errors.allowance = t('e_val_non_negative');
  if ((f.overtimePay ?? 0) < 0) errors.overtimePay = t('e_val_non_negative');
  if ((f.bonus ?? 0) < 0) errors.bonus = t('e_val_non_negative');
  if ((f.penalty ?? 0) < 0) errors.penalty = t('e_val_non_negative');
  if ((f.insurance ?? 0) < 0) errors.insurance = t('e_val_non_negative');
  if ((f.tax ?? 0) < 0) errors.tax = t('e_val_non_negative');

  if (Object.keys(errors).length > 0) return;
  emit('submit');
};

const inputCls = (field: string) => [
  'w-full py-2 px-3 rounded-xl border transition-colors focus:bg-white focus:outline-hidden',
  errors[field]
    ? 'bg-rose-50/50 border-rose-400 focus:border-rose-500'
    : 'bg-slate-50 border-slate-200 focus:border-indigo-500',
];
</script>

<template>
  <BaseModal
    :model-value="modelValue"
    @update:model-value="(val) => emit('update:modelValue', val)"
    :title="isEditing ? t('l_edit_salary_modal_title') : t('l_add_salary_modal_title')"
    max-width="lg"
  >
    <form novalidate @submit.prevent="handleValidateAndSubmit" class="space-y-4 text-xs">
      <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div class="sm:col-span-2">
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_employee') }} <span class="text-rose-500">*</span></label>
          <select v-model="formData.employeeId" @change="delete errors.employeeId" :class="inputCls('employeeId')">
            <option value="">-- {{ t('l_employee') }} --</option>
            <option v-for="e in employees" :key="e.id" :value="e.id">{{ e.fullName }} ({{ e.code }})</option>
          </select>
          <p v-if="errors.employeeId" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.employeeId }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_month_prefix') }} <span class="text-rose-500">*</span></label>
          <select v-model.number="formData.month" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl">
            <option v-for="m in 12" :key="m" :value="m">{{ t('l_month_prefix') }} {{ m }}</option>
          </select>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_year_prefix') }} <span class="text-rose-500">*</span></label>
          <input v-model.number="formData.year" type="number" @input="delete errors.year" :class="inputCls('year')" />
          <p v-if="errors.year" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.year }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_actual_work_days') }}</label>
          <input v-model.number="formData.actualWorkDays" type="number" step="0.5" @input="delete errors.actualWorkDays" :class="inputCls('actualWorkDays')" />
          <p v-if="errors.actualWorkDays" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.actualWorkDays }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_paid_leave_days') }}</label>
          <input v-model.number="formData.paidLeaveDays" type="number" step="0.5" @input="delete errors.paidLeaveDays" :class="inputCls('paidLeaveDays')" />
          <p v-if="errors.paidLeaveDays" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.paidLeaveDays }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_allowance_vnd') }}</label>
          <input v-model.number="formData.allowance" type="number" step="100000" @input="delete errors.allowance" :class="inputCls('allowance')" />
          <p v-if="errors.allowance" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.allowance }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_overtime_pay_vnd') }}</label>
          <input v-model.number="formData.overtimePay" type="number" step="100000" @input="delete errors.overtimePay" :class="inputCls('overtimePay')" />
          <p v-if="errors.overtimePay" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.overtimePay }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_bonus_vnd') }}</label>
          <input v-model.number="formData.bonus" type="number" step="100000" @input="delete errors.bonus" :class="inputCls('bonus')" />
          <p v-if="errors.bonus" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.bonus }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_penalty_vnd') }}</label>
          <input v-model.number="formData.penalty" type="number" step="100000" @input="delete errors.penalty" :class="inputCls('penalty')" />
          <p v-if="errors.penalty" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.penalty }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_insurance_vnd') }}</label>
          <input v-model.number="formData.insurance" type="number" step="50000" @input="delete errors.insurance" :class="inputCls('insurance')" />
          <p v-if="errors.insurance" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.insurance }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_tax_vnd') }}</label>
          <input v-model.number="formData.tax" type="number" step="50000" @input="delete errors.tax" :class="inputCls('tax')" />
          <p v-if="errors.tax" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.tax }}</p>
        </div>
      </div>
    </form>

    <template #footer>
      <button type="button" @click="emit('update:modelValue', false)" class="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-xl font-medium text-xs transition-colors">
        {{ t('b_cancel') }}
      </button>
      <button type="button" :disabled="loading" @click="handleValidateAndSubmit" class="px-5 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl font-semibold text-xs shadow-md shadow-indigo-600/20 transition-colors disabled:opacity-50">
        <span v-if="loading">{{ t('b_saving') }}</span>
        <span v-else>{{ isEditing ? t('b_save') : t('b_save_new') }}</span>
      </button>
    </template>
  </BaseModal>
</template>
