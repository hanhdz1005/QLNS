<script setup lang="ts">
import { ref, onMounted, watch } from 'vue';
import { useAuthStore } from '@/stores/auth';
import { useToastStore } from '@/stores/toast';
import { useI18n } from '@/locales';
import { attendanceApi } from '@/api/attendance.api';
import type { AttendanceDto } from '@/types';
import { usePagination } from '@/composables/usePagination';
import AttendanceFaceScanner from './attendance/components/AttendanceFaceScanner.vue';
import FirstTimeFaceModal from './attendance/components/FirstTimeFaceModal.vue';
import AttendanceRecordsTable from './attendance/components/AttendanceRecordsTable.vue';
import MyAttendanceTable from './attendance/components/MyAttendanceTable.vue';
import BasePagination from '@/components/BasePagination.vue';
import { CalendarCheck2, ScanFace, Search, User, ShieldCheck } from 'lucide-vue-next';

const authStore = useAuthStore();
const toastStore = useToastStore();
const { t } = useI18n();

const activeTab = ref<'kiosk' | 'records' | 'my-attendance'>(
  authStore.canViewAttendanceRecords ? 'records' : 'kiosk'
);
const showUpdateFaceModal = ref(false);

const { pageIndex, pageSize, totalCount, totalPages, setPaginationData, onPageChange, resetPage } =
  usePagination(10);
const search = ref('');
const loading = ref(false);
const attendanceList = ref<AttendanceDto[]>([]);

const fetchRecords = async () => {
  loading.value = true;
  try {
    const res = await attendanceApi.getFilter(pageIndex.value, pageSize.value, search.value.trim());
    if (res.isSuccess && res.data) {
      attendanceList.value = res.data.items || [];
      setPaginationData(res.data.totalCount, res.data.totalPages);
    }
  } catch {
    toastStore.error(t('e_load_failed'));
  } finally {
    loading.value = false;
  }
};

const myAttendance = ref<AttendanceDto[]>([]);
const myMonth = ref(new Date().getMonth() + 1);
const myYear = ref(new Date().getFullYear());
const myLoading = ref(false);

const fetchMyAttendance = async () => {
  myLoading.value = true;
  try {
    const res = await attendanceApi.getMyAttendance(myMonth.value, myYear.value);
    if (res.isSuccess && res.data) {
      myAttendance.value = res.data;
    }
  } catch {
    // ignore
  } finally {
    myLoading.value = false;
  }
};

let searchTimeout: ReturnType<typeof setTimeout> | null = null;
watch(search, () => {
  if (searchTimeout) clearTimeout(searchTimeout);
  searchTimeout = setTimeout(() => {
    resetPage();
    fetchRecords();
  }, 400);
});

watch(activeTab, (tab) => {
  if (tab === 'records') fetchRecords();
  if (tab === 'my-attendance') fetchMyAttendance();
});

onMounted(() => {
  if (authStore.canViewAttendanceRecords) {
    fetchRecords();
  }
});
</script>

<template>
  <div class="space-y-4 sm:space-y-5">
    <!-- Header Page Actions -->
    <div class="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-3 shrink-0">
      <div>
        <h1 class="text-lg sm:text-xl font-bold text-slate-800 tracking-tight flex items-center gap-2.5">
          <CalendarCheck2 class="w-5 h-5 text-indigo-600" />
          {{ t('n_attendance') }}
        </h1>
        <p class="text-xs text-slate-500 hidden sm:block mt-0.5">
          {{ t('l_attendance_subtitle') }}
        </p>
      </div>

      <!-- Navigation Tabs -->
      <div class="flex items-center p-1 bg-slate-200/80 rounded-xl text-xs sm:text-sm font-semibold">
        <button
          v-if="authStore.canViewAttendanceRecords"
          @click="activeTab = 'records'"
          :class="[
            'flex items-center gap-2 px-3.5 py-1.5 rounded-lg transition-all',
            activeTab === 'records' ? 'bg-white text-indigo-700 shadow-xs' : 'text-slate-600 hover:text-slate-900',
          ]"
        >
          <CalendarCheck2 class="w-4 h-4" />
          {{ t('l_tab_attendance_records') }}
        </button>

        <button
          @click="activeTab = 'kiosk'"
          :class="[
            'flex items-center gap-2 px-3.5 py-1.5 rounded-lg transition-all',
            activeTab === 'kiosk' ? 'bg-white text-indigo-700 shadow-xs' : 'text-slate-600 hover:text-slate-900',
          ]"
        >
          <ScanFace class="w-4 h-4" />
          {{ t('b_open_face_scanner') }}
        </button>

        <button
          @click="activeTab = 'my-attendance'"
          :class="[
            'flex items-center gap-2 px-3.5 py-1.5 rounded-lg transition-all',
            activeTab === 'my-attendance' ? 'bg-white text-indigo-700 shadow-xs' : 'text-slate-600 hover:text-slate-900',
          ]"
        >
          <User class="w-4 h-4" />
          {{ t('l_tab_my_attendance') }}
        </button>
      </div>
    </div>

    <!-- Tab 1: Records Table (Strictly Read-Only: No Edit/Delete) -->
    <div v-if="activeTab === 'records'" class="space-y-4 sm:space-y-5">
      <div class="bg-white p-3 sm:p-4 rounded-2xl border border-slate-200/80 shadow-xs flex flex-col sm:flex-row items-center justify-between gap-3 shrink-0">
        <div class="relative w-full sm:w-80">
          <Search class="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
          <input
            v-model="search"
            type="text"
            :placeholder="t('l_search_placeholder')"
            class="w-full pl-10 pr-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-xs sm:text-sm text-slate-800 placeholder-slate-400 focus:outline-hidden focus:ring-1 focus:ring-indigo-500 focus:border-indigo-500 transition-all"
          />
        </div>

        <div class="inline-flex items-center gap-2 px-3 py-1.5 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-600 font-medium">
          <ShieldCheck class="w-4 h-4 text-indigo-600 shrink-0" />
          <span>{{ t('l_attendance_readonly_notice') }}</span>
        </div>
      </div>

      <div class="bg-white rounded-2xl border border-slate-200/80 shadow-xs overflow-hidden">
        <AttendanceRecordsTable :records="attendanceList" :loading="loading" />

        <BasePagination
          :page-index="pageIndex"
          :page-size="pageSize"
          :total-count="totalCount"
          :total-pages="totalPages"
          @change-page="(p) => { onPageChange(p); fetchRecords(); }"
        />
      </div>
    </div>

    <!-- Tab 2: Face Recognition Attendance -->
    <div v-else-if="activeTab === 'kiosk'" class="py-2 flex items-center justify-center">
      <AttendanceFaceScanner
        @record-updated="() => { if (authStore.canViewAttendanceRecords) fetchRecords(); }"
        @open-update-face="showUpdateFaceModal = true"
      />
    </div>

    <!-- Tab 3: My Attendance -->
    <div v-else-if="activeTab === 'my-attendance'">
      <MyAttendanceTable
        :my-attendance="myAttendance"
        :loading="myLoading"
        v-model:month="myMonth"
        v-model:year="myYear"
        @reload="fetchMyAttendance"
      />
    </div>

    <FirstTimeFaceModal
      :show="showUpdateFaceModal"
      :mandatory="false"
      @close="showUpdateFaceModal = false"
    />
  </div>
</template>
