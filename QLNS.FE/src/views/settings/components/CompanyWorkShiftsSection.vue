<script setup lang="ts">
import { ref, reactive } from 'vue';
import { useCompanySettingsStore } from '@/stores/companySettings';
import { useToastStore } from '@/stores/toast';
import { useI18n } from '@/locales';
import type { WorkShiftDto, SaveWorkShiftDto } from '@/types';
import { formatTime } from '@/utils/formatters';
import BaseModal from '@/components/BaseModal.vue';
import ConfirmModal from '@/components/ConfirmModal.vue';
import { Clock, Plus, Edit, Trash2, Star } from 'lucide-vue-next';

defineProps<{
  canEditPolicy: boolean;
}>();

const settingsStore = useCompanySettingsStore();
const toastStore = useToastStore();
const { t } = useI18n();

const showShiftModal = ref(false);
const isEditing = ref(false);
const editingId = ref<string | null>(null);
const saving = ref(false);

const shiftForm = reactive<SaveWorkShiftDto>({
  name: '',
  startTime: '08:30:00',
  endTime: '17:30:00',
  breakMinutes: 60,
  isDefault: false,
});

const toInputTime = (ts?: string) => (ts ? ts.slice(0, 5) : '08:30');
const toApiTime = (hhmm: string) => (hhmm.length === 5 ? `${hhmm}:00` : hhmm);

const startInput = ref('08:30');
const endInput = ref('17:30');
const shiftErrors = reactive<Record<string, string>>({});
const clearShiftErrors = () => Object.keys(shiftErrors).forEach((k) => delete shiftErrors[k]);

const openAddModal = () => {
  isEditing.value = false;
  editingId.value = null;
  shiftForm.name = '';
  startInput.value = '08:30';
  endInput.value = '17:30';
  shiftForm.breakMinutes = 60;
  shiftForm.isDefault = false;
  clearShiftErrors();
  showShiftModal.value = true;
};

const openEditModal = (s: WorkShiftDto) => {
  isEditing.value = true;
  editingId.value = s.id;
  shiftForm.name = s.name;
  startInput.value = toInputTime(s.startTime);
  endInput.value = toInputTime(s.endTime);
  shiftForm.breakMinutes = s.breakMinutes;
  shiftForm.isDefault = s.isDefault;
  clearShiftErrors();
  showShiftModal.value = true;
};

const handleSaveShift = async () => {
  clearShiftErrors();
  if (!shiftForm.name || shiftForm.name.trim().length < 2) {
    shiftErrors.name = t('e_val_shift_name_required');
  }
  if (!startInput.value) shiftErrors.startTime = t('e_required_fields');
  if (!endInput.value || (startInput.value && endInput.value <= startInput.value)) {
    shiftErrors.endTime = t('e_val_end_time_before_start');
  }
  if (shiftForm.breakMinutes < 0 || shiftForm.breakMinutes > 240) {
    shiftErrors.breakMinutes = t('e_val_break_minutes_range');
  }
  if (Object.keys(shiftErrors).length > 0) return;
  saving.value = true;
  try {
    const payload: SaveWorkShiftDto = {
      ...shiftForm,
      startTime: toApiTime(startInput.value),
      endTime: toApiTime(endInput.value),
    };
    const res =
      isEditing.value && editingId.value
        ? await settingsStore.updateShift(editingId.value, payload)
        : await settingsStore.addShift(payload);

    if (res.isSuccess) {
      toastStore.success(t('t_shift_saved'));
      showShiftModal.value = false;
    } else {
      toastStore.error(res.message || t('e_save_failed'));
    }
  } catch (err: unknown) {
    const msg =
      (err as { response?: { data?: { message?: string } } })?.response?.data?.message ||
      t('e_save_failed');
    toastStore.error(msg);
  } finally {
    saving.value = false;
  }
};

const showDeleteModal = ref(false);
const deleteTargetId = ref<string | null>(null);
const deleting = ref(false);

const confirmDelete = (id: string) => {
  deleteTargetId.value = id;
  showDeleteModal.value = true;
};

const handleDeleteShift = async () => {
  if (!deleteTargetId.value) return;
  deleting.value = true;
  try {
    const res = await settingsStore.deleteShift(deleteTargetId.value);
    if (res.isSuccess) {
      toastStore.success(t('t_shift_deleted'));
      showDeleteModal.value = false;
    }
  } catch (err: unknown) {
    const msg =
      (err as { response?: { data?: { message?: string } } })?.response?.data?.message ||
      t('e_delete_failed');
    toastStore.error(msg);
  } finally {
    deleting.value = false;
  }
};
</script>

<template>
  <div class="pt-4 border-t border-slate-100 space-y-3">
    <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
      <div class="flex items-center gap-2">
        <Clock class="w-4 h-4 text-indigo-600" />
        <h3 class="text-xs sm:text-sm font-bold text-slate-800">{{ t('l_work_shifts_title') }}</h3>
      </div>

      <button
        v-if="canEditPolicy"
        type="button"
        @click="openAddModal"
        class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold shadow-xs transition-colors w-fit"
      >
        <Plus class="w-3.5 h-3.5" />
        {{ t('b_add_work_shift') }}
      </button>
    </div>

    <div class="overflow-x-auto rounded-xl border border-slate-200/80">
      <table class="w-full text-left border-collapse text-xs">
        <thead>
          <tr class="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold uppercase tracking-wider">
            <th class="py-2.5 px-3.5">{{ t('l_work_shift_name') }}</th>
            <th class="py-2.5 px-3.5">{{ t('l_work_shift_start') }}</th>
            <th class="py-2.5 px-3.5">{{ t('l_work_shift_end') }}</th>
            <th class="py-2.5 px-3.5">{{ t('l_work_shift_break') }}</th>
            <th class="py-2.5 px-3.5">{{ t('l_work_shift_employees_count') }}</th>
            <th v-if="canEditPolicy" class="py-2.5 px-3.5 text-right">{{ t('l_actions') }}</th>
          </tr>
        </thead>
        <tbody class="divide-y divide-slate-100">
          <tr v-if="settingsStore.shifts.length === 0">
            <td :colspan="canEditPolicy ? 6 : 5" class="py-6 text-center text-slate-400">
              {{ t('l_no_data') }}
            </td>
          </tr>
          <tr v-for="shift in settingsStore.shifts" :key="shift.id" class="hover:bg-slate-50/70">
            <td class="py-2.5 px-3.5 font-semibold text-slate-800">
              <div class="flex items-center gap-2">
                <span>{{ shift.name }}</span>
                <span
                  v-if="shift.isDefault"
                  class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-emerald-50 text-emerald-700 border border-emerald-200 text-[10px] font-bold"
                >
                  <Star class="w-3 h-3" />
                  {{ t('l_work_shift_default') }}
                </span>
              </div>
            </td>
            <td class="py-2.5 px-3.5 font-mono font-bold text-emerald-700">{{ formatTime(shift.startTime) }}</td>
            <td class="py-2.5 px-3.5 font-mono font-bold text-indigo-700">{{ formatTime(shift.endTime) }}</td>
            <td class="py-2.5 px-3.5 font-mono text-slate-600">{{ shift.breakMinutes }}p</td>
            <td class="py-2.5 px-3.5 font-mono text-slate-700">{{ shift.employeeCount }}</td>
            <td v-if="canEditPolicy" class="py-2.5 px-3.5 text-right">
              <div class="inline-flex items-center gap-1">
                <button
                  type="button"
                  @click="openEditModal(shift)"
                  :title="t('b_edit')"
                  class="p-1.5 text-slate-500 hover:text-amber-600 hover:bg-amber-50 rounded-lg transition-colors"
                >
                  <Edit class="w-3.5 h-3.5" />
                </button>
                <button
                  type="button"
                  @click="confirmDelete(shift.id)"
                  :title="t('b_delete')"
                  class="p-1.5 text-slate-500 hover:text-rose-600 hover:bg-rose-50 rounded-lg transition-colors"
                >
                  <Trash2 class="w-3.5 h-3.5" />
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <BaseModal
      v-model="showShiftModal"
      :title="isEditing ? t('b_edit') : t('b_add_work_shift')"
      max-width="md"
    >
      <form novalidate @submit.prevent="handleSaveShift" class="space-y-4 text-xs">
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_work_shift_name') }} <span class="text-rose-500">*</span></label>
          <input
            v-model="shiftForm.name"
            type="text"
            @input="delete shiftErrors.name"
            :class="[
              'w-full py-2 px-3 rounded-xl border focus:bg-white focus:outline-hidden',
              shiftErrors.name ? 'bg-rose-50/50 border-rose-400 focus:border-rose-500' : 'bg-slate-50 border-slate-200 focus:border-indigo-500',
            ]"
          />
          <p v-if="shiftErrors.name" class="text-[11px] font-medium text-rose-600 mt-1">{{ shiftErrors.name }}</p>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_work_shift_start') }} <span class="text-rose-500">*</span></label>
            <input
              v-model="startInput"
              type="time"
              @input="delete shiftErrors.startTime"
              :class="[
                'w-full py-2 px-3 rounded-xl border font-mono focus:outline-hidden',
                shiftErrors.startTime ? 'bg-rose-50/50 border-rose-400' : 'bg-slate-50 border-slate-200',
              ]"
            />
            <p v-if="shiftErrors.startTime" class="text-[11px] font-medium text-rose-600 mt-1">{{ shiftErrors.startTime }}</p>
          </div>
          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_work_shift_end') }} <span class="text-rose-500">*</span></label>
            <input
              v-model="endInput"
              type="time"
              @input="delete shiftErrors.endTime"
              :class="[
                'w-full py-2 px-3 rounded-xl border font-mono focus:outline-hidden',
                shiftErrors.endTime ? 'bg-rose-50/50 border-rose-400' : 'bg-slate-50 border-slate-200',
              ]"
            />
            <p v-if="shiftErrors.endTime" class="text-[11px] font-medium text-rose-600 mt-1">{{ shiftErrors.endTime }}</p>
          </div>
        </div>
        <div>
          <label class="block font-semibold text-slate-700 mb-1">{{ t('l_work_shift_break') }}</label>
          <input
            v-model.number="shiftForm.breakMinutes"
            type="number"
            min="0"
            max="240"
            @input="delete shiftErrors.breakMinutes"
            :class="[
              'w-full py-2 px-3 rounded-xl border font-mono focus:outline-hidden',
              shiftErrors.breakMinutes ? 'bg-rose-50/50 border-rose-400' : 'bg-slate-50 border-slate-200',
            ]"
          />
          <p v-if="shiftErrors.breakMinutes" class="text-[11px] font-medium text-rose-600 mt-1">{{ shiftErrors.breakMinutes }}</p>
        </div>
        <label class="flex items-center gap-2.5 p-3 rounded-xl bg-slate-50 border border-slate-200 cursor-pointer">
          <input v-model="shiftForm.isDefault" type="checkbox" class="w-4 h-4 rounded-sm text-indigo-600" />
          <span class="font-semibold text-slate-800">{{ t('l_work_shift_default') }}</span>
        </label>
      </form>
      <template #footer>
        <button
          type="button"
          @click="showShiftModal = false"
          class="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-xl font-medium text-xs"
        >
          {{ t('b_cancel') }}
        </button>
        <button
          type="button"
          :disabled="saving"
          @click="handleSaveShift"
          class="px-5 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl font-semibold text-xs disabled:opacity-50"
        >
          {{ saving ? t('b_saving') : t('b_confirm_update_setting') }}
        </button>
      </template>
    </BaseModal>

    <ConfirmModal
      v-model="showDeleteModal"
      :title="t('l_confirm_delete_shift_title')"
      :message="t('l_confirm_delete_shift_msg')"
      :loading="deleting"
      @confirm="handleDeleteShift"
    />
  </div>
</template>
