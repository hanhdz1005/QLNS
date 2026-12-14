<script setup lang="ts">
import { reactive, watch } from 'vue';
import type { AddDepartmentDto, EmployeeDto } from '@/types';
import { useI18n } from '@/locales';
import BaseModal from '@/components/BaseModal.vue';

const props = defineProps<{
  modelValue: boolean;
  isEditing: boolean;
  formData: AddDepartmentDto;
  allEmployees: EmployeeDto[];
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
  if (!props.formData.departmentName || props.formData.departmentName.trim().length < 2) {
    errors.departmentName = t('e_enter_department_name');
  }
  if (props.allEmployees.length > 0 && !props.formData.managerEmployeeId) {
    errors.managerEmployeeId = t('e_dept_manager_required');
  }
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
    :title="isEditing ? t('l_dept_detail_title') : t('l_add_department_modal_title')"
    max-width="lg"
  >
    <form novalidate @submit.prevent="handleValidateAndSubmit" class="space-y-4 text-xs">
      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_department_name') }} <span class="text-rose-500">*</span></label>
        <input
          v-model="formData.departmentName"
          type="text"
          :placeholder="t('l_department_name_placeholder')"
          @input="delete errors.departmentName"
          :class="inputCls('departmentName')"
        />
        <p v-if="errors.departmentName" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.departmentName }}</p>
      </div>

      <div>
        <label class="block font-semibold text-slate-700 mb-1">
          {{ t('l_dept_manager_label') }} <span v-if="allEmployees.length > 0" class="text-rose-500">*</span>
        </label>
        <select
          v-model="formData.managerEmployeeId"
          @change="delete errors.managerEmployeeId"
          :class="inputCls('managerEmployeeId')"
        >
          <option :value="null">-- {{ t('l_dept_hr_unassigned') }} --</option>
          <option v-for="emp in allEmployees" :key="emp.id" :value="emp.id">
            {{ emp.fullName }} ({{ emp.code }} - {{ emp.email }})
          </option>
        </select>
        <p v-if="errors.managerEmployeeId" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.managerEmployeeId }}</p>
        <p class="text-[11px] text-slate-500 mt-1">{{ t('l_dept_manager_required_hint') }}</p>
      </div>

      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_department_function_desc') }}</label>
        <textarea
          v-model="formData.description"
          rows="3"
          :placeholder="t('l_department_function_placeholder')"
          class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white"
        />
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
