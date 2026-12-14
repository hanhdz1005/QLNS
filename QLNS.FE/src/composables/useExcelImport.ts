import { ref } from 'vue';
import { exportApi } from '@/api/export.api';
import { useToastStore } from '@/stores/toast';
import { useI18n } from '@/locales';
import type { ApiResponse, ExcelImportResultDto } from '@/types';

interface UseExcelImportOptions {
  downloadTemplate: () => Promise<Blob>;
  importExcel: (file: File) => Promise<ApiResponse<ExcelImportResultDto>>;
  templateFilename: string;
  onSuccess: () => void;
}

export function useExcelImport(options: UseExcelImportOptions) {
  const toastStore = useToastStore();
  const { t } = useI18n();

  const importingExcel = ref(false);
  const showImportResultModal = ref(false);
  const importResult = ref<ExcelImportResultDto | null>(null);

  const handleDownloadTemplate = async () => {
    try {
      const blob = await options.downloadTemplate();
      exportApi.downloadBlob(blob, options.templateFilename);
      toastStore.success(t('t_excel_template_downloaded'));
    } catch {
      toastStore.error(t('e_export_failed'));
    }
  };

  const handleImportExcel = async (file: File) => {
    importingExcel.value = true;
    try {
      const res = await options.importExcel(file);
      if (res.isSuccess && res.data) {
        importResult.value = res.data;
        showImportResultModal.value = true;
        if (res.data.importedCount > 0) {
          toastStore.success(`${t('t_excel_import_generic_success')} (${res.data.importedCount})`);
          options.onSuccess();
        }
      } else {
        toastStore.error(res.message || t('e_excel_invalid_format'));
      }
    } catch (err: unknown) {
      const msg =
        (err as { response?: { data?: { message?: string } } })?.response?.data?.message ||
        t('e_excel_invalid_format');
      toastStore.error(msg);
    } finally {
      importingExcel.value = false;
    }
  };

  return {
    importingExcel,
    showImportResultModal,
    importResult,
    handleDownloadTemplate,
    handleImportExcel,
  };
}
