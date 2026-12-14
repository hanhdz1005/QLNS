<script setup lang="ts">
import { reactive, watch } from 'vue';
import type { AddLeaveRequestDto, EmployeeDto } from '@/types';
import { LeaveType } from '@/types';
import { useI18n } from '@/locales';
import BaseModal from '@/components/BaseModal.vue';

const props = defineProps<{
  modelValue: boolean;
  requestForm: AddLeaveRequestDto;
  employees: EmployeeDto[];
  loading: boolean;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', val: boolean): void;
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
  const f = props.requestForm;
  if (!f.employeeId) errors.employeeId = t('e_select_employee');
  if (!f.fromDate) errors.fromDate = t('e_val_start_date_required');
  if (!f.toDate) {
    errors.toDate = t('e_val_date_required');
  } else if (f.fromDate && f.toDate < f.fromDate) {
    errors.toDate = t('e_val_end_date_before_start');
  }
  if (!f.reason || !f.reason.trim()) errors.reason = t('e_val_reason_required');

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
    @update:model-value="emit('update:modelValue', $event)"
    max-width="md"
    :title="t('l_create_leave_modal_title')"
  >
    <form novalidate @submit.prevent="handleValidateAndSubmit" class="space-y-4 text-xs">
      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_applicant') }} <span class="text-rose-500">*</span></label>
        <select v-model="requestForm.employeeId" @change="delete errors.employeeId" :class="inputCls('employeeId')">
          <option value="">-- {{ t('l_applicant') }} --</option>
          <option v-for="e in employees" :key="e.id" :value="e.id">{{ e.fullName }} ({{ e.code }})</option>
        </select>
        <p v-if="errors.employeeId" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.employeeId }}</p>
      </div>

      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_leave_type') }} <span class="text-rose-500">*</span></label>
        <select v-model="requestForm.leaveType" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500">
          <option :value="LeaveType.AnnualLeave">{{ t('s_annual_leave') }}</option>
          <option :value="LeaveType.UnpaidLeave">{{ t('s_unpaid_leave') }}</option>
        </select>
      </div>

      <div class="grid grid-cols-2 gap-3">
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_leave_from_date') }} <span class="text-rose-500">*</span></label>
          <input v-model="requestForm.fromDate" type="date" @input="delete errors.fromDate" :class="inputCls('fromDate')" />
          <p v-if="errors.fromDate" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.fromDate }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_leave_to_date') }} <span class="text-rose-500">*</span></label>
          <input v-model="requestForm.toDate" type="date" @input="delete errors.toDate" :class="inputCls('toDate')" />
          <p v-if="errors.toDate" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.toDate }}</p>
        </div>
      </div>

      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_leave_reason') }} <span class="text-rose-500">*</span></label>
        <textarea
          v-model="requestForm.reason"
          rows="3"
          :placeholder="t('l_leave_reason_placeholder')"
          @input="delete errors.reason"
          :class="inputCls('reason')"
        ></textarea>
        <p v-if="errors.reason" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.reason }}</p>
      </div>
    </form>

    <template #footer>
      <button type="button" @click="emit('update:modelValue', false)" class="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-xl transition-colors font-medium text-xs">
        {{ t('b_cancel') }}
      </button>
      <button type="button" :disabled="loading" @click="handleValidateAndSubmit" class="px-5 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl font-semibold text-xs shadow-md shadow-indigo-600/20 transition-colors disabled:opacity-50">
        <span v-if="loading">{{ t('b_saving') }}</span>
        <span v-else>{{ t('b_confirm') }}</span>
      </button>
    </template>
  </BaseModal>
</template>
