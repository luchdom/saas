import 'server-only';

import { createBackendHeaders } from './backend';
import { parsePosShop, type PosShop } from './catalog-management-contracts';
import { cancelCatalogResponse, readBoundedCatalogJson } from './catalog-transport';
import { getBackendBaseUrl, type WebSession } from './session';

export async function loadPosShop(session: WebSession & { tenantId: string }): Promise<PosShop | null> {
  const headers = await createBackendHeaders(session, true, { includeContentType: false, accept: 'application/json' });
  if (headers['X-Tenant-Id'] !== session.tenantId) throw new Error('Shop tenant changed');
  const response = await fetch(`${getBackendBaseUrl()}/api/pos/shop`, {
    headers, cache: 'no-store', signal: AbortSignal.timeout(8_000)
  });
  if (!response.ok) {
    await cancelCatalogResponse(response);
    if (response.status === 404) return null;
    throw new Error('Shop context could not be loaded');
  }
  const shop = parsePosShop(await readBoundedCatalogJson(response));
  if (!shop) throw new Error('Shop response could not be read');
  return shop;
}
