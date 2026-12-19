import 'server-only';

import { createBackendHeaders, getMe } from './backend';
import {
  isMemberEmail,
  parseMemberAdministrationPage,
  validateMembershipMutationResponse,
  type MemberAdministrationPage,
  type MemberRole,
  type MemberStatus
} from './member-administration-contracts';
import { activeMembershipById, type CurrentUserProfile, type ProfileTenantMembership } from './contracts';
import { getBackendBaseUrl, type WebSession } from './session';
import { getWorkspacePageSession, resolveWorkspace } from './workspace';

const RESPONSE_LIMIT = 64 * 1024;
const PAGE_SIZE = 25;
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
const FINAL_OWNER_ERROR = 'The final active tenant owner cannot be removed or demoted.';
const ALREADY_ACTIVE_ERROR = 'The account already has an active membership in this tenant.';

type MembershipHttpFailure = {
  status: number;
  errors: string[];
};

export type MemberAdministrationAccess = {
  role: Extract<MemberRole, 'Owner' | 'Admin'>;
  session: WebSession & { tenantId: string };
  profile: CurrentUserProfile;
  memberships: ProfileTenantMembership[];
  tenantName: string;
};

export type MemberAdministrationResolution =
  | { kind: 'missing' }
  | { kind: 'assisted' }
  | { kind: 'reconcile' }
  | { kind: 'unavailable'; profile: CurrentUserProfile }
  | { kind: 'denied'; access: Omit<MemberAdministrationAccess, 'role'> }
  | { kind: 'ready'; access: MemberAdministrationAccess };

export class MemberAdministrationRequestError extends Error {
  constructor(readonly failure: MembershipHttpFailure) {
    super('The member administration request could not be completed.');
  }
}

async function readBoundedText(response: Response): Promise<string> {
  const length = Number(response.headers.get('content-length'));
  if (Number.isFinite(length) && length > RESPONSE_LIMIT) {
    await response.body?.cancel();
    throw new Error('oversized response');
  }
  if (!response.body) return '';
  const reader = response.body.getReader();
  const chunks: Uint8Array[] = [];
  let total = 0;
  while (true) {
    const { done, value } = await reader.read();
    if (done) break;
    total += value.byteLength;
    if (total > RESPONSE_LIMIT) {
      await reader.cancel();
      throw new Error('oversized response');
    }
    chunks.push(value);
  }
  const joined = new Uint8Array(total);
  let offset = 0;
  for (const chunk of chunks) {
    joined.set(chunk, offset);
    offset += chunk.byteLength;
  }
  return new TextDecoder().decode(joined);
}

function parseErrors(text: string): string[] {
  if (!text) return [];
  try {
    const value = JSON.parse(text) as unknown;
    if (!value || typeof value !== 'object' || Array.isArray(value)) return [];
    const errors = (value as Record<string, unknown>).errors;
    return Array.isArray(errors) && errors.length <= 8 && errors.every(error => typeof error === 'string' && error.length <= 300)
      ? errors
      : [];
  } catch {
    return [];
  }
}

async function memberRequest(
  path: string,
  access: MemberAdministrationAccess,
  init?: RequestInit
): Promise<unknown> {
  if (access.session.mode === 'oidc' && access.session.assisted) {
    throw new MemberAdministrationRequestError({ status: 403, errors: [] });
  }
  const headers = await createBackendHeaders(access.session, false);
  if (!init?.body) delete headers['Content-Type'];
  if (headers['X-Tenant-Id'] !== access.session.tenantId) {
    throw new MemberAdministrationRequestError({ status: 403, errors: [] });
  }
  let response: Response;
  try {
    response = await fetch(`${getBackendBaseUrl()}${path}`, {
      ...init,
      headers,
      cache: 'no-store',
      signal: AbortSignal.timeout(8_000)
    });
  } catch {
    throw new MemberAdministrationRequestError({ status: 503, errors: [] });
  }
  let text: string;
  try {
    text = await readBoundedText(response);
  } catch {
    throw new MemberAdministrationRequestError({ status: 503, errors: [] });
  }
  if (!response.ok) {
    throw new MemberAdministrationRequestError({ status: response.status, errors: parseErrors(text) });
  }
  if (!text) return undefined;
  try {
    return JSON.parse(text) as unknown;
  } catch {
    throw new MemberAdministrationRequestError({ status: 503, errors: [] });
  }
}

export async function resolveMemberAdministration(): Promise<MemberAdministrationResolution> {
  const lookup = await getWorkspacePageSession();
  if (!lookup.session || lookup.stale) return { kind: 'missing' };
  if (lookup.session.mode === 'oidc' && lookup.session.assisted) return { kind: 'assisted' };

  const workspace = await resolveWorkspace(lookup.session);
  if (workspace.kind === 'reconcile') return { kind: 'reconcile' };
  if (workspace.kind === 'unavailable') return { kind: 'unavailable', profile: workspace.profile };

  if ('assisted' in workspace.profile) return { kind: 'assisted' };
  if (workspace.profile.platformRole !== 'User') {
    return { kind: 'unavailable', profile: workspace.profile };
  }
  const membership = activeMembershipById(workspace.memberships, workspace.session.tenantId);
  const presentation = {
    session: workspace.session,
    profile: workspace.profile,
    memberships: workspace.memberships,
    tenantName: workspace.tenantName
  };
  return membership?.role === 'Owner' || membership?.role === 'Admin'
    ? { kind: 'ready', access: { ...presentation, role: membership.role } }
    : { kind: 'denied', access: presentation };
}

export async function reauthorizeMemberAdministration(): Promise<MemberAdministrationAccess | null> {
  const resolution = await resolveMemberAdministration();
  if (resolution.kind !== 'ready') return null;

  // Re-read the authoritative profile inside every mutation/load action. This
  // prevents a prior server-rendered role from becoming the command authority.
  const profile = await getMe(resolution.access.session);
  if (
    'assisted' in profile ||
    profile.userId !== resolution.access.profile.userId ||
    profile.platformRole !== 'User'
  ) return null;
  const membership = activeMembershipById(profile.memberships, resolution.access.session.tenantId);
  if (membership?.role !== 'Owner' && membership?.role !== 'Admin') return null;
  return {
    ...resolution.access,
    profile,
    memberships: profile.memberships,
    role: membership.role
  };
}

export async function loadMemberAdministrationPage(
  access: MemberAdministrationAccess,
  input: { page: number; search: string; status: MemberStatus }
): Promise<MemberAdministrationPage> {
  if (!Number.isInteger(input.page) || input.page < 1 || input.page > 10_000) throw new Error('invalid page');
  const search = input.search.trim();
  if (search.length === 1 || search.length > 100) throw new Error('invalid search');
  const params = new URLSearchParams({
    page: `${input.page}`,
    pageSize: `${PAGE_SIZE}`,
    status: input.status
  });
  if (search) params.set('search', search);
  const value = await memberRequest(
    `/api/admin/tenants/${access.session.tenantId}/members?${params}`,
    access
  );
  const page = parseMemberAdministrationPage(value, PAGE_SIZE);
  if (!page || page.page !== input.page) {
    throw new MemberAdministrationRequestError({ status: 503, errors: [] });
  }
  return page;
}

export async function addMember(
  access: MemberAdministrationAccess,
  email: string
): Promise<void> {
  const normalizedEmail = email.trim();
  if (!isMemberEmail(normalizedEmail)) throw new Error('invalid email');
  const value = await memberRequest(
    `/api/admin/tenants/${access.session.tenantId}/members`,
    access,
    {
      method: 'POST',
      body: JSON.stringify({
        email: normalizedEmail,
        role: 'Member',
        reason: 'Tenant member administration UI'
      })
    }
  );
  if (!validateMembershipMutationResponse(value, access.session.tenantId)) {
    throw new MemberAdministrationRequestError({ status: 503, errors: [] });
  }
}

export async function changeMemberRole(
  access: MemberAdministrationAccess,
  input: { membershipId: string; expectedVersion: number; role: MemberRole }
): Promise<void> {
  if (access.role !== 'Owner' || !GUID.test(input.membershipId) || !Number.isSafeInteger(input.expectedVersion) || input.expectedVersion < 0) {
    throw new MemberAdministrationRequestError({ status: 403, errors: [] });
  }
  const value = await memberRequest(
    `/api/admin/tenants/${access.session.tenantId}/members/${input.membershipId}`,
    access,
    {
      method: 'PUT',
      body: JSON.stringify({
        role: input.role,
        expectedVersion: input.expectedVersion,
        reason: 'Tenant member administration UI'
      })
    }
  );
  if (!validateMembershipMutationResponse(value, access.session.tenantId, input.membershipId)) {
    throw new MemberAdministrationRequestError({ status: 503, errors: [] });
  }
}

export async function deactivateMember(
  access: MemberAdministrationAccess,
  input: { membershipId: string; expectedVersion: number }
): Promise<void> {
  if (!GUID.test(input.membershipId) || !Number.isSafeInteger(input.expectedVersion) || input.expectedVersion < 0) {
    throw new MemberAdministrationRequestError({ status: 403, errors: [] });
  }
  const value = await memberRequest(
    `/api/admin/tenants/${access.session.tenantId}/members/${input.membershipId}`,
    access,
    {
      method: 'DELETE',
      body: JSON.stringify({
        expectedVersion: input.expectedVersion,
        reason: 'Tenant member administration UI'
      })
    }
  );
  if (!validateMembershipMutationResponse(value, access.session.tenantId, input.membershipId)) {
    throw new MemberAdministrationRequestError({ status: 503, errors: [] });
  }
}

export function isTransientMemberFailure(error: unknown): boolean {
  return error instanceof MemberAdministrationRequestError &&
    (error.failure.status >= 500 || error.failure.status === 408 || error.failure.status === 429);
}

export function isForbiddenMemberFailure(error: unknown): boolean {
  return error instanceof MemberAdministrationRequestError &&
    [401, 403, 404, 410].includes(error.failure.status);
}

export function isUnavailableAddFailure(error: unknown): boolean {
  return error instanceof MemberAdministrationRequestError &&
    (error.failure.status === 404 || error.failure.status === 409 && error.failure.errors.includes(ALREADY_ACTIVE_ERROR));
}

export function memberMutationFailure(error: unknown): 'conflict' | 'final-owner' | 'forbidden' | 'retry' {
  if (error instanceof MemberAdministrationRequestError) {
    if (error.failure.status === 409 && error.failure.errors.includes(FINAL_OWNER_ERROR)) return 'final-owner';
    if (error.failure.status === 409) return 'conflict';
    if ([401, 403, 404, 410].includes(error.failure.status)) return 'forbidden';
  }
  return 'retry';
}
