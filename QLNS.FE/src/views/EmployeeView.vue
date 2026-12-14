<script setup lang="ts">
import { ref, reactive, onMounted, computed, watch } from 'vue';
import { useRouter } from 'vue-router';
import { useAuthStore } from '@/stores/auth';
import { useCompanySettingsStore } from '@/stores/companySettings';
import { useToastStore } from '@/stores/toast';
import { employeeApi } from '@/api/employee.api';
import { departmentApi } from '@/api/department.api';
import { positionApi } from '@/api/position.api';
import { exportApi } from '@/api/export.api';
import type { EmployeeDto, AddEmployeeDto, DepartmentDto, PositionDto, ExcelImportResultDto } from '@/types';
import { Gender, EmployeeStatus } from '@/types';
import { usePagination } from '@/composables/usePagination';
import EmployeeFilterBar from './employee/components/EmployeeFilterBar.vue';
import EmployeeTable from './employee/components/EmployeeTable.vue';
import EmployeeFormModal from './employee/components/EmployeeFormModal.vue';
import BaseModal from '@/components/BaseModal.vue';
import BasePagination from '@/components/BasePagination.vue';
import ConfirmModal from '@/components/ConfirmModal.vue';
import { useI18n } from '@/locales';

const router = useRouter();
const authStore = useAuthStore();
const settingsStore = useCompanySettingsStore();
const toastStore = useToastStore();
const { t } = useI18n();

const { pageIndex, pageSize, totalCount, totalPages, setPaginationData, onPageChange, resetPage } = usePagination(10);

const loading = ref(false);
const employees = ref<EmployeeDto[]>([]);
const departments = ref<DepartmentDto[]>([]);
const positions = ref<PositionDto[]>([]);
const search = ref('');
const selectedDepartment = ref<string>('');

const loadDepartmentsAndPositions = async () => {
  try {
    const [deptRes, posRes] = await Promise.all([
      departmentApi.getAll(),
      positionApi.getAll(),
    ]);
    if (deptRes.isSuccess && deptRes.data?.items) {
      departments.value = deptRes.data.items;
    }
    if (posRes.isSuccess && posRes.data?.items) {
      positions.value = posRes.data.items;
    }
  } catch (error) {
    console.error('Failed to load depts/positions:', error);
  }
};

const fetchEmployees = async () => {
  loading.value = true;
  try {
    const res = await employeeApi.getFilter(pageIndex.value, pageSize.value, search.value.trim());
    if (res.isSuccess && res.data) {
      employees.value = res.data.items || [];
      setPaginationData(res.data.totalCount, res.data.totalPages);
    }
  } catch {
    toastStore.error(t('e_load_failed'));
  } finally {
    loading.value = false;
  }
};

const filteredEmployees = computed(() => {
  if (!selectedDepartment.value) return employees.value;
  return employees.value.filter((e) => e.departmentId === selectedDepartment.value);
});

let searchTimeout: ReturnType<typeof setTimeout> | null = null;
watch(search, () => {
  if (searchTimeout) clearTimeout(searchTimeout);
  searchTimeout = setTimeout(() => {
    resetPage();
    fetchEmployees();
  }, 400);
});

onMounted(async () => {
  await Promise.all([loadDepartmentsAndPositions(), settingsStore.fetchSettings()]);
  await fetchEmployees();
});

// Modal: Add / Edit
const showFormModal = ref(false);
const isEditing = ref(false);
const editingId = ref<string | null>(null);
const formLoading = ref(false);

const formData = reactive<AddEmployeeDto>({
  fullName: '',
  dateOfBirth: '',
  gender: Gender.Male,
  phoneNumber: '',
  email: '',
  address: '',
  departmentId: '',
  positionId: '',
  joinDate: new Date().toISOString().slice(0, 10),
  status: EmployeeStatus.Active,
  citizenId: '',
  citizenIdIssueDate: '',
  citizenIdIssuePlace: '',
  taxCode: '',
  socialInsuranceNumber: '',
  dependentsCount: 0,
  bankAccountNumber: '',
  bankName: '',
  bankBranch: '',
  emergencyContactName: '',
  emergencyContactPhone: '',
  emergencyContactRelationship: '',
  managerId: undefined,
  workShiftId: undefined,
});

const openAddModal = () => {
  isEditing.value = false;
  editingId.value = null;
  const defaultShift = settingsStore.shifts.find((s) => s.isDefault) || settingsStore.shifts[0];
  Object.assign(formData, {
    fullName: '',
    dateOfBirth: '2000-01-01',
    gender: Gender.Male,
    phoneNumber: '',
    email: '',
    address: '',
    departmentId: departments.value[0]?.id || '',
    positionId: positions.value[0]?.id || '',
    joinDate: new Date().toISOString().slice(0, 10),
    status: EmployeeStatus.Active,
    citizenId: '',
    citizenIdIssueDate: '',
    citizenIdIssuePlace: '',
    taxCode: '',
    socialInsuranceNumber: '',
    dependentsCount: 0,
    bankAccountNumber: '',
    bankName: '',
    bankBranch: '',
    emergencyContactName: '',
    emergencyContactPhone: '',
    emergencyContactRelationship: '',
    managerId: undefined,
    workShiftId: defaultShift?.id,
  });
  showFormModal.value = true;
};

const openEditModal = (emp: EmployeeDto) => {
  isEditing.value = true;
  editingId.value = emp.id;
  const defaultShift = settingsStore.shifts.find((s) => s.isDefault) || settingsStore.shifts[0];
  Object.assign(formData, {
    fullName: emp.fullName,
    dateOfBirth: emp.dateOfBirth?.split('T')[0] || '',
    gender: emp.gender,
    phoneNumber: emp.phoneNumber,
    email: emp.email,
    address: emp.address,
    departmentId: emp.departmentId,
    positionId: emp.positionId,
    joinDate: emp.joinDate?.split('T')[0] || '',
    status: emp.status,
    citizenId: emp.citizenId || '',
    citizenIdIssueDate: emp.citizenIdIssueDate?.split('T')[0] || '',
    citizenIdIssuePlace: emp.citizenIdIssuePlace || '',
    taxCode: emp.taxCode || '',
    socialInsuranceNumber: emp.socialInsuranceNumber || '',
    dependentsCount: emp.dependentsCount || 0,
    bankAccountNumber: emp.bankAccountNumber || '',
    bankName: emp.bankName || '',
    bankBranch: emp.bankBranch || '',
    emergencyContactName: emp.emergencyContactName || '',
    emergencyContactPhone: emp.emergencyContactPhone || '',
    emergencyContactRelationship: emp.emergencyContactRelationship || '',
    managerId: emp.managerId || undefined,
    workShiftId: emp.workShiftId || defaultShift?.id,
  });
  showFormModal.value = true;
};

const handleSubmit = async () => {
  if (!formData.fullName || !formData.email || !formData.phoneNumber) {
    toastStore.warning(t('e_required_fields'));
    return;
  }

  formLoading.value = true;
  try {
    const payload: AddEmployeeDto = {
      ...formData,
      citizenIdIssueDate: formData.citizenIdIssueDate || undefined,
      managerId: formData.managerId ? formData.managerId : undefined,
    };

    if (isEditing.value && editingId.value) {
      const res = await employeeApi.update(editingId.value, payload);
      if (res.isSuccess) {
        toastStore.success(t('t_employee_updated'));
        showFormModal.value = false;
        fetchEmployees();
      }
    } else {
      const res = await employeeApi.add(payload);
      if (res.isSuccess) {
        toastStore.success(t('t_employee_added'));
        showFormModal.value = false;
        fetchEmployees();
      }
    }
  } catch (error: any) {
    const msg = error.response?.data?.message || t('e_save_failed');
    toastStore.error(msg);
  } finally {
    formLoading.value = false;
  }
};

// Navigate to Employee Detail Page
const openDetail = (emp: EmployeeDto) => {
  router.push(`/employees/${emp.id}`);
};

const showDeleteModal = ref(false);
const deleteTargetId = ref<string | null>(null);
const deleteLoading = ref(false);

const confirmDelete = (id: string) => {
  deleteTargetId.value = id;
  showDeleteModal.value = true;
};

const handleDelete = async () => {
  if (!deleteTargetId.value) return;
  deleteLoading.value = true;
  try {
    const res = await employeeApi.delete(deleteTargetId.value);
    if (res.isSuccess) {
      toastStore.success(t('t_employee_deleted'));
      showDeleteModal.value = false;
      fetchEmployees();
    }
  } catch (error: any) {
    const msg = error.response?.data?.message || t('e_delete_failed');
    toastStore.error(msg);
  } finally {
    deleteLoading.value = false;
  }
};

const exportCsv = async () => {
  try {
    const blob = await exportApi.exportEmployeeCsv();
    exportApi.downloadBlob(blob, `Danh_sach_nhan_vien_${new Date().toISOString().slice(0, 10)}.csv`);
    toastStore.success(t('t_export_success'));
  } catch {
    toastStore.error(t('e_export_failed'));
  }
};

// Excel Template Download & Bulk Import
const importingExcel = ref(false);
const showImportResultModal = ref(false);
const importResult = ref<ExcelImportResultDto | null>(null);

const handleDownloadExcelTemplate = async () => {
  try {
    const blob = await employeeApi.downloadExcelTemplate();
    exportApi.downloadBlob(blob, 'Mau_nhap_danh_sach_nhan_vien.xlsx');
    toastStore.success(t('t_excel_template_downloaded'));
  } catch {
    toastStore.error(t('e_export_failed'));
  }
};

const handleImportExcel = async (file: File) => {
  importingExcel.value = true;
  try {
    const res = await employeeApi.importExcel(file);
    if (res.isSuccess && res.data) {
      importResult.value = res.data;
      showImportResultModal.value = true;
      if (res.data.importedCount > 0) {
        toastStore.success(`${t('t_excel_import_success')} (${res.data.importedCount})`);
        fetchEmployees();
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
</script>

<template>
  <div class="space-y-4 sm:space-y-5">
    <!-- Filter Toolbar -->
    <EmployeeFilterBar
      :departments="departments"
      v-model:search="search"
      v-model:selected-department="selectedDepartment"
      :is-admin="authStore.canManageHR"
      :can-import-excel="authStore.canManageRolesAndPositions"
      :importing-excel="importingExcel"
      @open-add="openAddModal"
      @export-csv="exportCsv"
      @download-excel-template="handleDownloadExcelTemplate"
      @import-excel="handleImportExcel"
    />

    <!-- Main Table Container -->
    <div class="bg-white rounded-2xl border border-slate-200/80 shadow-xs overflow-hidden">
      <EmployeeTable
        :employees="filteredEmployees"
        :loading="loading"
        :is-admin="authStore.canManageHR"
        @view-detail="openDetail"
        @edit="openEditModal"
        @delete="confirmDelete"
      />

      <BasePagination
        :page-index="pageIndex"
        :page-size="pageSize"
        :total-count="totalCount"
        :total-pages="totalPages"
        @change-page="(p) => { onPageChange(p); fetchEmployees(); }"
      />
    </div>

    <!-- Modals -->
    <EmployeeFormModal
      v-model="showFormModal"
      :is-editing="isEditing"
      :form-data="formData"
      :departments="departments"
      :positions="positions"
      :shifts="settingsStore.shifts"
      :loading="formLoading"
      @submit="handleSubmit"
    />

    <BaseModal
      v-model="showImportResultModal"
      :title="t('l_excel_import_result_title')"
      max-width="lg"
    >
      <div v-if="importResult" class="space-y-3 text-xs">
        <div class="grid grid-cols-2 gap-3">
          <div class="p-3 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-800">
            <span class="block text-[11px]">{{ t('l_excel_imported_count') }}</span>
            <strong class="text-xl font-bold">{{ importResult.importedCount }}</strong>
          </div>
          <div class="p-3 rounded-xl bg-amber-50 border border-amber-200 text-amber-800">
            <span class="block text-[11px]">{{ t('l_excel_skipped_count') }}</span>
            <strong class="text-xl font-bold">{{ importResult.skippedCount }}</strong>
          </div>
        </div>
        <div v-if="importResult.errors.length > 0" class="max-h-48 overflow-y-auto p-3 rounded-xl bg-rose-50 border border-rose-200 space-y-1 text-rose-700">
          <p v-for="(err, idx) in importResult.errors" :key="idx">• {{ err }}</p>
        </div>
      </div>
      <template #footer>
        <button
          type="button"
          @click="showImportResultModal = false"
          class="px-4 py-2 bg-indigo-600 text-white rounded-xl text-xs font-semibold"
        >
          {{ t('b_close') }}
        </button>
      </template>
    </BaseModal>

    <ConfirmModal
      v-model="showDeleteModal"
      :title="t('l_confirm_delete_employee_title')"
      :message="t('l_confirm_delete_employee_msg')"
      :loading="deleteLoading"
      @confirm="handleDelete"
    />
  </div>
</template>
