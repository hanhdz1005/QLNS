<script setup lang="ts">
import { ref, reactive, onMounted, watch } from 'vue';
import { useAuthStore } from '@/stores/auth';
import { useToastStore } from '@/stores/toast';
import { useI18n } from '@/locales';
import { departmentApi } from '@/api/department.api';
import { employeeApi } from '@/api/employee.api';
import type { DepartmentDto, AddDepartmentDto, EmployeeDto } from '@/types';
import { formatDate } from '@/utils/formatters';
import BasePagination from '@/components/BasePagination.vue';
import ConfirmModal from '@/components/ConfirmModal.vue';
import ExcelImportActions from '@/components/ExcelImportActions.vue';
import ExcelImportResultModal from '@/components/ExcelImportResultModal.vue';
import { useExcelImport } from '@/composables/useExcelImport';
import DepartmentFormModal from './department/components/DepartmentFormModal.vue';
import { Building2, Search, Plus, Edit, Trash2, UserCheck } from 'lucide-vue-next';

const authStore = useAuthStore();
const toastStore = useToastStore();
const { t } = useI18n();

const loading = ref(false);
const departments = ref<DepartmentDto[]>([]);
const allEmployees = ref<EmployeeDto[]>([]);
const pageIndex = ref(1);
const pageSize = ref(10);
const totalCount = ref(0);
const totalPages = ref(1);
const search = ref('');

const fetchDepartments = async () => {
  loading.value = true;
  try {
    const res = await departmentApi.getFilter(pageIndex.value, pageSize.value, search.value.trim());
    if (res.isSuccess && res.data) {
      departments.value = res.data.items || [];
      totalCount.value = res.data.totalCount;
      totalPages.value = res.data.totalPages;
    }
  } catch {
    toastStore.error(t('e_load_departments_failed'));
  } finally {
    loading.value = false;
  }
};

const loadCandidates = async () => {
  try {
    const empRes = await employeeApi.getAll();
    if (empRes.isSuccess && empRes.data?.items) {
      allEmployees.value = empRes.data.items;
    }
  } catch {
    // ignore
  }
};

let searchTimeout: ReturnType<typeof setTimeout> | null = null;
watch(search, () => {
  if (searchTimeout) clearTimeout(searchTimeout);
  searchTimeout = setTimeout(() => {
    pageIndex.value = 1;
    fetchDepartments();
  }, 400);
});

onMounted(async () => {
  await Promise.all([fetchDepartments(), loadCandidates()]);
});

// Detail / Add / Edit Modal
const showModal = ref(false);
const isEditing = ref(false);
const editingId = ref<string | null>(null);
const formLoading = ref(false);

const formData = reactive<AddDepartmentDto>({
  departmentName: '',
  description: '',
  managerEmployeeId: null,
});

const openAddModal = () => {
  isEditing.value = false;
  editingId.value = null;
  formData.departmentName = '';
  formData.description = '';
  formData.managerEmployeeId = null;
  showModal.value = true;
  loadCandidates();
};

const openEditModal = (d: DepartmentDto) => {
  isEditing.value = true;
  editingId.value = d.id;
  formData.departmentName = d.departmentName;
  formData.description = d.description || '';
  formData.managerEmployeeId = d.managerEmployeeId || null;
  showModal.value = true;
  loadCandidates();
};

const handleSubmit = async () => {
  if (!formData.departmentName.trim()) {
    toastStore.warning(t('e_enter_department_name'));
    return;
  }
  if (allEmployees.value.length > 0 && !formData.managerEmployeeId) {
    toastStore.warning(t('e_dept_manager_required'));
    return;
  }

  formLoading.value = true;
  try {
    const payload: AddDepartmentDto = {
      departmentName: formData.departmentName.trim(),
      description: formData.description?.trim() || '',
      managerEmployeeId: formData.managerEmployeeId || null,
    };

    if (isEditing.value && editingId.value) {
      const res = await departmentApi.update(editingId.value, payload);
      if (res.isSuccess) {
        toastStore.success(t('t_department_updated'));
        showModal.value = false;
        fetchDepartments();
      }
    } else {
      const res = await departmentApi.add(payload);
      if (res.isSuccess) {
        toastStore.success(t('t_department_added'));
        showModal.value = false;
        fetchDepartments();
      }
    }
  } catch (err: unknown) {
    const msg =
      (err as { response?: { data?: { message?: string } } })?.response?.data?.message ||
      t('e_save_department_failed');
    toastStore.error(msg);
  } finally {
    formLoading.value = false;
  }
};

// Delete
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
    const res = await departmentApi.delete(deleteTargetId.value);
    if (res.isSuccess) {
      toastStore.success(t('t_department_deleted'));
      showDeleteModal.value = false;
      fetchDepartments();
    }
  } catch (err: unknown) {
    const msg =
      (err as { response?: { data?: { message?: string } } })?.response?.data?.message ||
      t('e_delete_department_failed');
    toastStore.error(msg);
  } finally {
    deleteLoading.value = false;
  }
};
const { importingExcel, showImportResultModal, importResult, handleDownloadTemplate, handleImportExcel } =
  useExcelImport({
    downloadTemplate: departmentApi.downloadExcelTemplate,
    importExcel: departmentApi.importExcel,
    templateFilename: 'Mau_nhap_danh_sach_phong_ban.xlsx',
    onSuccess: fetchDepartments,
  });
</script>

<template>
  <div class="space-y-4 sm:space-y-5">
    <!-- Header -->
    <div class="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-3 shrink-0">
      <div>
        <h1 class="text-lg sm:text-xl font-bold text-slate-800 tracking-tight flex items-center gap-2.5">
          <Building2 class="w-5 h-5 text-indigo-600" />
          {{ t('l_department_management_title') }}
        </h1>
        <p class="text-xs text-slate-500 hidden sm:block mt-0.5">
          {{ t('l_departments_subtitle') }}
        </p>
      </div>

      <div v-if="authStore.canManageRolesAndPositions" class="flex flex-wrap items-center gap-2">
        <ExcelImportActions
          :importing="importingExcel"
          @download-template="handleDownloadTemplate"
          @import-file="handleImportExcel"
        />
        <button
          @click="openAddModal"
          class="inline-flex items-center gap-2 px-3.5 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl text-xs sm:text-sm font-semibold shadow-md shadow-indigo-600/20 transition-colors"
        >
          <Plus class="w-4 h-4" />
          {{ t('b_add_department') }}
        </button>
      </div>
    </div>

    <!-- Search Toolbar -->
    <div class="bg-white p-3 sm:p-4 rounded-2xl border border-slate-200/80 shadow-xs flex items-center justify-between shrink-0">
      <div class="relative w-full max-w-sm">
        <Search class="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
        <input
          v-model="search"
          type="text"
          :placeholder="t('l_search_department_placeholder')"
          class="w-full pl-10 pr-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-xs sm:text-sm text-slate-800 placeholder-slate-400 focus:outline-hidden focus:ring-1 focus:ring-indigo-500 focus:border-indigo-500"
        />
      </div>
    </div>

    <!-- Department Table -->
    <div class="bg-white rounded-2xl border border-slate-200/80 shadow-xs overflow-hidden">
      <div class="overflow-x-auto">
        <table class="w-full text-left border-collapse text-xs">
          <thead>
            <tr class="bg-slate-50/90 border-b border-slate-200/80 text-slate-500 font-semibold uppercase tracking-wider">
              <th class="py-3 px-4">{{ t('l_department_name') }}</th>
              <th class="py-3 px-4">{{ t('l_department_code') }}</th>
              <th class="py-3 px-4">{{ t('l_dept_manager_label') }}</th>
              <th class="py-3 px-4">{{ t('l_established_date') }}</th>
              <th class="py-3 px-4 text-right">{{ t('l_actions') }}</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100">
            <tr v-if="loading">
              <td colspan="5" class="py-10 text-center text-slate-400">
                {{ t('l_loading_departments') }}
              </td>
            </tr>

            <tr v-else-if="departments.length === 0">
              <td colspan="5" class="py-10 text-center text-slate-400">
                {{ t('l_no_departments') }}
              </td>
            </tr>

            <tr
              v-for="dept in departments"
              :key="dept.id"
              class="hover:bg-slate-50/60 transition-colors"
            >
              <td class="py-3 px-4">
                <div class="font-semibold text-slate-800 text-xs sm:text-sm">{{ dept.departmentName }}</div>
                <div class="text-[11px] text-slate-400 truncate max-w-xs">{{ dept.description || t('l_no_description') }}</div>
              </td>

              <td class="py-3 px-4 font-mono text-indigo-600 font-medium">
                {{ dept.code || '—' }}
              </td>

              <td class="py-3 px-4">
                <span
                  v-if="dept.managerEmployeeName"
                  class="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg bg-indigo-50 text-indigo-700 font-semibold border border-indigo-100"
                >
                  <UserCheck class="w-3.5 h-3.5" />
                  {{ dept.managerEmployeeName }}
                </span>
                <span v-else class="px-2 py-0.5 rounded-lg bg-amber-50 text-amber-700 border border-amber-200 font-semibold">
                  {{ t('l_dept_hr_unassigned') }}
                </span>
              </td>

              <td class="py-3 px-4 text-slate-500">
                {{ formatDate(dept.createDate) }}
              </td>

              <td class="py-3 px-4 text-right">
                <div v-if="authStore.canManageRolesAndPositions" class="inline-flex items-center gap-1">
                  <button
                    @click="openEditModal(dept)"
                    :title="t('b_edit')"
                    class="p-1.5 text-slate-500 hover:text-amber-600 hover:bg-amber-50 rounded-lg transition-colors"
                  >
                    <Edit class="w-4 h-4" />
                  </button>

                  <button
                    @click="confirmDelete(dept.id)"
                    :title="t('b_delete')"
                    class="p-1.5 text-slate-500 hover:text-rose-600 hover:bg-rose-50 rounded-lg transition-colors"
                  >
                    <Trash2 class="w-4 h-4" />
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <BasePagination
        :page-index="pageIndex"
        :page-size="pageSize"
        :total-count="totalCount"
        :total-pages="totalPages"
        @change-page="(p) => { pageIndex = p; fetchDepartments(); }"
      />
    </div>

    <!-- Detail & Edit Department Modal -->
    <DepartmentFormModal
      v-model="showModal"
      :is-editing="isEditing"
      :form-data="formData"
      :all-employees="allEmployees"
      :loading="formLoading"
      @submit="handleSubmit"
    />

    <ExcelImportResultModal v-model="showImportResultModal" :result="importResult" />

    <!-- Delete Confirm -->
    <ConfirmModal
      v-model="showDeleteModal"
      :title="t('l_confirm_delete_department_title')"
      :message="t('l_confirm_delete_department_msg')"
      :loading="deleteLoading"
      @confirm="handleDelete"
    />
  </div>
</template>
