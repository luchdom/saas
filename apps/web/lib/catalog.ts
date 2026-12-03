import 'server-only';

import { createBackendHeaders } from './backend';
import { parseCatalogPage, type CatalogPage, type CatalogQuery } from './catalog-contracts';
import { cancelCatalogResponse, readBoundedCatalogJson } from './catalog-transport';
import { getBackendBaseUrl, type WebSession } from './session';

export class CatalogRequestError extends Error {
  constructor(readonly status: number) {
    super('The catalog request could not be completed.');
  }
}

export async function loadCatalogPage(session: WebSession & { tenantId: string }, query: CatalogQuery): Promise<CatalogPage> {
  const headers = await createBackendHeaders(session, true, { includeContentType: false, accept: 'application/json' });
  if (headers['X-Tenant-Id'] !== session.tenantId) throw new CatalogRequestError(403);
  const parameters = new URLSearchParams({
    type: query.type,
    search: query.search,
    page: String(query.page),
    pageSize: String(query.pageSize)
  });
  let response: Response;
  try {
    response = await fetch(`${getBackendBaseUrl()}/api/catalog?${parameters.toString()}`, {
      headers,
      cache: 'no-store',
      signal: AbortSignal.timeout(8_000)
    });
  } catch {
    throw new CatalogRequestError(503);
  }
  if (!response.ok) {
    await cancelCatalogResponse(response);
    throw new CatalogRequestError(response.status);
  }
  let body: unknown;
  try { body = await readBoundedCatalogJson(response); } catch { throw new CatalogRequestError(503); }
  const page = parseCatalogPage(body, query.pageSize);
  if (!page) throw new CatalogRequestError(503);
  return page;
}

export function isForbiddenCatalogFailure(error: unknown): boolean {
  return error instanceof CatalogRequestError && (error.status === 401 || error.status === 403);
}
