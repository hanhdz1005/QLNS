<script setup lang="ts">
import { ref } from 'vue';
import { useI18n } from '@/locales';
import { FileSpreadsheet, Upload } from 'lucide-vue-next';

defineProps<{
  importing?: boolean;
}>();

const emit = defineEmits<{
  (e: 'downloadTemplate'): void;
  (e: 'importFile', file: File): void;
}>();

const { t } = useI18n();
const excelInputRef = ref<HTMLInputElement | null>(null);

const triggerExcelPick = () => {
  excelInputRef.value?.click();
};

const onFileChange = (event: Event) => {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  if (file) {
    emit('importFile', file);
  }
  input.value = '';
};
</script>

<template>
  <button
    type="button"
    @click="emit('downloadTemplate')"
    class="inline-flex items-center gap-1.5 px-3 py-2 bg-emerald-50 hover:bg-emerald-100 text-emerald-700 border border-emerald-200 rounded-xl text-xs font-semibold shadow-2xs transition-colors"
  >
    <FileSpreadsheet class="w-4 h-4" />
    {{ t('b_download_excel_template') }}
  </button>

  <button
    type="button"
    :disabled="importing"
    @click="triggerExcelPick"
    class="inline-flex items-center gap-1.5 px-3 py-2 bg-amber-50 hover:bg-amber-100 text-amber-800 border border-amber-200 rounded-xl text-xs font-semibold shadow-2xs transition-colors disabled:opacity-50"
  >
    <Upload class="w-4 h-4" />
    {{ importing ? t('b_saving') : t('b_import_excel') }}
  </button>

  <input
    ref="excelInputRef"
    type="file"
    accept=".xlsx"
    class="hidden"
    @change="onFileChange"
  />
</template>
