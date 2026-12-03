import { cache } from 'react';
import type { AdminTenant, CurrentTenant, CurrentUserProfile, PlatformRole, TaskItem, TenantMember, TenantMembership } from './contracts';
import { applyBackendHeaderOptions, type BackendHeaderOptions } from './backend-header-options';
import { getBackendBaseUrl, type AssistedSessionState, type OidcSession, type WebSession } from './session';

const RESPONSE_LIMIT = 64 * 1024;
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
const INTERNAL_ID = /^[A-Za-z0-9._:@|+-]{1,128}$/;
type ErrorKind = 'rejected' | 'terminal' | 'transient';

export class AssistedAccessError extends Error {
  constructor(readonly kind: ErrorKind) { super('Assisted access request could not be completed.'); }
}

export interface AssistedAccessStatus {
  sessionId: string;
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
  expiresAt: number;
  actor: { userId: string; accountDisplayName: string; platformRole: Extract<PlatformRole, 'Support' | 'Admin'> };
  /** Never pass this server-only field to a client component. */
  effective: { userId: string; accountDisplayName: string; platformRole: PlatformRole; tenantRole: string };
}

export type ServerCurrentUserProfile = CurrentUserProfile & {
  /** Server-only parse of the backend's separate identities; never spread into client props. */
  assisted?: { sessionId: string; actorUserId: string; effectiveUserId: string; assistedTenantId: string };
};

function isGuid(value: unknown): value is string { return typeof value === 'string' && GUID.test(value); }
function isInternalId(value: unknown): value is string { return typeof value === 'string' && INTERNAL_ID.test(value); }
function isRole(value: unknown): value is PlatformRole { return value === 'User' || value === 'Support' || value === 'Admin'; }
function record(value: unknown): Record<string, unknown> | null { return value && typeof value === 'object' && !Array.isArray(value) ? value as Record<string, unknown> : null; }
function text(value: unknown): string | null { return typeof value === 'string' && value.length > 0 ? value : null; }
function expiry(value: unknown): number | null { const result = typeof value === 'string' ? Date.parse(value) / 1000 : NaN; return Number.isFinite(result) && result > Math.floor(Date.now() / 1000) ? Math.floor(result) : null; }

function assistedFor(session: WebSession): AssistedSessionState | null {
  if (session.mode !== 'oidc' || !session.assisted || session.assisted.expiresAt <= Math.floor(Date.now() / 1000)) return null;
  const state = session.assisted;
  if (!isGuid(state.sessionId) || !isGuid(state.tenantId) || state.binding !== session.binding || state.actorUserId !== session.userId || state.actorRole !== session.platformRole) {
    throw new AssistedAccessError('terminal');
  }
  return state;
}

export async function createBackendHeaders(
  session: WebSession,
  includeAssisted = true,
  options: BackendHeaderOptions = {}
): Promise<Record<string, string>> {
  const headers = applyBackendHeaderOptions({}, options);
  if (session.mode === 'oidc') headers.Authorization = `Bearer ${session.accessToken}`;
  else {
    if (process.env.NODE_ENV !== 'development') throw new Error('Development sessions are disabled outside development.');
    headers['X-Debug-User-Id'] = session.userId;
    headers['X-Debug-Platform-Role'] = session.platformRole;
  }
  const assisted = includeAssisted ? assistedFor(session) : null;
  if (assisted) {
    headers['X-Assisted-Access-Session'] = assisted.sessionId;
    headers['X-Tenant-Id'] = assisted.tenantId;
  } else if (session.tenantId) headers['X-Tenant-Id'] = session.tenantId;
  return headers;
}

async function readJson(response: Response): Promise<unknown> {
  const length = Number(response.headers.get('content-length'));
  if (Number.isFinite(length) && length > RESPONSE_LIMIT) { await response.body?.cancel(); throw new AssistedAccessError('transient'); }
  if (!response.body) throw new AssistedAccessError('transient');
  const reader = response.body.getReader(); const chunks: Uint8Array[] = []; let total = 0;
  while (true) { const { done, value } = await reader.read(); if (done) break; total += value.byteLength; if (total > RESPONSE_LIMIT) { await reader.cancel(); throw new AssistedAccessError('transient'); } chunks.push(value); }
  const joined = new Uint8Array(total); let offset = 0; for (const chunk of chunks) { joined.set(chunk, offset); offset += chunk.byteLength; }
  const body = new TextDecoder().decode(joined);
  try { return JSON.parse(body) as unknown; } catch { throw new AssistedAccessError('transient'); }
}

function classify(status: number): ErrorKind { return status >= 500 || status === 408 || status === 429 ? 'transient' : status === 401 || status === 403 || status === 404 || status === 410 ? 'terminal' : 'rejected'; }

async function request<T>(path: string, session: WebSession, init?: RequestInit, tenantRequired = true, includeAssisted = true): Promise<T> {
  const assisted = includeAssisted ? assistedFor(session) : null;
  if (includeAssisted && session.mode === 'oidc' && session.assisted && !assisted) throw new AssistedAccessError('terminal');
  if (tenantRequired && !(assisted?.tenantId ?? session.tenantId)) throw new Error('Select a tenant before using this API.');
  let response: Response;
  try {
    response = await fetch(`${getBackendBaseUrl()}${path}`, { ...init, headers: await createBackendHeaders(session, includeAssisted), cache: 'no-store', signal: AbortSignal.timeout(8_000) });
  } catch { throw new AssistedAccessError('transient'); }
  if (!response.ok) throw new AssistedAccessError(classify(response.status));
  if (response.status === 204) return undefined as T;
  return readJson(response) as Promise<T>;
}

function parseStatus(value: unknown, state: AssistedSessionState): AssistedAccessStatus {
  const result = record(value); const actor = record(result?.actor); const effective = record(result?.effective); const tenant = record(result?.tenant);
  const sessionId = text(result?.sessionId); const tenantId = text(tenant?.tenantId); const expiresAt = expiry(result?.expiresAtUtc);
  const actorUserId = text(actor?.userId); const actorName = text(actor?.displayName); const actorRole = actor?.platformRole;
  const effectiveUserId = text(effective?.userId); const effectiveName = text(effective?.displayName); const effectiveRole = effective?.platformRole; const tenantRole = text(effective?.tenantRole);
  const tenantName = text(tenant?.name); const tenantSlug = text(tenant?.slug);
  if (result?.status !== 'Active' || result?.canExit !== true || !isGuid(sessionId) || sessionId !== state.sessionId || !isGuid(tenantId) || tenantId !== state.tenantId || !expiresAt || expiresAt < state.expiresAt || !isInternalId(actorUserId) || actorUserId !== state.actorUserId || !actorName || actorRole !== state.actorRole || !isInternalId(effectiveUserId) || !effectiveName || effectiveRole !== 'User' || !tenantRole || !tenantName || !tenantSlug) throw new AssistedAccessError('terminal');
  return { sessionId, tenantId, tenantName, tenantSlug, expiresAt: state.expiresAt, actor: { userId: actorUserId, accountDisplayName: actorName, platformRole: actorRole as Extract<PlatformRole, 'Support' | 'Admin'> }, effective: { userId: effectiveUserId, accountDisplayName: effectiveName, platformRole: effectiveRole, tenantRole } };
}

const loadAssistedAccessStatus = cache(async (serializedSession: string): Promise<AssistedAccessStatus> => {
  const session = JSON.parse(serializedSession) as OidcSession;
  const state = assistedFor(session);
  if (!state) throw new AssistedAccessError('terminal');
  return parseStatus(await request<unknown>('/api/assisted-access/session', session, undefined, false), state);
});

export async function getAssistedAccessStatus(session: OidcSession): Promise<AssistedAccessStatus> {
  if (!assistedFor(session)) throw new AssistedAccessError('terminal');
  return loadAssistedAccessStatus(JSON.stringify(session));
}

export async function startAssistedAccess(session: OidcSession, input: { tenantId: string; targetUserId: string; reason: string; durationMinutes?: number }): Promise<Pick<AssistedSessionState, 'sessionId' | 'tenantId' | 'expiresAt'>> {
  if (session.assisted || (session.platformRole !== 'Support' && session.platformRole !== 'Admin')) throw new AssistedAccessError('rejected');
  const result = record(await request<unknown>('/api/assisted-access/sessions', session, { method: 'POST', body: JSON.stringify(input) }, false, false));
  const sessionId = text(result?.sessionId); const expiresAt = expiry(result?.expiresAtUtc);
  if (result?.status !== 'Active' || !isGuid(sessionId) || !expiresAt) throw new AssistedAccessError('terminal');
  return { sessionId, tenantId: input.tenantId, expiresAt: Math.min(expiresAt, session.expiresAt) };
}

export async function endAssistedAccess(session: OidcSession): Promise<void> {
  const result = record(await request<unknown>('/api/assisted-access/session', session, { method: 'DELETE' }, false));
  if (!isGuid(result?.sessionId) || result.sessionId !== session.assisted?.sessionId || result.status !== 'Ended' || typeof result.endedAtUtc !== 'string' || !Number.isFinite(Date.parse(result.endedAtUtc))) throw new AssistedAccessError('transient');
}
export async function compensateAssistedAccess(actor: OidcSession, state: AssistedSessionState): Promise<void> { await endAssistedAccess({ ...actor, assisted: state }); }

function parseProfile(value: unknown): ServerCurrentUserProfile {
  const profile = record(value);
  if (!profile || !isInternalId(profile.userId) || !text(profile.accountDisplayName) || !isRole(profile.platformRole) || !Array.isArray(profile.memberships)) throw new Error('Backend profile was invalid.');
  const result = profile as unknown as CurrentUserProfile;
  if (profile.isAssisted !== true) return result;
  const actor = record(profile.actor); const effective = record(profile.effective); const tenantId = text(profile.assistedTenantId); const sessionId = text(profile.assistedAccessSessionId);
  const actorUserId = text(actor?.userId); const actorName = text(actor?.accountDisplayName); const actorRole = actor?.platformRole;
  const effectiveUserId = text(effective?.userId); const effectiveName = text(effective?.accountDisplayName); const effectiveRole = effective?.platformRole;
  if (!isInternalId(actorUserId) || !actorName || (actorRole !== 'Support' && actorRole !== 'Admin') || !isInternalId(effectiveUserId) || !effectiveName || effectiveRole !== 'User' || !isGuid(tenantId) || !isGuid(sessionId)) throw new AssistedAccessError('terminal');
  return { ...result, userId: actorUserId, accountDisplayName: actorName, platformRole: actorRole, assisted: { sessionId, actorUserId, effectiveUserId, assistedTenantId: tenantId } };
}

export async function getMe(session: WebSession): Promise<ServerCurrentUserProfile> {
  try { return parseProfile(await request<unknown>('/api/me', session, undefined, false)); }
  catch (error) { if (session.mode === 'oidc' && session.assisted && !(error instanceof AssistedAccessError)) throw new AssistedAccessError('transient'); throw error; }
}
export function getCurrentTenant(session: WebSession) { return request<CurrentTenant>('/api/me/current-tenant', session); }
export function getMyTenants(session: WebSession) { return request<TenantMembership[]>('/api/me/tenants', session, undefined, false); }
export function getTasks(session: WebSession) { return request<TaskItem[]>('/api/tasks', session); }
export function createTask(session: WebSession, title: string, description: string) { return request<TaskItem>('/api/tasks', session, { method: 'POST', body: JSON.stringify({ title, description }) }); }
export function completeTask(session: WebSession, taskId: string) { return request<TaskItem>(`/api/tasks/${taskId}/complete`, session, { method: 'POST', body: '{}' }); }
export function updateTask(session: WebSession, taskId: string, title: string, description: string) { return request<TaskItem>(`/api/tasks/${taskId}`, session, { method: 'PUT', body: JSON.stringify({ id: taskId, title, description }) }); }
export function deleteTask(session: WebSession, taskId: string) { return request<void>(`/api/tasks/${taskId}`, session, { method: 'DELETE' }); }
export function getAdminTenants(session: WebSession) { return request<AdminTenant[]>('/api/admin/tenants', session); }
export function getTenantMembers(session: WebSession, tenantId: string) { return request<TenantMember[]>(`/api/admin/tenants/${tenantId}/members`, session); }
