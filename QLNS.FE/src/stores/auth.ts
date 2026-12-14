import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import { authApi } from '@/api/auth.api';
import { useCompanySettingsStore } from '@/stores/companySettings';
import type { LoginDto, RegisterDto, GetCurrentUserDto, RoleBranch } from '@/types';
import router from '@/router';

export type AppRole =
  | 'Admin'
  | 'HR'
  | 'DepartmentManager'
  | 'Employee';

export function resolveRoleBranch(rawRole?: string | null, rawBranch?: string | null): RoleBranch {
  const branchLower = (rawBranch || '').trim().toLowerCase();
  if (branchLower === 'admin') return 'Admin';
  if (branchLower === 'hr') return 'HR';
  if (branchLower === 'departmentmanager') return 'DepartmentManager';
  if (branchLower === 'employee') return 'Employee';

  const roleLower = (rawRole || '').trim().toLowerCase();
  if (roleLower === 'admin') return 'Admin';
  if (roleLower === 'hr' || roleLower === 'hrmanager' || roleLower === 'hrstaff') return 'HR';
  if (
    roleLower === 'departmentmanager' ||
    roleLower === 'department manager'
  ) {
    return 'DepartmentManager';
  }
  return 'Employee';
}

export function normalizeAppRole(rawRole?: string | null, rawBranch?: string | null): AppRole {
  const lower = (rawRole || '').trim().toLowerCase();
  if (lower === 'admin') return 'Admin';
  if (
    lower === 'hr' ||
    lower === 'hrmanager' ||
    lower === 'hr manager' ||
    lower === 'hrstaff' ||
    lower === 'hr staff' ||
    lower === 'trưởng phòng nhân sự' ||
    lower === 'trưởng phòng hr' ||
    lower === 'chuyên viên nhân sự' ||
    lower === 'nhân viên hr'
  ) {
    return 'HR';
  }
  if (lower === 'departmentmanager' || lower === 'department manager' || lower === 'trưởng bộ phận') return 'DepartmentManager';

  const branch = resolveRoleBranch(rawRole, rawBranch);
  if (branch === 'DepartmentManager') return 'DepartmentManager';
  return 'Employee';
}

export const useAuthStore = defineStore('auth', () => {
  const getInitialUser = (): GetCurrentUserDto | null => {
    try {
      const saved = localStorage.getItem('user_info');
      return saved ? JSON.parse(saved) : null;
    } catch {
      return null;
    }
  };

  const token = ref<string | null>(localStorage.getItem('access_token'));
  const user = ref<GetCurrentUserDto | null>(getInitialUser());
  const loading = ref(false);

  const isAuthenticated = computed(() => !!token.value);
  const roleBranch = computed<RoleBranch>(() =>
    resolveRoleBranch(user.value?.role, user.value?.roleBranch)
  );
  const normalizedRole = computed<AppRole>(() =>
    normalizeAppRole(user.value?.role, user.value?.roleBranch)
  );
  const roleDisplayName = computed(() => user.value?.roleDisplayName || user.value?.role || 'Employee');

  const isAdmin = computed(() => normalizedRole.value === 'Admin');
  const isHR = computed(() => normalizedRole.value === 'HR');
  const isDepartmentManagerBranch = computed(() => roleBranch.value === 'DepartmentManager');
  const isEmployeeBranch = computed(() => roleBranch.value === 'Employee');

  // Phân quyền hệ thống (Admin, HR duy nhất, Trưởng phòng ban, Nhân viên)
  const canManageRolesAndPositions = computed(() => isAdmin.value || isHR.value);
  const canManageHR = computed(() => isAdmin.value || isHR.value);
  const canApproveRequests = computed(() => isAdmin.value || isHR.value || isDepartmentManagerBranch.value);
  const canManagePayroll = computed(() => isAdmin.value || isHR.value);
  const canViewAttendanceRecords = computed(() => isAdmin.value || isHR.value);

  const hasAnyRole = (roles?: AppRole[]) => {
    if (!roles || roles.length === 0) return true;
    return roles.includes(normalizedRole.value) || roles.includes(roleBranch.value as AppRole);
  };

  const needsPasswordChange = computed(
    () => isAuthenticated.value && !!user.value && user.value.mustChangePassword === true
  );

  const needsFaceRegistration = computed(
    () =>
      isAuthenticated.value &&
      !!user.value &&
      user.value.mustChangePassword !== true &&
      user.value.hasRegisteredFace === false
  );

  const setAuthData = (accessToken: string, refreshToken?: string) => {
    token.value = accessToken;
    localStorage.setItem('access_token', accessToken);
    if (refreshToken) {
      localStorage.setItem('refresh_token', refreshToken);
    }
  };

  const setUser = (userData: GetCurrentUserDto) => {
    const branch = resolveRoleBranch(userData.role, userData.roleBranch);
    const saved: GetCurrentUserDto = {
      ...userData,
      role: userData.role || 'Employee',
      roleBranch: branch,
      roleDisplayName: userData.roleDisplayName || userData.role || 'Employee',
    };
    user.value = saved;
    localStorage.setItem('user_info', JSON.stringify(saved));
  };

  const markPasswordChanged = () => {
    if (user.value) {
      setUser({
        ...user.value,
        mustChangePassword: false,
      });
    }
  };

  const markFaceRegistered = (faceImageUrl?: string | null) => {
    if (user.value) {
      setUser({
        ...user.value,
        hasRegisteredFace: true,
        faceImageUrl: faceImageUrl ?? user.value.faceImageUrl,
      });
    }
  };

  const login = async (dto: LoginDto) => {
    loading.value = true;
    try {
      const res = await authApi.login(dto);
      if (res.isSuccess && res.data) {
        setAuthData(res.data.accessToken, res.data.refreshToken);
        await fetchCurrentUser();
        return true;
      }
      return false;
    } finally {
      loading.value = false;
    }
  };

  const register = async (dto: RegisterDto) => {
    loading.value = true;
    try {
      const res = await authApi.register(dto);
      if (res.isSuccess && res.data) {
        setAuthData(res.data.accessToken, res.data.refreshToken);
        await fetchCurrentUser();
        return true;
      }
      return false;
    } finally {
      loading.value = false;
    }
  };

  const fetchCurrentUser = async () => {
    try {
      const res = await authApi.getCurrentUser();
      if (res.isSuccess && res.data) {
        setUser(res.data);
        const settingsStore = useCompanySettingsStore();
        void settingsStore.fetchSettings();
      }
    } catch (error) {
      console.warn('Failed to fetch current user profile:', error);
    }
  };

  const logout = () => {
    token.value = null;
    user.value = null;
    localStorage.removeItem('access_token');
    localStorage.removeItem('refresh_token');
    localStorage.removeItem('user_info');
    router.push('/login');
  };

  const initAuth = async () => {
    if (token.value) {
      await fetchCurrentUser();
    }
  };

  return {
    token,
    user,
    loading,
    isAuthenticated,
    roleBranch,
    normalizedRole,
    roleDisplayName,
    isAdmin,
    isHR,
    isDepartmentManagerBranch,
    isEmployeeBranch,
    canManageRolesAndPositions,
    canManageHR,
    canApproveRequests,
    canManagePayroll,
    canViewAttendanceRecords,
    hasAnyRole,
    needsPasswordChange,
    needsFaceRegistration,
    login,
    register,
    fetchCurrentUser,
    markPasswordChanged,
    markFaceRegistered,
    logout,
    initAuth,
  };
});
