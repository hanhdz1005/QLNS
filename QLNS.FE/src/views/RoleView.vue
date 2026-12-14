<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { useAuthStore } from '@/stores/auth';
import { useToastStore } from '@/stores/toast';
import { useI18n } from '@/locales';
import { roleApi } from '@/api/role.api';
import type { IdentityRole, CreateRoleDto, UserInfoDto, AssignRoleDto, AssignClaimDto } from '@/types';
import ConfirmModal from '@/components/ConfirmModal.vue';
import RoleBranchTreeCard from '@/views/role/components/RoleBranchTreeCard.vue';
import RoleCreateModal from '@/views/role/components/RoleCreateModal.vue';
import RoleAssignModal from '@/views/role/components/RoleAssignModal.vue';
import RoleClaimModal from '@/views/role/components/RoleClaimModal.vue';
import { ShieldAlert, Plus, Key, Users } from 'lucide-vue-next';

const authStore = useAuthStore();
const toastStore = useToastStore();
const { t } = useI18n();

const roles = ref<IdentityRole[]>([]);
const users = ref<UserInfoDto[]>([]);
const loading = ref(false);

const loadData = async () => {
  loading.value = true;
  try {
    const [rolesRes, usersRes] = await Promise.all([
      roleApi.getAllRoles(),
      roleApi.getAllUsers(),
    ]);

    if (rolesRes.isSuccess && rolesRes.data?.items) {
      roles.value = rolesRes.data.items;
    }
    if (usersRes.isSuccess && usersRes.data?.items) {
      users.value = usersRes.data.items;
    }
  } catch {
    toastStore.error(t('e_load_roles_failed'));
  } finally {
    loading.value = false;
  }
};

onMounted(() => loadData());

const getUserRoleBadgeClass = (branch?: string) => {
  if (branch === 'Admin') return 'bg-indigo-50 text-indigo-700 border-indigo-200';
  if (branch === 'HR') return 'bg-sky-50 text-sky-700 border-sky-200';
  if (branch === 'DepartmentManager') return 'bg-amber-50 text-amber-800 border-amber-200';
  return 'bg-emerald-50 text-emerald-700 border-emerald-200';
};

const getBranchLabel = (branch?: string) => {
  if (branch === 'Admin') return t('s_branch_admin');
  if (branch === 'HR') return t('s_branch_hr');
  if (branch === 'DepartmentManager') return t('s_branch_department_manager');
  return t('s_branch_employee');
};

// Create / Edit Custom Role Modal
const showRoleModal = ref(false);
const roleModalLoading = ref(false);
const initialBranch = ref<'DepartmentManager' | 'Employee'>('Employee');
const editingRole = ref<IdentityRole | null>(null);

const openCreateRole = (branch: 'DepartmentManager' | 'Employee' = 'Employee') => {
  editingRole.value = null;
  initialBranch.value = branch;
  showRoleModal.value = true;
};

const openEditRole = (role: IdentityRole) => {
  editingRole.value = role;
  showRoleModal.value = true;
};

const handleCreateRole = async (dto: CreateRoleDto) => {
  if (!dto.name.trim()) {
    toastStore.warning(t('e_enter_role_name'));
    return;
  }

  roleModalLoading.value = true;
  try {
    const res = await roleApi.createRole(dto);
    if (res.isSuccess) {
      toastStore.success(t('t_role_created'));
      showRoleModal.value = false;
      loadData();
    }
  } catch (error: any) {
    toastStore.error(error.response?.data?.message || t('e_create_role_failed'));
  } finally {
    roleModalLoading.value = false;
  }
};

const handleEditRole = async (payload: { id: string; displayName: string; description?: string }) => {
  if (!payload.displayName.trim()) {
    toastStore.warning(t('e_enter_role_name'));
    return;
  }

  roleModalLoading.value = true;
  try {
    const res = await roleApi.updateRole(payload.id, {
      displayName: payload.displayName,
      description: payload.description,
    });
    if (res.isSuccess) {
      toastStore.success(t('t_role_updated'));
      showRoleModal.value = false;
      loadData();
    }
  } catch (error: any) {
    toastStore.error(error.response?.data?.message || t('e_update_role_failed'));
  } finally {
    roleModalLoading.value = false;
  }
};

// Delete Custom Role
const showDeleteRoleModal = ref(false);
const deleteRoleName = ref('');
const deleteRoleLoading = ref(false);

const confirmDeleteRole = (name: string) => {
  deleteRoleName.value = name;
  showDeleteRoleModal.value = true;
};

const handleDeleteRole = async () => {
  deleteRoleLoading.value = true;
  try {
    const res = await roleApi.deleteRole(deleteRoleName.value);
    if (res.isSuccess) {
      toastStore.success(t('t_role_deleted'));
      showDeleteRoleModal.value = false;
      loadData();
    }
  } catch (error: any) {
    toastStore.error(error.response?.data?.message || t('e_delete_role_failed'));
  } finally {
    deleteRoleLoading.value = false;
  }
};

// Assign Role Modal
const showAssignRoleModal = ref(false);
const assignRoleLoading = ref(false);
const assignRoleForm = reactive<AssignRoleDto>({
  email: '',
  role: 'Employee',
});

const canEditUserRole = (_u: UserInfoDto) => authStore.canManageRolesAndPositions;

const openAssignRole = (u: UserInfoDto) => {
  assignRoleForm.email = u.email;
  assignRoleForm.role = u.role || 'Employee';
  showAssignRoleModal.value = true;
};

const handleAssignRole = async () => {
  assignRoleLoading.value = true;
  try {
    const res = await roleApi.assignRole(assignRoleForm);
    if (res.isSuccess) {
      toastStore.success(t('t_role_assigned'));
      showAssignRoleModal.value = false;
      loadData();
    }
  } catch (error: any) {
    toastStore.error(error.response?.data?.message || t('e_assign_role_failed'));
  } finally {
    assignRoleLoading.value = false;
  }
};

// Assign Claim Modal (Admin only)
const showClaimModal = ref(false);
const claimLoading = ref(false);
const claimForm = reactive<AssignClaimDto>({
  email: '',
  claimValue: 'FULL.ACCESS',
});

const openAssignClaim = (u: UserInfoDto) => {
  claimForm.email = u.email;
  claimForm.claimValue = 'FULL.ACCESS';
  showClaimModal.value = true;
};

const handleAssignClaim = async () => {
  claimLoading.value = true;
  try {
    const res = await roleApi.assignClaim(claimForm);
    if (res.isSuccess) {
      toastStore.success(t('t_claim_assigned'));
      showClaimModal.value = false;
    }
  } catch (error: any) {
    toastStore.error(error.response?.data?.message || t('e_assign_claim_failed'));
  } finally {
    claimLoading.value = false;
  }
};
</script>

<template>
  <div class="space-y-4 sm:space-y-5">
    <!-- Header -->
    <div class="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-3">
      <div>
        <h1 class="text-xl sm:text-2xl font-bold text-slate-800 tracking-tight flex items-center gap-2">
          <ShieldAlert class="w-6 h-6 text-indigo-600" />
          {{ t('l_roles_page_title') }}
        </h1>
        <p class="text-xs sm:text-sm text-slate-500 mt-1">
          {{ t('l_roles_page_subtitle') }}
        </p>
      </div>

      <button
        type="button"
        @click="openCreateRole('Employee')"
        class="inline-flex items-center gap-2 px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl text-xs sm:text-sm font-semibold shadow-xs shadow-indigo-600/20 transition-colors"
      >
        <Plus class="w-4 h-4" />
        {{ t('b_create_role') }}
      </button>
    </div>

    <!-- 2 Columns: 3-Branch Roles Tree & Users Table -->
    <div class="grid grid-cols-1 lg:grid-cols-12 gap-4 sm:gap-5 items-start">
      <!-- Left: 3-Branch Roles Tree -->
      <div class="lg:col-span-5">
        <RoleBranchTreeCard
          :roles="roles"
          @edit-role="openEditRole"
          @delete-role="confirmDeleteRole"
        />
      </div>

      <!-- Right: Users Accounts Table -->
      <div class="lg:col-span-7 bg-white rounded-2xl border border-slate-200/80 shadow-xs overflow-hidden">
        <div class="p-4 sm:p-5 border-b border-slate-100 flex items-center justify-between">
          <h2 class="text-sm font-bold text-slate-800 flex items-center gap-2">
            <Users class="w-4 h-4 text-indigo-600" />
            {{ t('l_users_accounts_title') }}
          </h2>
          <span class="text-xs sm:text-sm text-slate-500 font-medium">
            {{ users.length }} {{ t('l_accounts_unit') }}
          </span>
        </div>

        <div class="overflow-x-auto" tabindex="0" role="region" :aria-label="t('l_users_accounts_title')">
          <table class="w-full text-left border-collapse text-xs sm:text-sm">
            <thead class="bg-slate-50/90 border-b border-slate-200/80 text-slate-500 font-semibold uppercase tracking-wider text-[11px]">
              <tr>
                <th class="py-3 px-4">{{ t('l_user_name') }}</th>
                <th class="py-3 px-4">{{ t('l_display_name') }}</th>
                <th class="py-3 px-4">{{ t('l_primary_role') }}</th>
                <th class="py-3 px-4 text-right">{{ t('l_permissions_col') }}</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr v-if="loading">
                <td colspan="4" class="py-12 text-center text-slate-400 text-xs sm:text-sm">
                  {{ t('l_loading_accounts') }}
                </td>
              </tr>
              <tr v-else-if="users.length === 0">
                <td colspan="4" class="py-12 text-center text-slate-400 text-xs sm:text-sm">
                  {{ t('l_no_accounts') }}
                </td>
              </tr>
              <tr
                v-for="u in users"
                :key="u.id"
                class="hover:bg-slate-50/60 transition-colors"
              >
                <td class="py-3 px-4">
                  <div class="font-mono font-semibold text-slate-800">{{ u.userName }}</div>
                  <div class="text-[11px] text-slate-400">{{ u.email }}</div>
                </td>
                <td class="py-3 px-4 text-slate-700 font-medium">{{ u.displayName }}</td>
                <td class="py-3 px-4">
                  <div class="flex flex-col items-start gap-1">
                    <span
                      :class="[
                        'px-2.5 py-0.5 rounded-lg text-xs font-semibold border',
                        getUserRoleBadgeClass(u.roleBranch),
                      ]"
                    >
                      {{ u.roleDisplayName || u.role }}
                    </span>
                    <span class="text-[10px] text-slate-400 font-medium">
                      {{ getBranchLabel(u.roleBranch) }}
                    </span>
                  </div>
                </td>
                <td class="py-3 px-4 text-right">
                  <div class="inline-flex items-center gap-1.5">
                    <button
                      v-if="canEditUserRole(u)"
                      type="button"
                      @click="openAssignRole(u)"
                      class="px-2.5 py-1.5 bg-indigo-50 hover:bg-indigo-100 text-indigo-700 border border-indigo-200 rounded-lg font-medium text-xs transition-colors"
                    >
                      {{ t('b_change_role') }}
                    </button>
                    <button
                      v-if="authStore.canManageRolesAndPositions"
                      type="button"
                      @click="openAssignClaim(u)"
                      class="px-2.5 py-1.5 bg-amber-50 hover:bg-amber-100 text-amber-700 border border-amber-200 rounded-lg font-medium text-xs transition-colors flex items-center gap-1"
                    >
                      <Key class="w-3.5 h-3.5" />
                      {{ t('b_grant_claim') }}
                    </button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>

    <!-- Modals -->
    <RoleCreateModal
      v-model="showRoleModal"
      :loading="roleModalLoading"
      :initial-branch="initialBranch"
      :editing-role="editingRole"
      @submit-create="handleCreateRole"
      @submit-edit="handleEditRole"
    />

    <RoleAssignModal
      v-model="showAssignRoleModal"
      :form="assignRoleForm"
      :roles="roles"
      :loading="assignRoleLoading"
      :is-caller-admin="authStore.canManageRolesAndPositions"
      @submit="handleAssignRole"
    />

    <RoleClaimModal
      v-if="authStore.canManageRolesAndPositions"
      v-model="showClaimModal"
      :form="claimForm"
      :loading="claimLoading"
      @submit="handleAssignClaim"
    />

    <ConfirmModal
      v-model="showDeleteRoleModal"
      :title="t('l_confirm_delete_role_title')"
      :message="t('l_confirm_delete_role_msg')"
      :loading="deleteRoleLoading"
      @confirm="handleDeleteRole"
    />
  </div>
</template>
