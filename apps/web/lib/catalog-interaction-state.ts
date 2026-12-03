export type CatalogInteractionStatus = 'ready' | 'loading' | 'forbidden' | 'retry';

/** A retained result can be activated only when it belongs to the settled, authorized catalog. */
export function catalogEntryInteraction(status: CatalogInteractionStatus, isAvailable: boolean): { disabled: boolean; canActivate: boolean } {
  const canActivate = status === 'ready' && isAvailable;
  return { disabled: !canActivate, canActivate };
}
