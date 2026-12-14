<script setup lang="ts">
import { ref, reactive, watch } from 'vue';
import type { AddEmployeeDto, DepartmentDto, PositionDto, WorkShiftDto } from '@/types';
import { Gender, EmployeeStatus } from '@/types';
import { formatTime } from '@/utils/formatters';
import { useI18n } from '@/locales';
import BaseModal from '@/components/BaseModal.vue';
import { Eye, EyeOff } from 'lucide-vue-next';

const props = defineProps<{
  modelValue: boolean;
  isEditing: boolean;
  formData: AddEmployeeDto;
  departments: DepartmentDto[];
  positions: PositionDto[];
  shifts: WorkShiftDto[];
  loading: boolean;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', val: boolean): void;
  (e: 'submit'): void;
}>();

const { t } = useI18n();
const formTab = ref<'general' | 'identity' | 'bank' | 'emergency'>('general');

const vis = reactive({
  phone: false,
  citizenId: false,
  taxCode: false,
  socialIns: false,
  bankAcc: false,
  emergPhone: false,
});

const errors = reactive<Record<string, string>>({});

const clearErrors = () => {
  Object.keys(errors).forEach((k) => delete errors[k]);
};

watch(
  () => props.modelValue,
  (open) => {
    if (open) {
      formTab.value = 'general';
      clearErrors();
    }
  }
);

const validate = (): boolean => {
  clearErrors();
  const f = props.formData;
  const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
  const phoneDigits = (f.phoneNumber || '').replace(/[\s\-().+]/g, '');

  if (!f.fullName || f.fullName.trim().length < 2) {
    errors.fullName = t('e_val_full_name_required');
  }
  if (!f.email || !f.email.trim()) {
    errors.email = t('e_val_email_required');
  } else if (!emailRegex.test(f.email.trim())) {
    errors.email = t('e_val_email_invalid');
  }
  if (!f.phoneNumber || !f.phoneNumber.trim()) {
    errors.phoneNumber = t('e_val_phone_required');
  } else if (!/^\d{9,15}$/.test(phoneDigits)) {
    errors.phoneNumber = t('e_val_phone_invalid');
  }
  if (!f.dateOfBirth) {
    errors.dateOfBirth = t('e_val_dob_required');
  } else if (f.dateOfBirth > new Date().toISOString().slice(0, 10)) {
    errors.dateOfBirth = t('e_val_dob_future');
  }
  if (!f.departmentId) {
    errors.departmentId = t('e_val_department_required');
  }
  if (!f.positionId) {
    errors.positionId = t('e_val_position_required');
  }
  if (props.shifts.length > 0 && !f.workShiftId) {
    errors.workShiftId = t('e_val_shift_required');
  }
  if (!f.joinDate) {
    errors.joinDate = t('e_val_join_date_required');
  }

  if (Object.keys(errors).length > 0) {
    formTab.value = 'general';
    return false;
  }
  return true;
};

const handleValidateAndSubmit = () => {
  if (!validate()) return;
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
    max-width="3xl"
    :title="isEditing ? t('l_edit_employee_modal_title') : t('l_add_employee_modal_title')"
  >
    <!-- Sub-tabs for Form fields -->
    <div class="flex items-center border-b border-slate-200 mb-5 gap-2 text-xs font-semibold">
      <button
        type="button"
        @click="formTab = 'general'"
        :class="[
          'pb-2 px-3 border-b-2 transition-colors',
          formTab === 'general' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-500 hover:text-slate-700',
        ]"
      >
        1. {{ t('l_tab_general') }}
      </button>
      <button
        type="button"
        @click="formTab = 'identity'"
        :class="[
          'pb-2 px-3 border-b-2 transition-colors',
          formTab === 'identity' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-500 hover:text-slate-700',
        ]"
      >
        2. {{ t('l_tab_identity') }}
      </button>
      <button
        type="button"
        @click="formTab = 'bank'"
        :class="[
          'pb-2 px-3 border-b-2 transition-colors',
          formTab === 'bank' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-500 hover:text-slate-700',
        ]"
      >
        3. {{ t('l_tab_bank') }}
      </button>
      <button
        type="button"
        @click="formTab = 'emergency'"
        :class="[
          'pb-2 px-3 border-b-2 transition-colors',
          formTab === 'emergency' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-500 hover:text-slate-700',
        ]"
      >
        4. {{ t('l_tab_emergency') }}
      </button>
    </div>

    <form novalidate @submit.prevent="handleValidateAndSubmit" class="space-y-4 text-xs">
      <!-- Tab 1: General Info (Manager field removed) -->
      <div v-show="formTab === 'general'" class="space-y-4">
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_full_name') }} <span class="text-rose-500">*</span></label>
            <input v-model="formData.fullName" type="text" @input="delete errors.fullName" :class="inputCls('fullName')" />
            <p v-if="errors.fullName" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.fullName }}</p>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_email') }} <span class="text-rose-500">*</span></label>
            <input v-model="formData.email" type="email" @input="delete errors.email" :class="inputCls('email')" />
            <p v-if="errors.email" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.email }}</p>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_phone_number') }} <span class="text-rose-500">*</span></label>
            <div class="relative">
              <input
                v-model="formData.phoneNumber"
                :type="vis.phone || !isEditing ? 'text' : 'password'"
                @input="delete errors.phoneNumber"
                :class="[...inputCls('phoneNumber'), isEditing ? 'pr-9' : '']"
              />
              <button
                v-if="isEditing"
                type="button"
                @click="vis.phone = !vis.phone"
                class="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-indigo-600"
              >
                <EyeOff v-if="vis.phone" class="w-4 h-4" />
                <Eye v-else class="w-4 h-4" />
              </button>
            </div>
            <p v-if="errors.phoneNumber" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.phoneNumber }}</p>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_date_of_birth') }} <span class="text-rose-500">*</span></label>
            <input v-model="formData.dateOfBirth" type="date" @input="delete errors.dateOfBirth" :class="inputCls('dateOfBirth')" />
            <p v-if="errors.dateOfBirth" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.dateOfBirth }}</p>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_gender') }}</label>
            <select v-model="formData.gender" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white">
              <option :value="Gender.Male">{{ t('s_male') }}</option>
              <option :value="Gender.Female">{{ t('s_female') }}</option>
              <option :value="Gender.Other">{{ t('s_other') }}</option>
            </select>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_status') }}</label>
            <select v-model="formData.status" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white">
              <option :value="EmployeeStatus.Active">{{ t('s_active') }}</option>
              <option :value="EmployeeStatus.Probation">{{ t('s_probation') }}</option>
              <option :value="EmployeeStatus.Inactive">{{ t('s_inactive') }}</option>
              <option :value="EmployeeStatus.Resigned">{{ t('s_resigned') }}</option>
            </select>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_department') }} <span class="text-rose-500">*</span></label>
            <select v-model="formData.departmentId" @change="delete errors.departmentId" :class="inputCls('departmentId')">
              <option value="">-- {{ t('l_department') }} --</option>
              <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.departmentName }}</option>
            </select>
            <p v-if="errors.departmentId" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.departmentId }}</p>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_position') }} <span class="text-rose-500">*</span></label>
            <select v-model="formData.positionId" @change="delete errors.positionId" :class="inputCls('positionId')">
              <option value="">-- {{ t('l_position') }} --</option>
              <option v-for="p in positions" :key="p.id" :value="p.id">{{ p.positionName }}</option>
            </select>
            <p v-if="errors.positionId" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.positionId }}</p>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_work_shift_label') }} <span class="text-rose-500">*</span></label>
            <select v-model="formData.workShiftId" @change="delete errors.workShiftId" :class="inputCls('workShiftId')">
              <option :value="undefined">-- {{ t('l_select_work_shift') }} --</option>
              <option v-for="s in shifts" :key="s.id" :value="s.id">
                {{ s.name }} ({{ formatTime(s.startTime) }} - {{ formatTime(s.endTime) }})
              </option>
            </select>
            <p v-if="errors.workShiftId" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.workShiftId }}</p>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_join_date') }} <span class="text-rose-500">*</span></label>
            <input v-model="formData.joinDate" type="date" @input="delete errors.joinDate" :class="inputCls('joinDate')" />
            <p v-if="errors.joinDate" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.joinDate }}</p>
          </div>

          <div class="sm:col-span-2">
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_address') }}</label>
            <input v-model="formData.address" type="text" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white" />
          </div>
        </div>
      </div>

      <!-- Tab 2: Identity & Tax -->
      <div v-show="formTab === 'identity'" class="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_citizen_id') }}</label>
          <div class="relative">
            <input v-model="formData.citizenId" :type="vis.citizenId ? 'text' : 'password'" class="w-full py-2 pl-3 pr-9 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white font-mono" />
            <button type="button" @click="vis.citizenId = !vis.citizenId" class="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-indigo-600">
              <EyeOff v-if="vis.citizenId" class="w-4 h-4" /><Eye v-else class="w-4 h-4" />
            </button>
          </div>
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_citizen_id_issue_date') }}</label>
          <input v-model="formData.citizenIdIssueDate" type="date" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white" />
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_citizen_id_issue_place') }}</label>
          <input v-model="formData.citizenIdIssuePlace" type="text" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white" />
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_tax_code') }}</label>
          <div class="relative">
            <input v-model="formData.taxCode" :type="vis.taxCode ? 'text' : 'password'" class="w-full py-2 pl-3 pr-9 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white font-mono" />
            <button type="button" @click="vis.taxCode = !vis.taxCode" class="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-indigo-600">
              <EyeOff v-if="vis.taxCode" class="w-4 h-4" /><Eye v-else class="w-4 h-4" />
            </button>
          </div>
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_social_insurance_number') }}</label>
          <div class="relative">
            <input v-model="formData.socialInsuranceNumber" :type="vis.socialIns ? 'text' : 'password'" class="w-full py-2 pl-3 pr-9 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white font-mono" />
            <button type="button" @click="vis.socialIns = !vis.socialIns" class="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-indigo-600">
              <EyeOff v-if="vis.socialIns" class="w-4 h-4" /><Eye v-else class="w-4 h-4" />
            </button>
          </div>
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_dependents_count') }}</label>
          <input v-model.number="formData.dependentsCount" type="number" min="0" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white" />
        </div>
      </div>

      <!-- Tab 3: Bank -->
      <div v-show="formTab === 'bank'" class="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_bank_account_number') }}</label>
          <div class="relative">
            <input v-model="formData.bankAccountNumber" :type="vis.bankAcc ? 'text' : 'password'" class="w-full py-2 pl-3 pr-9 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white font-mono" />
            <button type="button" @click="vis.bankAcc = !vis.bankAcc" class="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-indigo-600">
              <EyeOff v-if="vis.bankAcc" class="w-4 h-4" /><Eye v-else class="w-4 h-4" />
            </button>
          </div>
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_bank_name') }}</label>
          <input v-model="formData.bankName" type="text" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white" />
        </div>
        <div class="sm:col-span-2">
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_bank_branch') }}</label>
          <input v-model="formData.bankBranch" type="text" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white" />
        </div>
      </div>

      <!-- Tab 4: Emergency Contact -->
      <div v-show="formTab === 'emergency'" class="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_emergency_contact_name') }}</label>
          <input v-model="formData.emergencyContactName" type="text" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white" />
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_emergency_contact_phone') }}</label>
          <div class="relative">
            <input v-model="formData.emergencyContactPhone" :type="vis.emergPhone ? 'text' : 'password'" class="w-full py-2 pl-3 pr-9 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white font-mono" />
            <button type="button" @click="vis.emergPhone = !vis.emergPhone" class="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-indigo-600">
              <EyeOff v-if="vis.emergPhone" class="w-4 h-4" /><Eye v-else class="w-4 h-4" />
            </button>
          </div>
        </div>
        <div class="sm:col-span-2">
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_emergency_contact_relationship') }}</label>
          <input v-model="formData.emergencyContactRelationship" type="text" class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl focus:border-indigo-500 focus:bg-white" />
        </div>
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
