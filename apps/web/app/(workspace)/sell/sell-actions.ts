'use server';

import { isCatalogItemType, type CatalogQuery, type LoadCatalogResult } from '../../../lib/catalog-contracts';
import { isForbiddenCatalogFailure, loadCatalogPage } from '../../../lib/catalog';
import { AssistedAccessError } from '../../../lib/backend';
import { getSessionLookup, getWorkspaceScope } from '../../../lib/session';
import { resolveWorkspace } from '../../../lib/workspace';

function validQuery(input: CatalogQuery): boolean {
  return isCatalogItemType(input.type) && Number.isInteger(input.page) && input.page >= 1 && input.page <= 10_000 &&
    input.pageSize === 24 && input.search.trim() === input.search && input.search.length <= 100;
}

export async function loadCatalogAction(input: CatalogQuery, expectedTenantId: string, expectedScope: string): Promise<LoadCatalogResult> {
  if (!validQuery(input)) return { outcome: 'retry' };
  try {
    const { session, stale } = await getSessionLookup();
    if (!session || stale) return { outcome: 'forbidden' };
    const tenantId = session.mode === 'oidc' ? session.assisted?.tenantId ?? session.tenantId : session.tenantId;
    if (tenantId !== expectedTenantId ||
        await getWorkspaceScope(session, session.userId) !== expectedScope) return { outcome: 'forbidden' };
    const workspace = await resolveWorkspace(session);
    if (workspace.kind !== 'ready' || workspace.session.tenantId !== expectedTenantId ||
        workspace.profile.userId !== session.userId) return { outcome: 'forbidden' };
    return { outcome: 'accepted', data: await loadCatalogPage(workspace.session, input) };
  } catch (error) {
    return { outcome: isForbiddenCatalogFailure(error) || (error instanceof AssistedAccessError && error.kind === 'terminal')
      ? 'forbidden' : 'retry' };
  }
}
