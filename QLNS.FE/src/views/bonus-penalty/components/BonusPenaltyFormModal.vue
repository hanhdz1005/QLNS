<script setup lang="ts">
import { reactive, watch } from 'vue';
import { useI18n } from '@/locales';
import type { AddBonusPenaltyDto, EmployeeDto } from '@/types';
import { BonusPenaltyType } from '@/types';
import BaseModal from '@/components/BaseModal.vue';

const props = defineProps<{
  modelValue: boolean;
  isEditing: boolean;
  formData: AddBonusPenaltyDto;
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
  if (!f.amount || f.amount <= 0) errors.amount = t('e_val_amount_positive');
  if (!f.date) errors.date = t('e_val_date_required');
  if (!f.year || f.year < 2000 || f.year > 2100) errors.year = t('e_val_year_invalid');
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
    @update:model-value="(val) => emit('update:modelValue', val)"
    :title="isEditing ? t('l_edit_bonus_penalty_modal_title') : t('l_add_bonus_penalty_modal_title')"
    max-width="md"
  >
    <form novalidate @submit.prevent="handleValidateAndSubmit" class="space-y-4 text-xs">
      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_employee') }} <span class="text-rose-500">*</span></label>
        <select v-model="formData.employeeId" @change="delete errors.employeeId" :class="inputCls('employeeId')">
          <option value="">-- {{ t('l_employee') }} --</option>
          <option v-for="e in employees" :key="e.id" :value="e.id">{{ e.fullName }} ({{ e.code }})</option>
        </select>
        <p v-if="errors.employeeId" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.employeeId }}</p>
      </div>

      <div class="grid grid-cols-2 gap-4">
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_action_type') }} <span class="text-rose-500">*</span></label>
          <select v-model.number="formData.type" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl">
            <option :value="BonusPenaltyType.Bonus">{{ t('l_bonus_form') }}</option>
            <option :value="BonusPenaltyType.Penalty">{{ t('l_penalty_form') }}</option>
          </select>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_amount_vnd') }} <span class="text-rose-500">*</span></label>
          <input v-model.number="formData.amount" type="number" min="0" step="100000" @input="delete errors.amount" :class="inputCls('amount')" />
          <p v-if="errors.amount" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.amount }}</p>
        </div>
      </div>

      <div class="grid grid-cols-3 gap-3">
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_decision_date') }} <span class="text-rose-500">*</span></label>
          <input v-model="formData.date" type="date" @input="delete errors.date" :class="inputCls('date')" />
          <p v-if="errors.date" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.date }}</p>
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_applied_month') }}</label>
          <select v-model.number="formData.month" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl">
            <option v-for="m in 12" :key="m" :value="m">{{ t('l_month_prefix') }} {{ m }}</option>
          </select>
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_year_prefix') }}</label>
          <input v-model.number="formData.year" type="number" @input="delete errors.year" :class="inputCls('year')" />
          <p v-if="errors.year" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.year }}</p>
        </div>
      </div>

      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_specific_reason') }} <span class="text-rose-500">*</span></label>
        <textarea
          v-model="formData.reason"
          rows="3"
          :placeholder="t('l_decision_reason_placeholder')"
          @input="delete errors.reason"
          :class="inputCls('reason')"
        />
        <p v-if="errors.reason" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.reason }}</p>
      </div>
    </form>

    <template #footer>
      <button type="button" @click="emit('update:modelValue', false)" class="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-xl font-medium text-xs transition-colors">
        {{ t('b_cancel') }}
      </button>
      <button type="button" :disabled="loading" @click="handleValidateAndSubmit" class="px-5 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl font-semibold text-xs shadow-md shadow-indigo-600/20 transition-colors disabled:opacity-50">
        <span v-if="loading">{{ t('b_saving') }}</span>
        <span v-else>{{ isEditing ? t('b_save') : t('b_add_decision') }}</span>
      </button>
    </template>
  </BaseModal>
</template>
