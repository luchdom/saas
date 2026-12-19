'use server';

import { createBackendHeaders } from '../../../lib/backend';
import { cancelCatalogResponse, readBoundedCatalogJson } from '../../../lib/catalog-transport';
import { requirePeopleWorkspace, peopleFailure } from '../../../lib/people-directory';
import { isPeopleRecord, isPersonId } from '../../../lib/people-contracts';
import { loadPosShop } from '../../../lib/pos-shop';
import { SALE_RESPONSE_LIMIT, type SaleContext, type SaleFailure, type SaleRead, type SaleRequest, type SaleWrite } from '../../../lib/sale-draft-contracts';
import { parseSaleRegister, parseSaleRequest } from '../../../lib/sale-draft-validation';
import { getBackendBaseUrl } from '../../../lib/session';

async function requestSale(context: SaleContext, command?: SaleRequest) {
  if (!context || (context.registerId !== null && !isPersonId(context.registerId))) return { outcome: 'forbidden' } as const;
  const workspace = await requirePeopleWorkspace(context.tenantId, context.scope);
  const shop = await loadPosShop(workspace.session);
  if (!shop) return { outcome: context.registerId === null ? 'unconfigured' : 'forbidden' } as const;
  if (shop.registerId !== context.registerId) return { outcome: 'forbidden' } as const;

  const headers = await createBackendHeaders(workspace.session, false, { includeContentType: !!command, accept: 'application/json' });
  if (headers['X-Tenant-Id'] !== workspace.session.tenantId) return { outcome: 'forbidden' } as const;
  const path = command ? '/api/pos/sale-drafts/commands' : '/api/pos/sale-drafts';
  const response = await fetch(`${getBackendBaseUrl()}${path}`, {
    method: command ? 'POST' : 'GET', headers,
    body: command ? JSON.stringify(command) : undefined,
    cache: 'no-store', signal: AbortSignal.timeout(8_000)
  });

  if (response.status === 400) {
    const problem = await readBoundedCatalogJson(response, SALE_RESPONSE_LIMIT).catch(() => null);
    if (isPeopleRecord(problem) && isPeopleRecord(problem.errors)) {
      if ('register' in problem.errors) return { outcome: 'unconfigured' } as const;
      if (command?.kind === 'Park' && 'parked' in problem.errors) return { outcome: 'parked-limit' } as const;
    }
    return { outcome: 'invalid' } as const;
  }
  if (!response.ok) {
    await cancelCatalogResponse(response).catch(() => undefined);
    const outcome = response.status === 401 || response.status === 403 ? 'forbidden'
      : response.status === 404 ? 'missing' : response.status === 409 ? 'conflict' : 'retry';
    return { outcome } satisfies SaleFailure;
  }

  const value = parseSaleRegister(await readBoundedCatalogJson(response, SALE_RESPONSE_LIMIT));
  return value ? { outcome: 'accepted', value } as const : { outcome: 'retry' } as const;
}

function requestFailure(error: unknown): SaleFailure {
  return { outcome: peopleFailure(error).outcome === 'forbidden' ? 'forbidden' : 'retry' };
}

export async function loadSaleDraftAction(context: SaleContext): Promise<SaleRead> {
  try {
    return await requestSale(context);
  } catch (error) {
    return requestFailure(error);
  }
}

export async function submitSaleDraftAction(context: SaleContext, input: SaleRequest): Promise<SaleWrite> {
  const command = parseSaleRequest(input);
  if (!command) return { outcome: 'invalid' };
  try {
    const result = await requestSale(context, command);
    if (result.outcome !== 'accepted') return result;
    const { appliedVersion } = result.value;
    return appliedVersion === undefined ? { outcome: 'retry' } : { ...result, appliedVersion };
  } catch (error) {
    return requestFailure(error);
  }
}
