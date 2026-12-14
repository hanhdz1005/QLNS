<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useI18n } from '@/locales';
import type { IdentityRole, AssignRoleDto } from '@/types';
import BaseModal from '@/components/BaseModal.vue';

const props = defineProps<{
  modelValue: boolean;
  form: AssignRoleDto;
  roles: IdentityRole[];
  loading: boolean;
  isCallerAdmin: boolean;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'submit'): void;
}>();

const { t } = useI18n();
const roleError = ref('');

watch(
  () => props.modelValue,
  (open) => {
    if (open) roleError.value = '';
  }
);

const handleSubmit = () => {
  if (!props.form.role || !props.form.role.trim()) {
    roleError.value = t('e_val_role_required');
    return;
  }
  roleError.value = '';
  emit('submit');
};

const adminRoles = computed(() =>
  props.isCallerAdmin ? props.roles.filter((r) => r.branch === 'Admin' || r.name === 'Admin') : []
);
const hrRoles = computed(() =>
  props.roles.filter((r) => r.branch === 'HR' || r.name === 'HR')
);
const deptManagerRoles = computed(() =>
  props.roles.filter((r) => r.branch === 'DepartmentManager')
);
const employeeRoles = computed(() =>
  props.roles.filter(
    (r) => (r.branch === 'Employee' || (!r.branch && r.name !== 'Admin')) && r.name !== 'HR'
  )
);
</script>

<template>
  <BaseModal
    :model-value="modelValue"
    @update:model-value="(val) => emit('update:modelValue', val)"
    :title="t('l_assign_role_modal_title')"
    max-width="sm"
  >
    <div class="space-y-4 text-xs">
      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_account_email') }}</label>
        <input
          :value="form.email"
          disabled
          class="w-full py-2 px-3 bg-slate-100 border border-slate-200 rounded-xl text-slate-500"
        />
      </div>
      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_select_role') }} *</label>
        <select
          v-model="form.role"
          @change="roleError = ''"
          :class="[
            'w-full py-2 px-3 border rounded-xl font-medium',
            roleError ? 'bg-rose-50/40 border-rose-400 focus:border-rose-500' : 'bg-slate-50 border-slate-200',
          ]"
        >
          <optgroup v-if="adminRoles.length > 0" :label="t('s_branch_admin')">
            <option v-for="r in adminRoles" :key="r.id" :value="r.name">
              {{ r.displayName || r.name }} ({{ r.name }})
            </option>
          </optgroup>
          <optgroup v-if="hrRoles.length > 0" :label="t('s_branch_hr')">
            <option v-for="r in hrRoles" :key="r.id" :value="r.name">
              {{ r.displayName || r.name }} ({{ r.name }})
            </option>
          </optgroup>
          <optgroup v-if="deptManagerRoles.length > 0" :label="t('s_branch_department_manager')">
            <option v-for="r in deptManagerRoles" :key="r.id" :value="r.name">
              {{ r.displayName || r.name }} ({{ r.name }})
            </option>
          </optgroup>
          <optgroup v-if="employeeRoles.length > 0" :label="t('s_branch_employee')">
            <option v-for="r in employeeRoles" :key="r.id" :value="r.name">
              {{ r.displayName || r.name }} ({{ r.name }})
            </option>
          </optgroup>
        </select>
        <p v-if="roleError" class="mt-1 text-[11px] font-medium text-rose-600">{{ roleError }}</p>
      </div>
    </div>
    <template #footer>
      <button
        type="button"
        @click="emit('update:modelValue', false)"
        class="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-xl font-medium text-xs"
      >
        {{ t('b_cancel') }}
      </button>
      <button
        type="button"
        :disabled="loading"
        @click="handleSubmit"
        class="px-5 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl font-semibold text-xs disabled:opacity-50"
      >
        <span v-if="loading">{{ t('b_saving') }}</span>
        <span v-else>{{ t('b_save_role') }}</span>
      </button>
    </template>
  </BaseModal>
</template>
