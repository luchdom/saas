export type PlatformRole = 'User' | 'Support' | 'Admin';

export interface SessionState {
  userId: string;
  tenantId: string;
  platformRole: PlatformRole;
}

export interface PermissionSnapshot {
  canReadAcrossTenants: boolean;
  canWriteAcrossTenants: boolean;
  canManageUsers: boolean;
  canManageRoles: boolean;
}

export interface TenantMembership {
  tenantId: string;
  name: string;
  slug: string;
  status: string;
  role: string;
  createdAtUtc: string;
}

export interface ProfileTenantMembership {
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
  tenantStatus: string;
  role: string;
  createdAtUtc: string;
}

export function activeMemberships(memberships: ProfileTenantMembership[]): ProfileTenantMembership[] {
  return memberships.filter(membership => membership.tenantStatus.toLowerCase() === 'active');
}

export function activeMembershipById(memberships: ProfileTenantMembership[], tenantId?: string): ProfileTenantMembership | undefined {
  return activeMemberships(memberships).find(membership => membership.tenantId === tenantId);
}

export interface CurrentTenant {
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
  tenantStatus: string;
  userId: string;
  platformRole: PlatformRole;
  tenantRole: string | null;
  resolutionSource: string;
}

export interface CurrentUserProfile {
  userId: string;
  accountDisplayName: string;
  platformRole: PlatformRole;
  permissions: PermissionSnapshot;
  memberships: ProfileTenantMembership[];
}

export interface TaskItem {
  id: string;
  tenantId: string;
  title: string;
  description?: string | null;
  status: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface AdminTenant {
  tenantId: string;
  name: string;
  slug: string;
  status: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface TenantMember {
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
  userId: string;
  role: string;
  tenantStatus: string;
  createdAtUtc: string;
}
