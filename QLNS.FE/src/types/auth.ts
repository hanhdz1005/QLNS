export type RoleBranch = 'Admin' | 'HR' | 'DepartmentManager' | 'Employee';

export interface LoginDto {
  email: string;
  password: string;
}

export interface RegisterDto {
  displayName: string;
  userName: string;
  email: string;
  password: string;
}

export interface TokenDto {
  accessToken: string;
  refreshToken: string;
}

export interface AuthResultDto {
  accessToken: string;
  refreshToken: string;
}

export interface GetCurrentUserDto {
  id: string;
  email?: string;
  displayName: string;
  role: string;
  roleBranch?: RoleBranch | string;
  roleDisplayName?: string;
  hasRegisteredFace?: boolean;
  mustChangePassword?: boolean;
  faceImageUrl?: string | null;
}

export interface ChangePasswordDto {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
}

export interface UserInfoDto {
  id: string;
  userName: string;
  email: string;
  displayName: string;
  role: string;
  roleDisplayName?: string;
  roleBranch?: RoleBranch | string;
}

export interface IdentityRole {
  id: string;
  name: string;
  displayName: string;
  branch: RoleBranch;
  description?: string | null;
  isSystemRequired: boolean;
  userCount: number;
  normalizedName?: string;
}

export interface CreateRoleDto {
  name: string;
  displayName?: string;
  branch: 'DepartmentManager' | 'Employee';
  description?: string;
}

export interface UpdateRoleDto {
  displayName: string;
  description?: string;
}

export interface AssignRoleDto {
  email: string;
  role: string;
}

export interface AssignClaimDto {
  email: string;
  claimValue: string;
}
