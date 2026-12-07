import 'server-only';

import { createBackendHeaders } from './backend';
import {
  isRecord, MANAGEMENT_PAGE_SIZE, parseManagedItem, parseManagedPage, parseTaxRate,
  type ItemInput, type ItemWrite, type ManagedItem, type ManagedPage, type ManagedQuery, type TaxRate
} from './catalog-management-contracts';
import { cancelCatalogResponse, readBoundedCatalogJson } from './catalog-transport';
import { activeMembershipById } from './contracts';
import { getBackendBaseUrl, getSessionLookup } from './session';
import { resolveWorkspace, type WorkspaceResolution } from './workspace';

type ReadyWorkspace = Extract<WorkspaceResolution, { kind: 'ready' }>;

export function canManageCatalog(workspace: ReadyWorkspace): boolean {
  if (workspace.session.mode === 'oidc' && workspace.session.assisted) return false;
  const membership = activeMembershipById(workspace.memberships, workspace.session.tenantId);
  return workspace.profile.platformRole === 'User' && (membership?.role === 'Owner' || membership?.role === 'Admin');
}

export class CatalogManagementError extends Error {
  constructor(readonly status: number, readonly fields: Record<string, string> = {}) {
    super('Catalog management request failed');
  }
}

export async function requireCatalogManager(expectedTenantId: string): Promise<ReadyWorkspace> {
  const lookup = await getSessionLookup();
  if (!lookup.session || lookup.stale || (lookup.session.mode === 'oidc' && lookup.session.assisted)) {
    throw new CatalogManagementError(403);
  }
  const workspace = await resolveWorkspace(lookup.session);
  if (workspace.kind !== 'ready' || workspace.session.tenantId !== expectedTenantId || !canManageCatalog(workspace)) {
    throw new CatalogManagementError(403);
  }
  return workspace;
}

const fieldNames = ['type', 'name', 'price', 'taxRateId', 'brand', 'stockQuantity', 'durationMinutes', 'icon', 'tileColor', 'rate', 'expectedVersion'];

function fieldErrors(value: unknown): Record<string, string> {
  if (!isRecord(value)) return {};
  const result: Record<string, string> = {};
  if (isRecord(value.errors)) {
    for (const [field, errors] of Object.entries(value.errors)) {
      const key = fieldNames.find(name => name.toLowerCase() === field.toLowerCase());
      if (key && Array.isArray(errors) && typeof errors[0] === 'string') result[key] = errors[0].slice(0, 300);
    }
  } else if (Array.isArray(value.errors)) {
    for (const detail of value.errors) {
      if (!isRecord(detail) || typeof detail.name !== 'string' || typeof detail.reason !== 'string') continue;
      const key = fieldNames.find(name => name.toLowerCase() === String(detail.name).toLowerCase());
      if (key) result[key] = detail.reason.slice(0, 300);
    }
  }
  return result;
}

async function managementRequest(workspace: ReadyWorkspace, path: string, method = 'GET', data?: object): Promise<unknown> {
  if (!canManageCatalog(workspace)) throw new CatalogManagementError(403);
  const headers = await createBackendHeaders(workspace.session, false, { includeContentType: !!data, accept: 'application/json' });
  if (headers['X-Tenant-Id'] !== workspace.session.tenantId) throw new CatalogManagementError(403);
  let response: Response;
  try {
    response = await fetch(`${getBackendBaseUrl()}${path}`, {
      method, headers, body: data ? JSON.stringify(data) : undefined, cache: 'no-store', signal: AbortSignal.timeout(8_000)
    });
  } catch {
    throw new CatalogManagementError(503);
  }
  if (response.status === 400) {
    const body = await readBoundedCatalogJson(response).catch(() => null);
    throw new CatalogManagementError(400, fieldErrors(body));
  }
  if (!response.ok) {
    await cancelCatalogResponse(response);
    throw new CatalogManagementError(response.status);
  }
  return response.status === 204 ? null : readBoundedCatalogJson(response);
}

export async function loadManagedCatalog(workspace: ReadyWorkspace, query: ManagedQuery): Promise<ManagedPage> {
  const parameters = new URLSearchParams({ ...query, page: String(query.page), pageSize: String(MANAGEMENT_PAGE_SIZE) });
  const page = parseManagedPage(await managementRequest(workspace, `/api/catalog/manage?${parameters}`));
  if (!page || page.items.some(item => item.type !== query.type)) throw new CatalogManagementError(503);
  return page;
}

export async function loadTaxRates(workspace: ReadyWorkspace): Promise<TaxRate[]> {
  const payload = await managementRequest(workspace, '/api/catalog/tax-rates');
  if (!isRecord(payload) || !Array.isArray(payload.rates)) throw new CatalogManagementError(503);
  const rates = payload.rates.map(parseTaxRate);
  if (rates.some(rate => rate === null)) throw new CatalogManagementError(503);
  return rates as TaxRate[];
}

export async function registerTaxRate(workspace: ReadyWorkspace, name: string, rate: number): Promise<TaxRate> {
  const tax = parseTaxRate(await managementRequest(workspace, '/api/catalog/tax-rates', 'POST', { name, rate }));
  if (!tax) throw new CatalogManagementError(503);
  return tax;
}

export async function saveCatalogItem(workspace: ReadyWorkspace, item: ItemInput, write: ItemWrite): Promise<ManagedItem> {
  const path = '/api/catalog/manage/items';
  const response = 'id' in write
    ? await managementRequest(workspace, `${path}/${write.id}`, 'PUT', { ...item, expectedVersion: write.expectedVersion })
    : await managementRequest(workspace, path, 'POST', { ...item, requestId: write.requestId });
  const saved = parseManagedItem(response);
  if (!saved || ('id' in write && saved.id !== write.id)) throw new CatalogManagementError(503);
  return saved;
}

export async function archiveCatalogItem(workspace: ReadyWorkspace, id: string, expectedVersion: number): Promise<void> {
  await managementRequest(workspace, `/api/catalog/manage/items/${id}?expectedVersion=${expectedVersion}`, 'DELETE');
}
