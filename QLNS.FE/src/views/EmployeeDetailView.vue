<script setup lang="ts">
import { ref, onMounted, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useToastStore } from '@/stores/toast';
import { useI18n } from '@/locales';
import { employeeApi } from '@/api/employee.api';
import type { EmployeeDto } from '@/types';
import { formatDate, formatTime, getGenderLabel } from '@/utils/formatters';
import StatusBadge from '@/components/StatusBadge.vue';
import SensitiveValue from '@/components/SensitiveValue.vue';
import {
  ArrowLeft,
  User,
  Building2,
  Briefcase,
  Calendar,
  Clock,
  Mail,
  ShieldCheck,
  CreditCard,
  HeartHandshake,
  Eye,
  EyeOff,
} from 'lucide-vue-next';

const route = useRoute();
const router = useRouter();
const toastStore = useToastStore();
const { t } = useI18n();

const loading = ref(true);
const employee = ref<EmployeeDto | null>(null);
const revealAll = ref(false);

const loadEmployee = async () => {
  const id = route.params.id as string;
  if (!id) {
    employee.value = null;
    loading.value = false;
    return;
  }

  loading.value = true;
  try {
    const res = await employeeApi.getById(id);
    if (res.isSuccess && res.data) {
      employee.value = res.data;
    } else {
      employee.value = null;
    }
  } catch {
    employee.value = null;
    toastStore.error(t('e_load_failed'));
  } finally {
    loading.value = false;
  }
};

watch(() => route.params.id, () => loadEmployee());
onMounted(() => loadEmployee());
</script>

<template>
  <div class="space-y-4 sm:space-y-5">
    <!-- Top Header & Back Button -->
    <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
      <div class="flex items-center gap-3">
        <button
          type="button"
          @click="router.push('/employees')"
          class="inline-flex items-center gap-2 px-3.5 py-2 bg-white hover:bg-slate-50 text-slate-700 border border-slate-200 rounded-xl text-xs sm:text-sm font-semibold shadow-2xs transition-colors"
        >
          <ArrowLeft class="w-4 h-4 text-slate-500" />
          {{ t('b_back_to_employees') }}
        </button>

        <div>
          <h1 class="text-lg sm:text-xl font-bold text-slate-800 tracking-tight flex items-center gap-2">
            <User class="w-5 h-5 text-indigo-600" />
            {{ t('l_employee_detail_modal_title') }}
          </h1>
          <p class="text-xs text-slate-500 hidden sm:block mt-0.5">
            {{ t('l_employee_detail_page_subtitle') }}
          </p>
        </div>
      </div>

      <button
        v-if="employee"
        type="button"
        @click="revealAll = !revealAll"
        class="inline-flex items-center gap-2 px-3.5 py-2 rounded-xl border border-slate-200 bg-white hover:bg-slate-50 text-slate-700 text-xs font-semibold shadow-2xs transition-colors w-fit"
      >
        <EyeOff v-if="revealAll" class="w-4 h-4 text-indigo-600" />
        <Eye v-else class="w-4 h-4 text-indigo-600" />
        {{ revealAll ? t('b_hide_all_sensitive') : t('b_show_all_sensitive') }}
      </button>
    </div>

    <div
      v-if="loading"
      class="bg-white rounded-2xl border border-slate-200/80 p-12 text-center text-xs sm:text-sm text-slate-400 shadow-xs"
    >
      {{ t('l_loading_data') }}
    </div>

    <div
      v-else-if="!employee"
      class="bg-white rounded-2xl border border-slate-200/80 p-12 text-center text-xs sm:text-sm text-slate-400 shadow-xs"
    >
      {{ t('l_employee_not_found') }}
    </div>

    <div v-else class="space-y-4 sm:space-y-5">
      <!-- Profile Banner -->
      <div class="bg-white rounded-2xl p-5 sm:p-6 border border-slate-200/80 shadow-xs flex flex-col sm:flex-row items-center sm:items-start gap-5">
        <div class="w-16 h-16 sm:w-20 sm:h-20 rounded-2xl bg-indigo-600 text-white font-extrabold text-2xl flex items-center justify-center shrink-0 shadow-xs">
          {{ employee.fullName.charAt(0) }}
        </div>

        <div class="flex-1 text-center sm:text-left space-y-1.5 min-w-0">
          <div class="flex flex-col sm:flex-row sm:items-center gap-2.5">
            <h2 class="text-lg sm:text-xl font-bold text-slate-800 truncate">{{ employee.fullName }}</h2>
            <StatusBadge type="employee" :value="employee.status" />
          </div>
          <div class="text-xs sm:text-sm text-indigo-700 font-mono font-semibold">
            {{ t('l_code_abbr') }}: {{ employee.code }}
          </div>
          <div class="text-xs sm:text-sm text-slate-500 flex flex-wrap items-center justify-center sm:justify-start gap-3 pt-1">
            <span class="flex items-center gap-1.5">
              <Building2 class="w-4 h-4 text-slate-400" />
              {{ employee.departmentName || '—' }}
            </span>
            <span>•</span>
            <span class="flex items-center gap-1.5">
              <Briefcase class="w-4 h-4 text-slate-400" />
              {{ employee.positionName || '—' }}
            </span>
            <span>•</span>
            <span class="flex items-center gap-1.5">
              <Clock class="w-4 h-4 text-indigo-500" />
              {{ employee.workShiftName || '—' }}
              <span v-if="employee.workShiftStart && employee.workShiftEnd" class="font-mono text-xs text-slate-400">
                ({{ formatTime(employee.workShiftStart) }} - {{ formatTime(employee.workShiftEnd) }})
              </span>
            </span>
            <span>•</span>
            <span class="flex items-center gap-1.5">
              <Calendar class="w-4 h-4 text-slate-400" />
              {{ t('l_join_date_prefix') }}: {{ formatDate(employee.joinDate) }}
            </span>
          </div>
        </div>
      </div>

      <!-- 4 Detail Cards with Sensitive Show/Hide -->
      <div class="grid grid-cols-1 md:grid-cols-2 gap-4 sm:gap-5">
        <div class="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-3 text-xs sm:text-sm">
          <h3 class="font-bold text-indigo-700 text-xs sm:text-sm uppercase tracking-wider border-b border-slate-100 pb-2.5 flex items-center gap-2">
            <Mail class="w-4 h-4 text-indigo-600" />
            {{ t('l_tab_general') }}
          </h3>
          <div class="space-y-2">
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_gender') }}:</span> <span class="font-medium text-slate-800">{{ getGenderLabel(employee.gender) }}</span></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_date_of_birth') }}:</span> <SensitiveValue :value="formatDate(employee.dateOfBirth)" :force-reveal="revealAll" /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_email') }}:</span> <SensitiveValue :value="employee.email" :force-reveal="revealAll" /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_phone_number') }}:</span> <SensitiveValue :value="employee.phoneNumber" :force-reveal="revealAll" mono /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_address') }}:</span> <SensitiveValue :value="employee.address" :force-reveal="revealAll" /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_work_shift_label') }}:</span> <span class="font-medium text-indigo-700">{{ employee.workShiftName || '—' }}</span></div>
          </div>
        </div>

        <div class="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-3 text-xs sm:text-sm">
          <h3 class="font-bold text-indigo-700 text-xs sm:text-sm uppercase tracking-wider border-b border-slate-100 pb-2.5 flex items-center gap-2">
            <ShieldCheck class="w-4 h-4 text-indigo-600" />
            {{ t('l_tab_identity') }}
          </h3>
          <div class="space-y-2">
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_citizen_id') }}:</span> <SensitiveValue :value="employee.citizenId" :force-reveal="revealAll" mono /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_citizen_id_issue_date') }}:</span> <SensitiveValue :value="employee.citizenIdIssueDate ? formatDate(employee.citizenIdIssueDate) : null" :force-reveal="revealAll" /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_citizen_id_issue_place') }}:</span> <SensitiveValue :value="employee.citizenIdIssuePlace" :force-reveal="revealAll" /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_tax_code') }}:</span> <SensitiveValue :value="employee.taxCode" :force-reveal="revealAll" mono /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_social_insurance_number') }}:</span> <SensitiveValue :value="employee.socialInsuranceNumber" :force-reveal="revealAll" mono /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_dependents_count') }}:</span> <span class="font-medium text-slate-800">{{ employee.dependentsCount }} {{ t('l_people_count_unit') }}</span></div>
          </div>
        </div>

        <div class="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-3 text-xs sm:text-sm">
          <h3 class="font-bold text-indigo-700 text-xs sm:text-sm uppercase tracking-wider border-b border-slate-100 pb-2.5 flex items-center gap-2">
            <CreditCard class="w-4 h-4 text-indigo-600" />
            {{ t('l_tab_bank') }}
          </h3>
          <div class="space-y-2">
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_bank_account_number') }}:</span> <SensitiveValue :value="employee.bankAccountNumber" :force-reveal="revealAll" mono /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_bank_name') }}:</span> <SensitiveValue :value="employee.bankName" :force-reveal="revealAll" /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_bank_branch') }}:</span> <SensitiveValue :value="employee.bankBranch" :force-reveal="revealAll" /></div>
          </div>
        </div>

        <div class="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-3 text-xs sm:text-sm">
          <h3 class="font-bold text-indigo-700 text-xs sm:text-sm uppercase tracking-wider border-b border-slate-100 pb-2.5 flex items-center gap-2">
            <HeartHandshake class="w-4 h-4 text-indigo-600" />
            {{ t('l_tab_emergency') }}
          </h3>
          <div class="space-y-2">
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_emergency_contact_name') }}:</span> <SensitiveValue :value="employee.emergencyContactName" :force-reveal="revealAll" /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_emergency_contact_phone') }}:</span> <SensitiveValue :value="employee.emergencyContactPhone" :force-reveal="revealAll" mono /></div>
            <div class="flex justify-between items-center gap-4"><span class="text-slate-400">{{ t('l_emergency_contact_relationship') }}:</span> <SensitiveValue :value="employee.emergencyContactRelationship" :force-reveal="revealAll" /></div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
