<script setup lang="ts">
import { ref, reactive, watch } from 'vue';
import { fileApi } from '@/api/file.api';
import { useToastStore } from '@/stores/toast';
import { useI18n } from '@/locales';
import type { AddContractDto, EmployeeDto } from '@/types';
import { ContractType, ContractStatus } from '@/types';
import BaseModal from '@/components/BaseModal.vue';
import { ExternalLink } from 'lucide-vue-next';

const props = defineProps<{
  modelValue: boolean;
  isEditing: boolean;
  formData: AddContractDto;
  employees: EmployeeDto[];
  loading: boolean;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', val: boolean): void;
  (e: 'submit'): void;
}>();

const toastStore = useToastStore();
const { t } = useI18n();
const uploadLoading = ref(false);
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
  if (!f.contractNumber || !f.contractNumber.trim()) {
    errors.contractNumber = t('e_val_contract_number_required');
  }
  if (!f.startDate) errors.startDate = t('e_val_start_date_required');
  if (f.endDate && f.startDate && f.endDate < f.startDate) {
    errors.endDate = t('e_val_end_date_before_start');
  }
  if (!f.signDate) errors.signDate = t('e_val_sign_date_required');
  if (!f.contractSalary || f.contractSalary <= 0) {
    errors.contractSalary = t('e_val_salary_positive');
  }
  if (f.insuranceSalary === undefined || f.insuranceSalary === null || f.insuranceSalary < 0) {
    errors.insuranceSalary = t('e_val_non_negative');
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

const handleFileUpload = async (e: Event) => {
  const target = e.target as HTMLInputElement;
  if (!target.files || target.files.length === 0) return;
  const file = target.files[0];
  if (!file) return;

  uploadLoading.value = true;
  try {
    const res = await fileApi.upload(file, 'contracts');
    if (res.isSuccess && res.data) {
      props.formData.attachmentUrl = res.data.url;
      toastStore.success(t('t_file_upload_success'));
    }
  } catch {
    toastStore.error(t('e_file_upload_failed'));
  } finally {
    uploadLoading.value = false;
  }
};
</script>

<template>
  <BaseModal
    :model-value="modelValue"
    @update:model-value="emit('update:modelValue', $event)"
    max-width="2xl"
    :title="isEditing ? t('l_edit_contract_modal_title') : t('l_add_contract_modal_title')"
  >
    <form novalidate @submit.prevent="handleValidateAndSubmit" class="space-y-4 text-xs">
      <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_contract_employee') }} <span class="text-rose-500">*</span></label>
          <select v-model="formData.employeeId" :disabled="isEditing" @change="delete errors.employeeId" :class="[...inputCls('employeeId'), 'disabled:bg-slate-100']">
            <option value="">-- {{ t('l_employee') }} --</option>
            <option v-for="e in employees" :key="e.id" :value="e.id">{{ e.fullName }} ({{ e.code }})</option>
          </select>
          <p v-if="errors.employeeId" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.employeeId }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_contract_number') }} <span class="text-rose-500">*</span></label>
          <input v-model="formData.contractNumber" type="text" placeholder="HD-2026-001" @input="delete errors.contractNumber" :class="[...inputCls('contractNumber'), 'font-mono']" />
          <p v-if="errors.contractNumber" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.contractNumber }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_contract_type') }} <span class="text-rose-500">*</span></label>
          <select v-model="formData.contractType" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500">
            <option :value="ContractType.Probation">{{ t('s_probation_contract') }}</option>
            <option :value="ContractType.DefiniteTerm">{{ t('s_definite_term_contract') }}</option>
            <option :value="ContractType.IndefiniteTerm">{{ t('s_indefinite_term_contract') }}</option>
            <option :value="ContractType.Internship">{{ t('s_internship_contract') }}</option>
            <option :value="ContractType.PartTime">{{ t('s_part_time_contract') }}</option>
          </select>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_status') }}</label>
          <select v-model="formData.status" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500">
            <option :value="ContractStatus.Active">{{ t('s_contract_active') }}</option>
            <option :value="ContractStatus.Expired">{{ t('s_contract_expired') }}</option>
            <option :value="ContractStatus.Terminated">{{ t('s_contract_terminated') }}</option>
          </select>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_start_date') }} <span class="text-rose-500">*</span></label>
          <input v-model="formData.startDate" type="date" @input="delete errors.startDate" :class="inputCls('startDate')" />
          <p v-if="errors.startDate" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.startDate }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_end_date') }}</label>
          <input v-model="formData.endDate" type="date" @input="delete errors.endDate" :class="inputCls('endDate')" />
          <p v-if="errors.endDate" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.endDate }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_sign_date') }} <span class="text-rose-500">*</span></label>
          <input v-model="formData.signDate" type="date" @input="delete errors.signDate" :class="inputCls('signDate')" />
          <p v-if="errors.signDate" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.signDate }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_contract_salary') }} <span class="text-rose-500">*</span></label>
          <input v-model.number="formData.contractSalary" type="number" min="0" @input="delete errors.contractSalary" :class="[...inputCls('contractSalary'), 'font-mono font-semibold']" />
          <p v-if="errors.contractSalary" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.contractSalary }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_insurance_salary') }} <span class="text-rose-500">*</span></label>
          <input v-model.number="formData.insuranceSalary" type="number" min="0" @input="delete errors.insuranceSalary" :class="[...inputCls('insuranceSalary'), 'font-mono']" />
          <p v-if="errors.insuranceSalary" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.insuranceSalary }}</p>
        </div>

        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_upload_contract_scan') }}</label>
          <div class="flex flex-col gap-1.5">
            <input type="file" @change="handleFileUpload" class="text-xs file:py-1.5 file:px-3 file:rounded-lg file:border-0 file:bg-indigo-50 file:text-indigo-700 file:font-semibold hover:file:bg-indigo-100" />
            <a v-if="formData.attachmentUrl" :href="formData.attachmentUrl" target="_blank" class="inline-flex items-center gap-1.5 text-indigo-600 hover:text-indigo-800 hover:underline font-medium text-xs">
              <ExternalLink class="w-3.5 h-3.5" /> {{ t('b_download_scan') }}
            </a>
          </div>
        </div>
      </div>

      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_notes') }}</label>
        <textarea v-model="formData.notes" rows="2" :placeholder="t('l_notes_placeholder')" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500"></textarea>
      </div>
    </form>

    <template #footer>
      <button type="button" @click="emit('update:modelValue', false)" class="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-xl transition-colors font-medium text-xs">
        {{ t('b_cancel') }}
      </button>
      <button type="button" :disabled="loading" @click="handleValidateAndSubmit" class="px-5 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl font-semibold text-xs shadow-md shadow-indigo-600/20 transition-colors disabled:opacity-50">
        <span v-if="loading">{{ t('b_saving') }}</span>
        <span v-else>{{ isEditing ? t('b_save') : t('b_save_new') }}</span>
      </button>
    </template>
  </BaseModal>
</template>
