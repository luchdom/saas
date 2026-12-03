import type { CatalogQuery } from './catalog-contracts';

/** Keeps delayed search work from overriding a newer tab, page, or clear-search intent. */
export class CatalogQueryLifecycle {
  private revision = 0;
  private current: CatalogQuery;

  constructor(initial: CatalogQuery) { this.current = initial; }

  immediate(next: CatalogQuery): CatalogQuery {
    this.revision += 1;
    this.current = next;
    return next;
  }

  schedule(search: string): { revision: number; search: string } {
    return { revision: this.revision, search };
  }

  consume(ticket: { revision: number; search: string }): CatalogQuery | null {
    if (ticket.revision !== this.revision) return null;
    return this.immediate({ ...this.current, page: 1, search: ticket.search });
  }
}
