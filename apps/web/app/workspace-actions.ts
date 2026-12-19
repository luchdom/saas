'use server';

import { revalidatePath } from 'next/cache';
import { redirect } from 'next/navigation';
import { AssistedAccessError, compensateAssistedAccess, createBackendHeaders, endAssistedAccess, getAssistedAccessStatus, getCurrentTenant, getMe, startAssistedAccess } from '../lib/backend';
import { activeMembershipById, type CurrentUserProfile } from '../lib/contracts';
import { clearAssistedSession, getBackendBaseUrl, getSession, getSessionWorkspaceScope, saveAssistedSession, saveSelectedTenant, withTenant, type OidcSession } from '../lib/session';

export interface WorkspaceActionState {
  outcome: 'idle' | 'accepted' | 'rejected' | 'reconcile';
  sequence: number;
  tenantId?: string;
  tenantName?: string;
  message?: string;
}

export interface AssistedAccessActionResult { outcome: 'accepted' | 'rejected' | 'retry'; }
export type AssistedTenantChoice = { tenantId: string; name: string };
export type AssistedTargetChoice = { userId: string; displayName: string; tenantRole: 'Owner' | 'Admin' | 'Member' };
export type AssistedConsoleResult = { outcome: 'accepted'; actorId: string; actorName: string; actorRole: 'Support' | 'Admin'; tenants: AssistedTenantChoice[] } | { outcome: 'rejected' | 'retry' };
export type AssistedTargetsResult = { outcome: 'accepted'; targets: AssistedTargetChoice[] } | { outcome: 'rejected' | 'retry' };
export type AssistedPresentationResult = { outcome: 'accepted'; actorId: string; actorName: string; actorRole: 'Support' | 'Admin'; effectiveName: string; tenantRole: string; tenantName: string; expiresAt: number } | { outcome: 'recovered' | 'retry' };
export type AuditOption = { key: string; label: string };
export type AuditIdentity = { displayName: string; role: string };
export type AuditHistoryItem = { recordId: string; actor: AuditIdentity; effective: AuditIdentity; tenant: { name: string }; outcome: 'Started' | 'Ended' | 'Expired' | 'Denied'; requestedAtUtc: string; expiresAtUtc: string; completedAtUtc: string | null };
export type AuditHistoryData = { items: AuditHistoryItem[]; actors: AuditOption[]; targets: AuditOption[]; tenants: AuditOption[]; page: number; pageSize: number; totalCount: number; previousPage: number | null; nextPage: number | null; snapshotUtc: string; actorScopeFixed: boolean };
export type AuditHistoryResult = { outcome: 'accepted'; viewerName: string; viewerRole: string; scopeName: string; data: AuditHistoryData } | { outcome: 'rejected' | 'retry' };
export type AuditDetail = AuditHistoryItem & { reason: string; timeline: { event: string; occurredAtUtc: string }[] };
export type AuditDetailResult = { outcome: 'accepted'; detail: AuditDetail } | { outcome: 'rejected' | 'retry' };
export type AuditHistoryInput = { fromUtc: string; toUtc: string; outcome?: string; actorKey?: string; targetKey?: string; tenantKey?: string; page?: number; snapshotUtc?: string };
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
const INTERNAL_ID = /^[A-Za-z0-9._:@|+-]{1,128}$/;
const SENSITIVE_REASON = /(?:bearer[\s:=]+|(?:password|token|secret|api[\s_-]*key)\s*["']?\s*[:=])/i;

async function operator(): Promise<{ session: OidcSession; actorName: string; actorRole: 'Support' | 'Admin' } | null> {
  const session = await getSession();
  if (!session || session.mode !== 'oidc' || session.assisted || !['Support', 'Admin'].includes(session.platformRole)) return null;
  const profile = await getMe(session);
  return profile.userId === session.userId && profile.permissions.canReadAcrossTenants
    ? { session, actorName: profile.accountDisplayName, actorRole: session.platformRole as 'Support' | 'Admin' } : null;
}

async function safeJson(path: string, session: OidcSession, stripTenant = true): Promise<unknown> {
  let response: Response;
  try {
    const headers = await createBackendHeaders(session, false);
    delete headers['Content-Type'];
    if (stripTenant) delete headers['X-Tenant-Id'];
    response = await fetch(`${getBackendBaseUrl()}${path}`, { headers, cache: 'no-store', signal: AbortSignal.timeout(8_000) });
  }
  catch { throw new Error('retry'); }
  if (!response.ok) throw new Error(response.status >= 500 || response.status === 408 || response.status === 429 ? 'retry' : 'rejected');
  const length = Number(response.headers.get('content-length')); if (Number.isFinite(length) && length > 64 * 1024) { await response.body?.cancel(); throw new Error('retry'); }
  if (!response.body) throw new Error('retry'); const reader = response.body.getReader(); const chunks: Uint8Array[] = []; let total = 0;
  while (true) { const { done, value } = await reader.read(); if (done) break; total += value.byteLength; if (total > 64 * 1024) { await reader.cancel(); throw new Error('retry'); } chunks.push(value); }
  const joined = new Uint8Array(total); let offset = 0; for (const chunk of chunks) { joined.set(chunk, offset); offset += chunk.byteLength; }
  try { return JSON.parse(new TextDecoder().decode(joined)) as unknown; } catch { throw new Error('retry'); }
}

function failure(error: unknown): { outcome: 'rejected' | 'retry' } { return { outcome: error instanceof Error && error.message === 'rejected' ? 'rejected' : 'retry' }; }
function item(value: unknown): Record<string, unknown> | null { return value && typeof value === 'object' && !Array.isArray(value) ? value as Record<string, unknown> : null; }

export async function loadAssistedAccessConsoleAction(): Promise<AssistedConsoleResult> {
  try {
    const access = await operator(); if (!access) return { outcome: 'rejected' };
    const body = await safeJson('/api/assisted-access/tenants', access.session); if (!Array.isArray(body)) throw new Error('retry');
    const tenants = body.map(item).map(row => ({ tenantId: `${row?.tenantId ?? ''}`, name: `${row?.name ?? ''}` }));
    if (tenants.some(row => !GUID.test(row.tenantId) || !row.name.trim() || row.name.length > 200)) throw new Error('retry');
    return { outcome: 'accepted', actorId: access.session.userId, actorName: access.actorName, actorRole: access.actorRole, tenants };
  } catch (error) { return failure(error); }
}

export async function loadAssistedAccessTargetsAction(tenantId: string): Promise<AssistedTargetsResult> {
  try {
    if (!GUID.test(tenantId)) return { outcome: 'rejected' }; const access = await operator(); if (!access) return { outcome: 'rejected' };
    const body = await safeJson(`/api/assisted-access/tenants/${tenantId}/targets`, access.session); if (!Array.isArray(body)) throw new Error('retry');
    const targets = body.map(item).map(row => ({ userId: `${row?.userId ?? ''}`, displayName: `${row?.displayName ?? ''}`, tenantRole: `${row?.tenantRole ?? ''}` as AssistedTargetChoice['tenantRole'], platformRole: row?.platformRole }));
    if (targets.some(row => !INTERNAL_ID.test(row.userId) || !row.displayName.trim() || row.displayName.length > 200 || row.platformRole !== 'User' || !['Owner', 'Admin', 'Member'].includes(row.tenantRole))) throw new Error('retry');
    return { outcome: 'accepted', targets: targets.map(({ platformRole: _, ...row }) => row) };
  } catch (error) { return failure(error); }
}

export async function loadAssistedAccessPresentationAction(): Promise<AssistedPresentationResult> {
  const session = await getSession(); if (!session || session.mode !== 'oidc' || !session.assisted) return { outcome: 'recovered' };
  try { const status = await getAssistedAccessStatus(session); return { outcome: 'accepted', actorId: status.actor.userId, actorName: status.actor.accountDisplayName, actorRole: status.actor.platformRole, effectiveName: status.effective.accountDisplayName, tenantRole: status.effective.tenantRole, tenantName: status.tenantName, expiresAt: status.expiresAt }; }
  catch (error) { if (error instanceof AssistedAccessError && error.kind === 'transient') return { outcome: 'retry' }; await clearAssistedSession(); return { outcome: 'recovered' }; }
}

function startInput(formData: FormData): { tenantId: string; targetUserId: string; reason: string; durationMinutes?: number } | null {
  const tenantId = `${formData.get('tenantId') ?? ''}`.trim(); const targetUserId = `${formData.get('targetUserId') ?? ''}`.trim(); const reason = `${formData.get('reason') ?? ''}`.trim();
  const rawDuration = `${formData.get('durationMinutes') ?? ''}`.trim(); const durationMinutes = rawDuration ? Number(rawDuration) : undefined;
  return GUID.test(tenantId) && INTERNAL_ID.test(targetUserId) && reason.length >= 10 && reason.length <= 500 && !/[\r\n\u0000-\u001f]/.test(reason) && !SENSITIVE_REASON.test(reason) && (durationMinutes === undefined || Number.isInteger(durationMinutes) && durationMinutes >= 1 && durationMinutes <= 30)
    ? { tenantId, targetUserId, reason, ...(durationMinutes ? { durationMinutes } : {}) } : null;
}

export async function startAssistedAccessAction(formData: FormData): Promise<AssistedAccessActionResult> {
  const session = await getSession(); const input = startInput(formData);
  if (!session || session.mode !== 'oidc' || !input) return { outcome: 'rejected' };
  try {
    const state = await startAssistedAccess(session, input);
    try { await saveAssistedSession(session, state); } catch { try { await compensateAssistedAccess(session, { ...state, actorUserId: session.userId, actorRole: session.platformRole as 'Support' | 'Admin', binding: session.binding }); } catch {} return { outcome: 'retry' }; }
    revalidatePath('/', 'layout'); return { outcome: 'accepted' };
  } catch (error) { return { outcome: error instanceof AssistedAccessError && error.kind === 'transient' ? 'retry' : 'rejected' }; }
}

export async function exitAssistedAccessAction(): Promise<AssistedAccessActionResult> {
  const session = await getSession();
  if (!session || session.mode !== 'oidc') return { outcome: 'rejected' };
  if (!session.assisted) return { outcome: 'accepted' };
  try { await endAssistedAccess(session); await clearAssistedSession(); revalidatePath('/', 'layout'); return { outcome: 'accepted' }; }
  catch (error) { if (error instanceof AssistedAccessError && error.kind !== 'transient') { await clearAssistedSession(); return { outcome: 'accepted' }; } return { outcome: 'retry' }; }
}

async function auditAccess() {
  const session = await getSession(); if (!session || session.mode !== 'oidc' || session.assisted) return null;
  const profile = await getMe(session); if (profile.userId !== session.userId) return null;
  const isOperator = (session.platformRole === 'Support' || session.platformRole === 'Admin') && profile.permissions.canReadAcrossTenants;
  const membership = activeMembershipById(profile.memberships, session.tenantId);
  if (!isOperator && (session.platformRole !== 'User' || membership?.role !== 'Owner')) return null;
  return { session, stripTenant: isOperator, viewerName: profile.accountDisplayName, viewerRole: session.platformRole, scopeName: isOperator ? `${profile.accountDisplayName} only` : membership!.tenantName };
}
const auditDate = (value: unknown) => typeof value === 'string' && value.length <= 40 && Number.isFinite(Date.parse(value)) ? value : null;
const auditIdentity = (value: unknown): AuditIdentity | null => { const row = item(value); const displayName = `${row?.displayName ?? ''}`; const role = `${row?.role ?? ''}`; return displayName && displayName.length <= 200 && ['User', 'Support', 'Admin', 'Owner', 'Member', 'Unavailable role'].includes(role) ? { displayName, role } : null; };
function auditOptions(value: unknown): AuditOption[] | null { if (!Array.isArray(value) || value.length > 100) return null; const rows = value.map(item).map(row => ({ key: `${row?.key ?? ''}`, label: `${row?.label ?? ''}` })); return rows.every(row => GUID.test(row.key) && row.label.trim() === row.label && row.label.length <= 200) ? rows : null; }
function auditRow(value: unknown): AuditHistoryItem | null {
  const row = item(value); const actor = auditIdentity(row?.actor); const effective = auditIdentity(row?.effective); const tenant = item(row?.tenant); const tenantName = `${tenant?.name ?? ''}`; const requestedAtUtc = auditDate(row?.requestedAtUtc); const expiresAtUtc = auditDate(row?.expiresAtUtc); const completedAtUtc = row?.completedAtUtc === null ? null : auditDate(row?.completedAtUtc);
  return row && GUID.test(`${row.recordId ?? ''}`) && actor && effective && tenantName.trim() === tenantName && tenantName.length > 0 && tenantName.length <= 200 && ['Started', 'Ended', 'Expired', 'Denied'].includes(`${row.outcome ?? ''}`) && requestedAtUtc && expiresAtUtc && (completedAtUtc || row.completedAtUtc === null) ? { recordId: `${row.recordId}`, actor, effective, tenant: { name: tenantName }, outcome: `${row.outcome}` as AuditHistoryItem['outcome'], requestedAtUtc, expiresAtUtc, completedAtUtc } : null;
}
function auditHistory(value: unknown): AuditHistoryData | null {
  const row = item(value); if (!row || JSON.stringify(row).match(/"(?:sessionId|correlationId|userId|tenantId)"\s*:/i) || !Array.isArray(row.items) || row.items.length > 50) return null;
  const items = row.items.map(auditRow); const actors = auditOptions(row.actors); const targets = auditOptions(row.targets); const tenants = auditOptions(row.tenants); const snapshotUtc = auditDate(row.snapshotUtc);
  const integers = Number.isInteger(row.page) && Number(row.page) >= 1 && Number(row.page) <= 100 && Number.isInteger(row.pageSize) && Number(row.pageSize) >= 1 && Number(row.pageSize) <= 50 && Number.isInteger(row.totalCount) && Number(row.totalCount) >= 0; const navigation = [row.previousPage, row.nextPage].every(value => value === null || Number.isInteger(value) && Number(value) >= 1 && Number(value) <= 100);
  return items.every(Boolean) && actors && targets && tenants && snapshotUtc && integers && navigation && typeof row.actorScopeFixed === 'boolean' ? { items: items as AuditHistoryItem[], actors, targets, tenants, page: Number(row.page), pageSize: Number(row.pageSize), totalCount: Number(row.totalCount), previousPage: row.previousPage as number | null, nextPage: row.nextPage as number | null, snapshotUtc, actorScopeFixed: row.actorScopeFixed } : null;
}
export async function loadAssistedAccessAuditHistoryAction(input: AuditHistoryInput): Promise<AuditHistoryResult> {
  try {
    const access = await auditAccess(); if (!access || !auditDate(input.fromUtc) || !auditDate(input.toUtc) || input.outcome && !['Started', 'Ended', 'Expired', 'Denied'].includes(input.outcome) || [input.actorKey, input.targetKey, input.tenantKey].some(value => value && !GUID.test(value)) || input.page && (!Number.isInteger(input.page) || input.page < 1 || input.page > 100) || input.snapshotUtc && !auditDate(input.snapshotUtc)) return { outcome: 'rejected' };
    const now = new Date(); const toUtc = Date.parse(input.toUtc) > now.getTime() && input.toUtc.slice(0, 10) === now.toISOString().slice(0, 10) ? now.toISOString() : input.toUtc;
    const params = new URLSearchParams({ fromUtc: input.fromUtc, toUtc, page: `${input.page ?? 1}`, pageSize: '25' }); for (const key of ['outcome', 'actorKey', 'targetKey', 'tenantKey', 'snapshotUtc'] as const) if (input[key]) params.set(key, input[key]!);
    const data = auditHistory(await safeJson(`/api/assisted-access/audit-history?${params}`, access.session, access.stripTenant)); if (!data) throw new Error('retry');
    return { outcome: 'accepted', viewerName: access.viewerName, viewerRole: access.viewerRole, scopeName: access.scopeName, data };
  } catch (error) { return failure(error); }
}
export async function loadAssistedAccessAuditDetailAction(recordId: string): Promise<AuditDetailResult> {
  try {
    const access = await auditAccess(); if (!access || !GUID.test(recordId)) return { outcome: 'rejected' };
    const body = item(await safeJson(`/api/assisted-access/audit-history/${recordId}`, access.session, access.stripTenant)); if (!body || JSON.stringify(body).match(/"(?:sessionId|correlationId|userId|tenantId)"\s*:/i)) throw new Error('retry'); const base = auditRow(body); const reason = `${body.reason ?? ''}`; const timeline = Array.isArray(body.timeline) ? body.timeline.map(item).map(row => ({ event: `${row?.event ?? ''}`, occurredAtUtc: auditDate(row?.occurredAtUtc) ?? '' })) : [];
    if (!base || reason.length < 10 || reason.length > 500 || /[\r\n\u0000-\u001f]/.test(reason) || !timeline.length || timeline.length > 6 || timeline.some(row => !row.event || row.event.length > 100 || !row.occurredAtUtc)) throw new Error('retry');
    return { outcome: 'accepted', detail: { ...base, reason, timeline } };
  } catch (error) { return failure(error); }
}

export async function readWorkspaceScopeAction(): Promise<string> {
  return getSessionWorkspaceScope(await getSession());
}

export async function updateWorkspaceAction(previous: WorkspaceActionState, formData: FormData): Promise<WorkspaceActionState> {
  const session = await getSession();
  if (!session) redirect('/auth/login?returnTo=/sell');
  if (session.mode === 'oidc' && session.assisted) return { outcome: 'rejected', sequence: previous.sequence + 1, message: 'Business selection is unavailable during assisted access.' };
  const tenantId = `${formData.get('tenantId') ?? ''}`.trim();
  let profile: CurrentUserProfile;
  try { profile = await getMe(session); } catch {
    return { outcome: 'reconcile', sequence: previous.sequence + 1, message: 'Business access could not be confirmed. Reload the page to continue safely.' };
  }
  const currentMembership = activeMembershipById(profile.memberships, session.tenantId);
  if (!currentMembership) {
    return { outcome: 'reconcile', sequence: previous.sequence + 1, message: 'Business access changed. Reload the page to continue safely.' };
  }
  let accepted: { tenantId: string; tenantName: string };
  try {
    const membership = activeMembershipById(profile.memberships, tenantId);
    if (!membership) throw new Error('invalid business');
    const candidate = withTenant(session, membership.tenantId);
    const current = await getCurrentTenant(candidate);
    await saveSelectedTenant(session, membership.tenantId);
    accepted = { tenantId: membership.tenantId, tenantName: current.tenantName };
  } catch {
    return { outcome: 'rejected', sequence: previous.sequence + 1, message: `We couldn’t change your business. Your current business is still ${currentMembership.tenantName}. Try again.` };
  }
  try { revalidatePath('/', 'layout'); } catch { /* The client keeps content masked until refreshed props confirm this accepted tenant. */ }
  return { outcome: 'accepted', sequence: previous.sequence + 1, ...accepted };
}
