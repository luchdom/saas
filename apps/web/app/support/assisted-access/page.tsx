'use client';

import { useEffect, useRef, useState } from 'react';
import { Button, MenuItem, Stack, Typography } from '@mui/material';
import { useRouter } from 'next/navigation';
import Link from 'next/link';
import { AnalyticsIdentity } from '../../../components/analytics-boundary';
import { AppShell, useAssistedAccessPresentation } from '../../../components/app-shell';
import { EmptyState } from '../../../components/ui/empty-state';
import { ErrorState } from '../../../components/ui/error-state';
import { DialogFrame } from '../../../components/ui/dialog-frame';
import { Toast } from '../../../components/ui/toast';
import { Field } from '../../../components/ui/field';
import { LoadingState } from '../../../components/ui/loading-state';
import { NoticeBanner } from '../../../components/ui/notice-banner';
import { Panel } from '../../../components/ui/panel';
import { loadAssistedAccessConsoleAction, loadAssistedAccessTargetsAction, startAssistedAccessAction, type AssistedConsoleResult, type AssistedTargetChoice } from '../../workspace-actions';

type Console = Extract<AssistedConsoleResult, { outcome: 'accepted' }>;
type Touched = { tenant: boolean; target: boolean; reason: boolean };
const untouched: Touched = { tenant: false, target: false, reason: false };
const unsafeReason = /[\r\n\u0000-\u001f]|(?:bearer[\s:=]+|(?:password|token|secret|api[\s_-]*key)\s*["']?\s*[:=])/i;

export default function AssistedAccessPage() {
  const router = useRouter(); const request = useRef(0); const reviewButton = useRef<HTMLButtonElement>(null);
  const assisted = useAssistedAccessPresentation();
  const [consoleData, setConsoleData] = useState<Console | null>(null); const [loadState, setLoadState] = useState<'loading' | 'rejected' | 'retry'>('loading');
  const [tenantKey, setTenantKey] = useState(''); const [targetKey, setTargetKey] = useState(''); const [targets, setTargets] = useState<AssistedTargetChoice[] | null>(null); const [targetState, setTargetState] = useState<'idle' | 'loading' | 'retry'>('idle');
  const [reason, setReason] = useState(''); const [duration, setDuration] = useState('10'); const [review, setReview] = useState(false); const [busy, setBusy] = useState(false); const [touched, setTouched] = useState<Touched>(untouched); const [notice, setNotice] = useState<string | null>(null);
  async function load() {
    request.current++; setConsoleData(null); setTenantKey(''); setTargetKey(''); setTargets(null); setTargetState('idle'); setTouched(untouched); setLoadState('loading');
    const result = await loadAssistedAccessConsoleAction(); if (result.outcome === 'accepted') setConsoleData(result); else setLoadState(result.outcome);
  }
  useEffect(() => { void load(); const url = new URL(window.location.href); const state = url.searchParams.get('assisted'); if (state === 'ended') setNotice('Assisted access ended. You are back in your own account.'); if (state === 'recovered') setNotice('Assisted access is no longer active. You are back in your own account.'); if (state === 'ended' || state === 'recovered') window.history.replaceState(null, '', '/support/assisted-access'); }, []);

  async function chooseTenant(value: string) {
    setTenantKey(value); setTargetKey(''); setTargets(null); setNotice(null); const sequence = ++request.current; const tenant = consoleData?.tenants[Number(value)];
    if (!tenant) { setTargetState('idle'); return; } setTargetState('loading'); const result = await loadAssistedAccessTargetsAction(tenant.tenantId); if (sequence !== request.current) return;
    if (result.outcome === 'accepted') { setTargets(result.targets); setTargetState('idle'); } else setTargetState('retry');
  }
  const selectedTenant = tenantKey === '' ? undefined : consoleData?.tenants[Number(tenantKey)]; const selectedTarget = targetKey === '' ? undefined : targets?.[Number(targetKey)];
  const cleanReason = reason.trim(); const reasonError = cleanReason.length < 10 || cleanReason.length > 500 || unsafeReason.test(reason); const valid = Boolean(selectedTenant && selectedTarget && !reasonError && Number(duration) >= 1 && Number(duration) <= 15);
  function openReview() { setTouched({ tenant: true, target: true, reason: true }); if (!valid) { const name = !selectedTenant ? 'tenantId' : !selectedTarget ? 'targetUserId' : 'reason'; window.requestAnimationFrame(() => (document.querySelector(`[name="${name}"]`) as HTMLElement | null)?.focus()); return; } setReview(true); }
  function closeReview() { if (busy) return; setReview(false); window.requestAnimationFrame(() => reviewButton.current?.focus()); }
  async function start() {
    if (!valid || busy || !selectedTenant || !selectedTarget) return; setBusy(true); setNotice(null); const form = new FormData(); form.set('tenantId', selectedTenant.tenantId); form.set('targetUserId', selectedTarget.userId); form.set('reason', cleanReason); form.set('durationMinutes', duration);
    const result = await startAssistedAccessAction(form); if (result.outcome === 'accepted') { router.replace('/sell'); router.refresh(); return; } setBusy(false); setReview(false);
    if (result.outcome === 'rejected') { setNotice('The selected access is no longer available. The authorized list was refreshed. Review again.'); await load(); window.requestAnimationFrame(() => reviewButton.current?.focus()); }
    else { setNotice('We could not start assisted access. Try again.'); window.requestAnimationFrame(() => reviewButton.current?.focus()); }
  }

  return <AppShell accountName={consoleData?.actorName} contextLabel="Support tools" heading="Support access" subheading="Start a time-limited, audited customer assistance session." platformRole={consoleData?.actorRole} workspaceNavigation>
    <Stack spacing={2.5} sx={{ width: '100%', maxWidth: 760, mx: 'auto' }}>
      {consoleData ? <Button component={Link} href="/support/assisted-access/history" sx={{ alignSelf: 'flex-start' }}>View audit history</Button> : null}
      {assisted?.kind === 'active' ? <AnalyticsIdentity userId={assisted.actorId} platformRole={assisted.actorRole} /> : consoleData ? <AnalyticsIdentity userId={consoleData.actorId} platformRole={consoleData.actorRole} /> : null}
      <Toast message={notice} severity={notice?.startsWith('Assisted access') ? 'success' : 'error'} onClose={() => setNotice(null)} />
      {!consoleData && loadState === 'loading' ? <LoadingState label="Loading authorized businesses…" /> : null}
      {!consoleData && loadState === 'rejected' ? <ErrorState message="Assisted access is available only to Support and Admin accounts." actionLabel="Back to Sell" actionHref="/sell" /> : null}
      {!consoleData && loadState === 'retry' ? <ErrorState message="Authorized businesses could not be loaded safely." actionLabel="Try again" actionHref="/support/assisted-access" /> : null}
      {consoleData ? <>
      <Panel title="Assistance scope" description="Choose one authorized business and one eligible user before recording the support reason.">
        {!consoleData.tenants.length ? <EmptyState title="No businesses available for assisted access" description="No authorized active business is available." /> : <Stack component="form" spacing={2} onSubmit={event => { event.preventDefault(); openReview(); }}>
          <Field select fullWidth name="tenantId" label="1. Business" value={tenantKey} onBlur={() => setTouched(value => ({ ...value, tenant: true }))} onChange={event => void chooseTenant(event.target.value)} error={touched.tenant && !selectedTenant} helperText={touched.tenant && !selectedTenant ? 'Choose an authorized business.' : 'Only server-authorized active businesses are listed.'}><MenuItem value="">Choose a business</MenuItem>{consoleData.tenants.map((row, index) => <MenuItem key={row.tenantId} value={`${index}`}>{row.name}</MenuItem>)}</Field>
          <Field select fullWidth disabled={!selectedTenant || targetState === 'loading'} name="targetUserId" label="2. User" value={targetKey} onBlur={() => setTouched(value => ({ ...value, target: true }))} onChange={event => setTargetKey(event.target.value)} error={touched.target && !selectedTarget} helperText={targetState === 'loading' ? 'Loading eligible users…' : touched.target && !selectedTarget ? 'Choose an eligible user.' : 'Only active User accounts with Owner, Admin, or Member access are listed.'}><MenuItem value="">Choose a user</MenuItem>{targets?.map((row, index) => <MenuItem key={row.userId} value={`${index}`}>{row.displayName} · {row.tenantRole}</MenuItem>)}</Field>
          {targets?.length === 0 ? <EmptyState title="No eligible users in this business" description="Choose another business or ask an administrator to confirm active membership." /> : null}
          {targetState === 'retry' ? <NoticeBanner severity="error">Eligible users could not be loaded. Choose the business again to retry.</NoticeBanner> : null}
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <Field fullWidth name="reason" label="3. Reason" value={reason} onBlur={() => setTouched(value => ({ ...value, reason: true }))} onChange={event => setReason(event.target.value)} error={touched.reason && reasonError} inputProps={{ maxLength: 500 }} autoComplete="off" helperText={touched.reason && reasonError ? 'Use 10–500 safe single-line characters.' : `Do not include credentials, tokens, customer payloads, payment data, health data, or other secrets. ${reason.length} / 500`} />
            <Field select name="durationMinutes" label="Duration" value={duration} onChange={event => setDuration(event.target.value)} sx={{ minWidth: { sm: 180 } }}>{[5, 10, 15].map(value => <MenuItem key={value} value={value}>{value} minutes</MenuItem>)}</Field>
          </Stack>
          <Button ref={reviewButton} type="submit" variant="contained" disabled={busy || !valid || targetState === 'loading'}>Review assistance</Button>
        </Stack>}
      </Panel>
      <Panel title="Safety boundary" description="Assisted access is temporary, visibly bannered, server-authorized, and audited. Business switching and platform administration remain unavailable.">{null}</Panel>
      </> : null}
    </Stack>
    <DialogFrame open={review} title="Review assisted access" onClose={closeReview} closeDisabled={busy} compact stackActions actions={<><Button disabled={busy} onClick={closeReview}>Cancel</Button><Button disabled={busy} variant="contained" onClick={() => void start()}>{busy ? 'Starting…' : 'Start assisted access'}</Button></>}>
      <Stack spacing={1.2} sx={{ overflowWrap: 'anywhere' }}><Typography>Actor: {consoleData?.actorName} ({consoleData?.actorRole})</Typography><Typography>Acting as: {selectedTarget?.displayName} ({selectedTarget?.tenantRole})</Typography><Typography>Business: {selectedTenant?.name}</Typography><Typography>Requested duration: {duration} minutes · ends {new Date(Date.now() + Number(duration) * 60_000).toLocaleString()}</Typography><Typography>Suppressed while assisted: business switching; platform tenant, user, role, and billing controls; starting another assisted session.</Typography><Typography color="text.secondary">The reason will be recorded securely and is not shown while assistance is active.</Typography></Stack>
    </DialogFrame>
  </AppShell>;
}
