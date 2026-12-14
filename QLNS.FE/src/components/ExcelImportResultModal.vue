<script setup lang="ts">
import type { ExcelImportResultDto } from '@/types';
import { useI18n } from '@/locales';
import BaseModal from '@/components/BaseModal.vue';

defineProps<{
  modelValue: boolean;
  result: ExcelImportResultDto | null;
  title?: string;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', val: boolean): void;
}>();

const { t } = useI18n();
</script>

<template>
  <BaseModal
    :model-value="modelValue"
    @update:model-value="emit('update:modelValue', $event)"
    :title="title || t('l_excel_import_result_generic')"
    max-width="lg"
  >
    <div v-if="result" class="space-y-3 text-xs">
      <div class="grid grid-cols-2 gap-3">
        <div class="p-3 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-800">
          <span class="block text-[11px]">{{ t('l_excel_imported_count') }}</span>
          <strong class="text-xl font-bold">{{ result.importedCount }}</strong>
        </div>
        <div class="p-3 rounded-xl bg-amber-50 border border-amber-200 text-amber-800">
          <span class="block text-[11px]">{{ t('l_excel_skipped_count') }}</span>
          <strong class="text-xl font-bold">{{ result.skippedCount }}</strong>
        </div>
      </div>
      <div
        v-if="result.errors.length > 0"
        class="max-h-48 overflow-y-auto p-3 rounded-xl bg-rose-50 border border-rose-200 space-y-1 text-rose-700"
      >
        <p v-for="(err, idx) in result.errors" :key="idx">• {{ err }}</p>
      </div>
    </div>

    <template #footer>
      <button
        type="button"
        @click="emit('update:modelValue', false)"
        class="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl text-xs font-semibold transition-colors"
      >
        {{ t('b_close') }}
      </button>
    </template>
  </BaseModal>
</template>
