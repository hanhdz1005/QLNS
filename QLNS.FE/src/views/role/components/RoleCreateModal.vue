<script setup lang="ts">
import { reactive, watch } from 'vue';
import type { CreateRoleDto, IdentityRole } from '@/types';
import { useI18n } from '@/locales';
import BaseModal from '@/components/BaseModal.vue';

const props = defineProps<{
  modelValue: boolean;
  loading: boolean;
  initialBranch?: 'DepartmentManager' | 'Employee';
  editingRole?: IdentityRole | null;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'submitCreate', dto: CreateRoleDto): void;
  (e: 'submitEdit', payload: { id: string; displayName: string; description?: string }): void;
}>();

const { t } = useI18n();

const form = reactive<CreateRoleDto>({
  name: '',
  displayName: '',
  branch: 'Employee',
  description: '',
});
const errors = reactive<Record<string, string>>({});
const clearErrors = () => Object.keys(errors).forEach((k) => delete errors[k]);

watch(
  () => [props.modelValue, props.initialBranch, props.editingRole] as const,
  ([open, branch, editing]) => {
    if (!open) return;
    clearErrors();
    if (editing) {
      form.name = editing.name;
      form.displayName = editing.displayName || editing.name;
      form.branch = editing.branch === 'DepartmentManager' ? 'DepartmentManager' : 'Employee';
      form.description = editing.description || '';
    } else {
      form.name = '';
      form.displayName = '';
      form.branch = branch || 'Employee';
      form.description = '';
    }
  },
  { immediate: true }
);

const handleSubmit = () => {
  clearErrors();
  if (!props.editingRole) {
    const code = form.name.trim();
    if (code.length < 2 || /\s/.test(code)) {
      errors.name = t('e_val_role_code_required');
    }
  }
  if (!form.displayName || form.displayName.trim().length < 2) {
    errors.displayName = t('e_val_role_display_required');
  }
  if (Object.keys(errors).length > 0) return;

  if (props.editingRole) {
    emit('submitEdit', {
      id: props.editingRole.id,
      displayName: (form.displayName || '').trim(),
      description: form.description?.trim(),
    });
  } else {
    emit('submitCreate', {
      name: form.name.trim(),
      displayName: (form.displayName || form.name).trim(),
      branch: form.branch,
      description: form.description?.trim(),
    });
  }
};
</script>

<template>
  <BaseModal
    :model-value="modelValue"
    @update:model-value="(val) => emit('update:modelValue', val)"
    :title="editingRole ? t('l_edit_role_modal_title') : t('l_create_role_modal_title')"
    max-width="md"
  >
    <form novalidate @submit.prevent="handleSubmit" class="space-y-4 text-xs">
      <!-- Branch Selector -->
      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_role_branch') }} <span class="text-rose-500">*</span></label>
        <select
          v-model="form.branch"
          :disabled="!!editingRole"
          class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl font-semibold text-slate-800 disabled:bg-slate-100 disabled:text-slate-500"
        >
          <option value="DepartmentManager">{{ t('s_branch_department_manager') }}</option>
          <option value="Employee">{{ t('s_branch_employee') }}</option>
        </select>
      </div>

      <!-- Role Code -->
      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_role_name') }} <span class="text-rose-500">*</span></label>
        <input
          v-model="form.name"
          type="text"
          :disabled="!!editingRole"
          :placeholder="t('l_role_name_placeholder')"
          @input="delete errors.name"
          :class="[
            'w-full py-2 px-3 rounded-xl border font-mono disabled:bg-slate-100 disabled:text-slate-500 focus:outline-hidden',
            errors.name ? 'bg-rose-50/50 border-rose-400 focus:border-rose-500' : 'bg-slate-50 border-slate-200 focus:border-indigo-500',
          ]"
        />
        <p v-if="errors.name" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.name }}</p>
      </div>

      <!-- Display Name -->
      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_role_display_name') }} <span class="text-rose-500">*</span></label>
        <input
          v-model="form.displayName"
          type="text"
          :placeholder="t('l_role_display_name_placeholder')"
          @input="delete errors.displayName"
          :class="[
            'w-full py-2 px-3 rounded-xl border focus:outline-hidden',
            errors.displayName ? 'bg-rose-50/50 border-rose-400 focus:border-rose-500' : 'bg-slate-50 border-slate-200 focus:border-indigo-500',
          ]"
        />
        <p v-if="errors.displayName" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.displayName }}</p>
      </div>

      <!-- Description -->
      <div>
        <label class="block font-semibold text-slate-700 mb-1">{{ t('l_role_description') }}</label>
        <textarea
          v-model="form.description"
          rows="2"
          :placeholder="t('l_role_description_placeholder')"
          class="w-full py-2 px-3 bg-slate-50 border border-slate-200 rounded-xl"
        />
      </div>
    </form>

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
        <span v-else>{{ editingRole ? t('b_save') : t('b_create_role') }}</span>
      </button>
    </template>
  </BaseModal>
</template>
