'use server';

import { isCatalogItemType, type CatalogQuery, type LoadCatalogResult } from '../../lib/catalog-contracts';
import { isForbiddenCatalogFailure, loadCatalogPage } from '../../lib/catalog';
import { getSessionLookup } from '../../lib/session';
import { resolveWorkspace } from '../../lib/workspace';

function validQuery(input: CatalogQuery): boolean {
  return isCatalogItemType(input.type) && Number.isInteger(input.page) && input.page >= 1 && input.page <= 10_000 &&
    input.pageSize === 24 && input.search.trim() === input.search && input.search.length <= 100;
}

export async function loadCatalogAction(input: CatalogQuery, expectedTenantId: string): Promise<LoadCatalogResult> {
  if (!validQuery(input)) return { outcome: 'retry' };
  try {
    const lookup = await getSessionLookup();
    if (!lookup.session || lookup.stale) return { outcome: 'forbidden' };
    const workspace = await resolveWorkspace(lookup.session);
    if (workspace.kind !== 'ready' || workspace.session.tenantId !== expectedTenantId) return { outcome: 'forbidden' };
    return { outcome: 'accepted', data: await loadCatalogPage(workspace.session, input) };
  } catch (error) {
    return { outcome: isForbiddenCatalogFailure(error) ? 'forbidden' : 'retry' };
  }
}
