'use server';

import { revalidatePath } from 'next/cache';
import {
  archiveCatalogItem, CatalogManagementError, loadManagedCatalog, registerTaxRate, requireCatalogManager, saveCatalogItem
} from '../../../lib/catalog-management';
import {
  isCatalogId, isManagedType, isRecord, isVersion,
  type ItemInput, type ItemWrite, type ManagedItem, type ManagedQuery, type ManagementPageResult, type TaxRate, type WriteResult
} from '../../../lib/catalog-management-contracts';

function writeFailure<T>(error: unknown): WriteResult<T> {
  if (!(error instanceof CatalogManagementError)) return { outcome: 'retry' };
  if (error.status === 401 || error.status === 403) return { outcome: 'forbidden' };
  if (error.status === 409 || error.status === 404) return { outcome: 'conflict' };
  return error.status === 400 ? { outcome: 'invalid', fields: error.fields } : { outcome: 'retry' };
}

export async function loadManagedCatalogAction(expectedTenantId: string, query: ManagedQuery): Promise<ManagementPageResult> {
  if (!isRecord(query) || !isManagedType(query.type) || !isVersion(query.page) || query.page > 10_000 ||
    typeof query.search !== 'string' || query.search.length > 160) return { outcome: 'retry' };
  try {
    const workspace = await requireCatalogManager(expectedTenantId);
    return { outcome: 'accepted', value: await loadManagedCatalog(workspace, query) };
  } catch (error) {
    return { outcome: error instanceof CatalogManagementError && [401, 403, 404].includes(error.status) ? 'forbidden' : 'retry' };
  }
}

export async function registerTaxRateAction(expectedTenantId: string, name: string, rate: number): Promise<WriteResult<TaxRate>> {
  try {
    const workspace = await requireCatalogManager(expectedTenantId);
    const value = await registerTaxRate(workspace, name, rate);
    revalidatePath('/dashboard/catalog');
    return { outcome: 'accepted', value };
  } catch (error) {
    return writeFailure(error);
  }
}

export async function saveCatalogItemAction(expectedTenantId: string, item: ItemInput, write: ItemWrite): Promise<WriteResult<ManagedItem>> {
  try {
    const workspace = await requireCatalogManager(expectedTenantId);
    if (!isRecord(item) || !isRecord(write) ||
      ('requestId' in write ? !isCatalogId(write.requestId) : !isCatalogId(write.id) || !isVersion(write.expectedVersion))) {
      return { outcome: 'invalid', fields: {} };
    }
    const { type, name, price, taxRateId, brand, stockQuantity, durationMinutes, icon, tileColor } = item;
    const value = await saveCatalogItem(workspace, { type, name, price, taxRateId, brand, stockQuantity, durationMinutes, icon, tileColor }, write);
    revalidatePath('/dashboard/catalog');
    revalidatePath('/dashboard');
    return { outcome: 'accepted', value };
  } catch (error) {
    return writeFailure(error);
  }
}

export async function archiveCatalogItemAction(expectedTenantId: string, id: string, expectedVersion: number): Promise<WriteResult<null>> {
  try {
    const workspace = await requireCatalogManager(expectedTenantId);
    if (!isCatalogId(id) || !isVersion(expectedVersion)) return { outcome: 'invalid', fields: {} };
    await archiveCatalogItem(workspace, id, expectedVersion);
    revalidatePath('/dashboard/catalog');
    revalidatePath('/dashboard');
    return { outcome: 'accepted', value: null };
  } catch (error) {
    return writeFailure(error);
  }
}
