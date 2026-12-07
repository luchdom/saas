'use client';

import { createContext, useContext, useState, type Dispatch, type SetStateAction } from 'react';
import type { TicketLineIntent } from '../lib/catalog-contracts';
import type { ClientChoice, StaffChoice } from '../lib/people-contracts';

export type SellDraft = {
  line: { intent: TicketLineIntent; amount: string } | null;
  client: ClientChoice | null;
  provider: StaffChoice | null;
};

export const emptySellDraft: SellDraft = { line: null, client: null, provider: null };
const SellDraftContext = createContext<readonly [SellDraft, Dispatch<SetStateAction<SellDraft>>] | null>(null);

export function SellDraftProvider({ children }: Readonly<{ children: React.ReactNode }>) {
  const state = useState<SellDraft>(emptySellDraft);
  return <SellDraftContext.Provider value={state}>{children}</SellDraftContext.Provider>;
}

export function useSellDraft() {
  const state = useContext(SellDraftContext);
  if (!state) throw new Error('Sell is outside the dashboard.');
  return state;
}
