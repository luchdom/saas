import 'server-only';

import { AssistedAccessError, createBackendHeaders } from './backend';
import { cancelCatalogResponse, readBoundedCatalogJson } from './catalog-transport';
import { activeMembershipById } from './contracts';
import {
  isPeopleRecord, isPersonId, parseClientChoice, parsePeoplePage, parsePersonProfile, parseStaffChoice, PEOPLE_PAGE_SIZE,
  type ClientChoice, type PeopleFailure, type PeoplePage, type PeopleQuery, type PeopleWrite, type PersonInput,
  type PersonKind, type PersonProfile, type StaffChoice
} from './people-contracts';
import { getBackendBaseUrl, getSessionLookup, getWorkspaceScope } from './session';
import { resolveWorkspace, type WorkspaceResolution } from './workspace';

type ReadyWorkspace = Extract<WorkspaceResolution, { kind: 'ready' }>;
export const peopleRoutes = { client: '/dashboard/clients', staff: '/dashboard/staff' } as const;
const paths = { client: '/api/clients', staff: '/api/staff' } as const;

export function peopleRole(workspace: ReadyWorkspace): 'Owner' | 'Admin' | 'Member' | null {
  if (workspace.session.mode !== 'oidc' || workspace.session.assisted || workspace.profile.platformRole !== 'User') return null;
  const member = activeMembershipById(workspace.memberships, workspace.session.tenantId);
  return member?.role === 'Owner' || member?.role === 'Admin' || member?.role === 'Member' ? member.role : null;
}

export function canManageStaff(workspace: ReadyWorkspace): boolean {
  const role = peopleRole(workspace);
  return role === 'Owner' || role === 'Admin';
}

export class PeopleRequestError extends Error {
  constructor(readonly status: number, readonly fields: Record<string, string> = {}) {
    super('The people request could not be completed.');
  }
}

export function peopleFailure(error: unknown): PeopleFailure {
  if (error instanceof AssistedAccessError && error.kind === 'terminal') return { outcome: 'forbidden' };
  if (!(error instanceof PeopleRequestError)) return { outcome: 'retry' };
  switch (error.status) {
    case 400: return { outcome: 'invalid', fields: error.fields };
    case 401:
    case 403: return { outcome: 'forbidden' };
    case 404: return { outcome: 'missing' };
    case 409: return { outcome: 'conflict' };
    default: return { outcome: 'retry' };
  }
}

export async function requirePeopleWorkspace(expectedTenantId: string, expectedSession: string): Promise<ReadyWorkspace> {
  if (!isPersonId(expectedTenantId) || typeof expectedSession !== 'string' || !/^[\w-]{43}$/.test(expectedSession)) {
    throw new PeopleRequestError(403);
  }
  const { session, stale } = await getSessionLookup();
  if (session?.mode !== 'oidc' || stale || session.assisted || session.tenantId !== expectedTenantId) throw new PeopleRequestError(403);
  if (await getWorkspaceScope(session, session.userId) !== expectedSession) throw new PeopleRequestError(403);
  const workspace = await resolveWorkspace(session);
  if (workspace.kind !== 'ready' || workspace.session.tenantId !== expectedTenantId || workspace.profile.userId !== session.userId || !peopleRole(workspace)) {
    throw new PeopleRequestError(403);
  }
  return workspace;
}

const personFields = ['fullName', 'email', 'phone', 'title', 'tag', 'avatarColor', 'requestId', 'expectedVersion'];
function parseFieldErrors(value: unknown): Record<string, string> {
  if (!isPeopleRecord(value)) return {};
  const fields: Record<string, string> = {};
  const nameOf = (field: string) => personFields.find(name => name.toLowerCase() === field.toLowerCase());
  if (isPeopleRecord(value.errors)) {
    for (const [field, errors] of Object.entries(value.errors)) {
      const key = nameOf(field);
      if (key && Array.isArray(errors) && typeof errors[0] === 'string') fields[key] = errors[0].slice(0, 300);
    }
  } else if (Array.isArray(value.errors)) {
    for (const detail of value.errors) {
      if (!isPeopleRecord(detail) || typeof detail.name !== 'string' || typeof detail.reason !== 'string') continue;
      const key = nameOf(detail.name);
      if (key) fields[key] = detail.reason.slice(0, 300);
    }
  }
  return fields;
}

async function peopleRequest(workspace: ReadyWorkspace, path: string, method = 'GET', body?: object): Promise<unknown> {
  if (!peopleRole(workspace)) throw new PeopleRequestError(403);
  const headers = await createBackendHeaders(workspace.session, false, { includeContentType: !!body, accept: 'application/json' });
  if (headers['X-Tenant-Id'] !== workspace.session.tenantId) throw new PeopleRequestError(403);
  let response: Response;
  try {
    response = await fetch(`${getBackendBaseUrl()}${path}`, {
      headers, method, body: body ? JSON.stringify(body) : undefined, cache: 'no-store', signal: AbortSignal.timeout(8_000)
    });
  } catch {
    throw new PeopleRequestError(503);
  }
  if (response.status === 400) {
    throw new PeopleRequestError(400, parseFieldErrors(await readBoundedCatalogJson(response).catch(() => null)));
  }
  if (!response.ok) {
    await cancelCatalogResponse(response);
    throw new PeopleRequestError(response.status);
  }
  return response.status === 204 ? null : readBoundedCatalogJson(response);
}

async function readPeoplePage<T>(workspace: ReadyWorkspace, path: string, query: PeopleQuery, parse: (value: unknown) => T | null): Promise<PeoplePage<T>> {
  const parameters = new URLSearchParams({ search: query.search.trim(), page: String(query.page), pageSize: String(PEOPLE_PAGE_SIZE) });
  const page = parsePeoplePage(await peopleRequest(workspace, `${path}?${parameters}`), parse);
  if (!page) throw new PeopleRequestError(503);
  return page;
}

export async function loadPeopleDirectory(workspace: ReadyWorkspace, kind: PersonKind, query: PeopleQuery): Promise<PeoplePage<PersonProfile>> {
  if (kind === 'staff' && !canManageStaff(workspace)) throw new PeopleRequestError(403);
  return readPeoplePage(workspace, paths[kind], query, value => parsePersonProfile(value, kind));
}

export async function loadClientChoices(workspace: ReadyWorkspace, query: PeopleQuery): Promise<PeoplePage<ClientChoice>> {
  return readPeoplePage(workspace, `${paths.client}/picker`, query, parseClientChoice);
}

export async function loadStaffChoices(workspace: ReadyWorkspace, query: PeopleQuery): Promise<PeoplePage<StaffChoice>> {
  return readPeoplePage(workspace, `${paths.staff}/picker`, query, parseStaffChoice);
}

async function readChoice<T extends {id: string}>(workspace: ReadyWorkspace, path: string, id: string, parse: (value: unknown) => T | null): Promise<T> {
  if (!isPersonId(id)) throw new PeopleRequestError(404);
  const item = parse(await peopleRequest(workspace, `${path}/picker/${id}`));
  if (!item || item.id !== id.toLowerCase()) throw new PeopleRequestError(503);
  return item;
}

export async function getClientChoice(workspace: ReadyWorkspace, id: string): Promise<ClientChoice> {
  return readChoice(workspace, paths.client, id, parseClientChoice);
}

export async function getStaffChoice(workspace: ReadyWorkspace, id: string): Promise<StaffChoice> {
  return readChoice(workspace, paths.staff, id, parseStaffChoice);
}

export async function savePersonProfile(workspace: ReadyWorkspace, kind: PersonKind, input: PersonInput, write: PeopleWrite): Promise<PersonProfile> {
  if (kind === 'staff' && !canManageStaff(workspace)) throw new PeopleRequestError(403);
  const path = paths[kind];
  const value = 'id' in write
    ? await peopleRequest(workspace, `${path}/${write.id}`, 'PUT', { ...input, expectedVersion: write.expectedVersion })
    : await peopleRequest(workspace, path, 'POST', { ...input, requestId: write.requestId });
  const profile = parsePersonProfile(value, kind);
  if (!profile || ('id' in write && profile.id !== write.id.toLowerCase())) throw new PeopleRequestError(503);
  return profile;
}

export async function archivePersonProfile(workspace: ReadyWorkspace, kind: PersonKind, id: string, expectedVersion: number): Promise<void> {
  if (!canManageStaff(workspace)) throw new PeopleRequestError(403);
  await peopleRequest(workspace, `${paths[kind]}/${id}?expectedVersion=${expectedVersion}`, 'DELETE');
}
