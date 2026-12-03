export type MemberRole = 'Owner' | 'Admin' | 'Member';
export type MemberStatus = 'Active' | 'Inactive';

export interface MemberAdministrationItem {
  membershipId: string;
  displayName: string;
  email: string | null;
  role: MemberRole;
  status: MemberStatus;
  createdAtUtc: string;
  updatedAtUtc: string;
  version: number;
}

export interface MemberAdministrationPage {
  items: MemberAdministrationItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface MemberAdministrationQuery {
  page: number;
  search: string;
  status: MemberStatus;
}

export type LoadMembersResult =
  | { outcome: 'accepted'; data: MemberAdministrationPage }
  | { outcome: 'forbidden' | 'retry' };

export type AddMemberResult =
  | { outcome: 'accepted' | 'unavailable' | 'forbidden' | 'retry' };

export type MutateMemberResult =
  | { outcome: 'accepted' | 'conflict' | 'final-owner' | 'forbidden' | 'retry' };

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
const INTERNAL_ID = /^[A-Za-z0-9._:@|+-]{1,128}$/;
const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

function record(value: unknown): Record<string, unknown> | null {
  return value && typeof value === 'object' && !Array.isArray(value)
    ? value as Record<string, unknown>
    : null;
}

function boundedText(value: unknown, maximum: number): string | null {
  return typeof value === 'string' && value.trim() === value && value.length > 0 && value.length <= maximum
    ? value
    : null;
}

function date(value: unknown): string | null {
  const candidate = boundedText(value, 40);
  return candidate && Number.isFinite(Date.parse(candidate)) ? candidate : null;
}

function role(value: unknown): MemberRole | null {
  return value === 'Owner' || value === 'Admin' || value === 'Member' ? value : null;
}

function status(value: unknown): MemberStatus | null {
  return value === 'Active' || value === 'Inactive' ? value : null;
}

function nonNegativeInteger(value: unknown, maximum: number): number | null {
  return Number.isSafeInteger(value) && Number(value) >= 0 && Number(value) <= maximum
    ? Number(value)
    : null;
}

export function isMemberRole(value: unknown): value is MemberRole {
  return role(value) !== null;
}

export function isMemberStatus(value: unknown): value is MemberStatus {
  return status(value) !== null;
}

export function isMemberEmail(value: string): boolean {
  return value.length <= 320 && EMAIL.test(value);
}

export function parseMemberAdministrationPage(value: unknown, expectedPageSize = 25): MemberAdministrationPage | null {
  const body = record(value);
  if (!body || !Array.isArray(body.items)) return null;
  const page = nonNegativeInteger(body.page, 10_000);
  const pageSize = nonNegativeInteger(body.pageSize, 100);
  const totalCount = nonNegativeInteger(body.totalCount, 1_000_000);
  if (!page || pageSize !== expectedPageSize || totalCount === null || body.items.length > pageSize) return null;

  const items = body.items.map(value => {
    const item = record(value);
    if (!item) return null;
    const membershipId = boundedText(item.membershipId, 36);
    const userId = boundedText(item.userId, 128);
    const displayName = boundedText(item.displayName, 200);
    const email = item.email === null ? null : boundedText(item.email, 320);
    const memberRole = role(item.role);
    const memberStatus = status(item.status);
    const createdAtUtc = date(item.createdAtUtc);
    const updatedAtUtc = date(item.updatedAtUtc);
    const version = nonNegativeInteger(item.version, Number.MAX_SAFE_INTEGER);
    if (
      !membershipId || !GUID.test(membershipId) || !userId || !INTERNAL_ID.test(userId) ||
      !displayName || (email !== null && !isMemberEmail(email)) || !memberRole || !memberStatus ||
      !createdAtUtc || !updatedAtUtc || version === null
    ) return null;
    return {
      membershipId,
      displayName,
      email,
      role: memberRole,
      status: memberStatus,
      createdAtUtc,
      updatedAtUtc,
      version
    } satisfies MemberAdministrationItem;
  });
  if (items.some(item => item === null)) return null;
  return { items: items as MemberAdministrationItem[], page, pageSize, totalCount };
}

export function validateMembershipMutationResponse(
  value: unknown,
  expectedTenantId: string,
  expectedMembershipId?: string
): boolean {
  const body = record(value);
  if (!body) return false;
  const membershipId = boundedText(body.id, 36);
  const tenantId = boundedText(body.tenantId, 36);
  const userId = boundedText(body.userId, 128);
  const createdAtUtc = date(body.createdAtUtc);
  const updatedAtUtc = date(body.updatedAtUtc);
  const version = nonNegativeInteger(body.version, Number.MAX_SAFE_INTEGER);
  return Boolean(
    membershipId && GUID.test(membershipId) && (!expectedMembershipId || membershipId === expectedMembershipId) &&
    tenantId && GUID.test(tenantId) && tenantId === expectedTenantId &&
    userId && INTERNAL_ID.test(userId) && role(body.role) && status(body.status) &&
    createdAtUtc && updatedAtUtc && version !== null
  );
}
