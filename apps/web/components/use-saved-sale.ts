'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import { loadSaleDraftAction, submitSaleDraftAction } from '../app/(workspace)/sell/sale-draft-actions';
import { matchesSaleTarget, type SaleCommand, type SaleContext, type SaleRead, type SaleRegister, type SaleRequest, type SaleTarget, type SaleWrite } from '../lib/sale-draft-contracts';

type Success = (value: SaleRegister, previous: SaleRegister) => void;
type Queued = { command: SaleCommand; id: string; target: SaleTarget; accepted?: Success; request?: SaleRequest };
type Problem = { command?: SaleCommand['kind']; message: string; retry?: 'command' | 'read' };

const conflict = 'This sale changed in another tab. Review the latest ticket and try again.';
const actions: Record<SaleCommand['kind'], string> = {
  AddItem: 'add the item', ChangeQuantity: 'change the quantity', RemoveLine: 'remove the item',
  SetCustomer: 'save the customer', SetProvider: 'save the provider', SetTip: 'save the tip',
  SetTipRecipient: 'save the tip recipient', Clear: 'clear the sale', Park: 'park the sale',
  Resume: 'resume the ticket', Discard: 'discard the ticket', ReviewTotals: 'check the sale totals'
};

function exclusive(command: SaleCommand['kind']) {
  return command === 'Clear' || command === 'Park' || command === 'Resume' || command === 'ReviewTotals';
}

export function useSavedSale(enabled: boolean, { tenantId, scope, registerId }: SaleContext) {
  const [response, setResponse] = useState<SaleRead | null>(enabled ? null : { outcome: 'forbidden' });
  const [busy, setBusy] = useState(false);
  const [checking, setChecking] = useState(false);
  const [locked, setLocked] = useState(false);
  const [problem, setProblem] = useState<Problem | null>(null);
  const [announcement, setAnnouncement] = useState('');
  const current = useRef<SaleRegister | null>(null);
  const queue = useRef<Queued[]>([]);
  const draining = useRef(false);
  const reading = useRef(false);
  const frozen = useRef(false);
  const uncertain = useRef(false);
  const generation = useRef(0);
  const live = useRef(false);
  const denied = useRef(false);

  const loseAccess = useCallback(() => {
    generation.current++;
    denied.current = true;
    queue.current = [];
    reading.current = false;
    draining.current = false;
    frozen.current = false;
    uncertain.current = false;
    current.current = null;
    setResponse({ outcome: 'forbidden' });
    setLocked(false);
    setChecking(false);
    setBusy(false);
    setProblem(null);
    setAnnouncement('');
  }, []);

  const read = useCallback(async () => {
    if (!enabled || denied.current || !live.current || draining.current || reading.current) return;
    const identity = generation.current;
    // A lost response can only be resolved by replaying its original payload.
    const accessCheckOnly = uncertain.current;
    reading.current = true;
    setChecking(true);
    if (!accessCheckOnly) setLocked(true);
    const result = await loadSaleDraftAction({ tenantId, scope, registerId }).catch(() => ({ outcome: 'retry' } as const));
    if (identity !== generation.current) return;
    reading.current = false;
    setChecking(false);
    if (result.outcome === 'forbidden') {
      loseAccess();
      return;
    }
    if (accessCheckOnly) return;
    setLocked(false);
    if (result.outcome === 'accepted') {
      current.current = result.value;
      setResponse(result);
      setProblem(previous => previous?.retry === 'read' ? null : previous);
    } else if (result.outcome === 'retry' && current.current) {
      setProblem({ message: 'Couldn’t check the saved sale. Try again.', retry: 'read' });
    } else {
      current.current = null;
      setAnnouncement('');
      setResponse(result);
    }
  }, [enabled, loseAccess, registerId, scope, tenantId]);

  useEffect(() => {
    live.current = true;
    denied.current = false;
    void read();
    const restore = (event: PageTransitionEvent) => { if (event.persisted) void read(); };
    const refocus = () => { if (document.visibilityState === 'visible') void read(); };
    window.addEventListener('pageshow', restore);
    window.addEventListener('focus', refocus);
    document.addEventListener('visibilitychange', refocus);
    return () => {
      live.current = false;
      generation.current++;
      queue.current = [];
      reading.current = false;
      draining.current = false;
      frozen.current = false;
      uncertain.current = false;
      window.removeEventListener('pageshow', restore);
      window.removeEventListener('focus', refocus);
      document.removeEventListener('visibilitychange', refocus);
    };
  }, [read]);

  async function drain() {
    if (draining.current || reading.current || !current.current || !live.current) return;
    const identity = generation.current;
    draining.current = true;
    uncertain.current = false;
    setBusy(true);
    setProblem(null);
    let refresh = false;

    while (queue.current.length && current.current) {
      const job = queue.current[0];
      const previous: SaleRegister = current.current;
      if (!matchesSaleTarget(previous, job.target)) {
        setProblem({ command: job.command.kind, message: conflict });
        if (job.target.version !== undefined && !job.request) {
          queue.current.shift();
          continue;
        }
        queue.current = [];
        break;
      }
      job.request ??= { ...job.command, commandId: job.id, expectedVersion: previous.version };
      const result: SaleWrite = await submitSaleDraftAction({ tenantId, scope, registerId }, job.request)
        .catch(() => ({ outcome: 'retry' } as const));
      if (identity !== generation.current) return;

      if (result.outcome === 'retry') {
        uncertain.current = true;
        setProblem({ command: job.command.kind, message: `Couldn’t confirm the request to ${actions[job.command.kind]}.`, retry: 'command' });
        break;
      }
      if (result.outcome === 'forbidden') {
        loseAccess();
        return;
      }

      queue.current.shift();
      if (result.outcome === 'accepted') {
        current.current = result.value;
        setResponse(result);
        if (result.value.version > result.appliedVersion) {
          queue.current = [];
          setProblem({ command: job.command.kind, message: conflict });
          break;
        }
        if (job.command.kind === 'AddItem' || job.command.kind === 'ChangeQuantity' || job.command.kind === 'RemoveLine') {
          const units = result.value.active?.lines.reduce((total, line) => total + line.quantity, 0) ?? 0;
          setAnnouncement(`Current Sale: ${units} ${units === 1 ? 'item' : 'items'}.`);
        }
        if (!previous.active && result.value.active && (job.command.kind === 'AddItem' || job.command.kind === 'SetCustomer')) {
          for (const queued of queue.current) {
            if (queued.target.ticketId === null && queued.target.version === undefined) {
              queued.target.ticketId = result.value.active.id;
            }
          }
        }
        job.accepted?.(result.value, previous);
      } else {
        queue.current = [];
        refresh = result.outcome === 'missing' || result.outcome === 'conflict';
        if (result.outcome === 'unconfigured') {
          current.current = null;
          setResponse(result);
        } else {
          const message = result.outcome === 'conflict' ? conflict :
            result.outcome === 'parked-limit' ? 'Resume or discard a parked sale before parking another.' :
            result.outcome === 'missing' ? 'This item, ticket or selection is no longer available.' :
            `Couldn’t ${actions[job.command.kind]}. Check the ticket and try again.`;
          setProblem({ command: job.command.kind, message });
        }
      }
    }

    draining.current = false;
    setBusy(false);
    if (!uncertain.current) {
      frozen.current = false;
      setLocked(false);
    } else {
      setLocked(true);
    }
    if (refresh) await read();
  }

  function submit(command: SaleCommand, accepted?: Success, expected?: SaleTarget) {
    const register = current.current;
    if (!register || !live.current || reading.current || frozen.current || uncertain.current) return false;
    if (expected && !matchesSaleTarget(register, expected)) {
      setProblem({ command: command.kind, message: conflict });
      return false;
    }
    if (exclusive(command.kind)) {
      frozen.current = true;
      setLocked(true);
    }
    queue.current.push({
      command, id: crypto.randomUUID(), target: { ticketId: register.active?.id ?? null, version: expected?.version }, accepted
    });
    void drain();
    return true;
  }

  function retry() {
    if (uncertain.current) void drain();
    else if (problem?.retry === 'read' || response?.outcome === 'retry') void read();
  }

  return { response, busy, checking, locked, problem, announcement, announce: setAnnouncement, submit, retry, loseAccess };
}
