'use client';

import { useEffect, useRef, useState } from 'react';
import { Button, Chip, Divider, MenuItem, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material';
import Link from 'next/link';
import { AppShell } from '../../../../components/app-shell';
import { DialogFrame } from '../../../../components/ui/dialog-frame';
import { EmptyState } from '../../../../components/ui/empty-state';
import { ErrorState } from '../../../../components/ui/error-state';
import { Field } from '../../../../components/ui/field';
import { LoadingState } from '../../../../components/ui/loading-state';
import { NoticeBanner } from '../../../../components/ui/notice-banner';
import { Panel } from '../../../../components/ui/panel';
import { loadAssistedAccessAuditDetailAction, loadAssistedAccessAuditHistoryAction, type AuditDetail, type AuditHistoryData, type AuditHistoryInput, type AuditHistoryResult } from '../../../workspace-actions';

const day = (date: Date) => date.toISOString().slice(0, 10); const today = day(new Date()); const initialFrom = day(new Date(Date.now() - 30 * 86400000));
const displayDate = (value: string) => new Date(value).toLocaleString();
function utcRange(from: string, to: string) { const end = to === today ? new Date().toISOString() : new Date(`${to}T00:00:00.000Z`).toISOString(); return { fromUtc: new Date(`${from}T00:00:00.000Z`).toISOString(), toUtc: end }; }
type Filters = { from: string; to: string; outcome: string; actorKey: string; targetKey: string; tenantKey: string };
const initialFilters: Filters = { from: initialFrom, to: today, outcome: '', actorKey: '', targetKey: '', tenantKey: '' };

export default function AssistedAccessAuditHistoryPage() {
  const sequence = useRef(0); const applied = useRef<AuditHistoryInput | null>(null); const [filters, setFilters] = useState(initialFilters); const [result, setResult] = useState<Extract<AuditHistoryResult, { outcome: 'accepted' }> | null>(null); const [state, setState] = useState<'loading' | 'rejected' | 'retry'>('loading'); const [detail, setDetail] = useState<AuditDetail | null>(null); const [detailBusy, setDetailBusy] = useState(false); const [notice, setNotice] = useState<string | null>(null);
  async function load(input: AuditHistoryInput) { const current = ++sequence.current; setResult(null); setDetail(null); setDetailBusy(false); setNotice(null); setState('loading'); const response = await loadAssistedAccessAuditHistoryAction(input); if (current !== sequence.current) return; if (response.outcome === 'accepted') { applied.current = input; setResult(response); } else setState(response.outcome); }
  useEffect(() => { const range = utcRange(initialFilters.from, initialFilters.to); void load(range); }, []);
  function apply() { const range = utcRange(filters.from, filters.to); void load({ ...range, outcome: filters.outcome || undefined, actorKey: filters.actorKey || undefined, targetKey: filters.targetKey || undefined, tenantKey: filters.tenantKey || undefined, page: 1 }); }
  function navigate(page: number | null, data: AuditHistoryData) { if (!page || !applied.current) return; void load({ ...applied.current, page, snapshotUtc: data.snapshotUtc }); }
  async function inspect(recordId: string) { const current = ++sequence.current; setDetail(null); setNotice(null); setDetailBusy(true); const response = await loadAssistedAccessAuditDetailAction(recordId); if (current !== sequence.current) return; setDetailBusy(false); if (response.outcome === 'accepted') setDetail(response.detail); else if (response.outcome === 'rejected') { setResult(null); setState('rejected'); } else setNotice('Protected session details could not be loaded. Try again.'); }
  const data = result?.data;
  return <AppShell accountName={result?.viewerName} contextLabel={result?.data.actorScopeFixed ? 'Support tools' : 'Business audit'} heading="Assisted-access history" subheading="Review who entered a customer workspace, who they acted as, and how the session ended." platformRole={result?.viewerRole as 'User' | 'Support' | 'Admin' | undefined} workspaceNavigation>
    <Stack spacing={2.5} sx={{ width: '100%', maxWidth: 1120, mx: 'auto', minWidth: 0 }}>
      {result ? <Button component={Link} href={result.data.actorScopeFixed ? '/support/assisted-access' : '/dashboard'} sx={{ alignSelf: 'flex-start' }}>{result.data.actorScopeFixed ? 'Back to support access' : 'Return to dashboard'}</Button> : null}
      {notice ? <NoticeBanner severity="error" role="status" ariaLive="polite">{notice}</NoticeBanner> : null}
      {!result && state === 'loading' ? <LoadingState label="Loading authorized audit history…" /> : null}
      {!result && state === 'rejected' ? <ErrorState message="Audit history is unavailable for this account or business." actionLabel="Return to dashboard" actionHref="/dashboard" /> : null}
      {!result && state === 'retry' ? <ErrorState message="Audit history could not be loaded safely." actionLabel="Try again" actionHref="/support/assisted-access/history" /> : null}
      {result && data ? <>
        <Panel title="Authorized history" description={`Scope: ${result.scopeName}. Filters never expand this server-owned boundary.`}>
          <Stack component="form" spacing={2} onSubmit={event => { event.preventDefault(); apply(); }}>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={1.5}>
              <Field fullWidth type="date" label="From" value={filters.from} inputProps={{ max: today }} onChange={event => setFilters(value => ({ ...value, from: event.target.value, actorKey: '', targetKey: '', tenantKey: '' }))} />
              <Field fullWidth type="date" label="To" value={filters.to} inputProps={{ max: today }} onChange={event => setFilters(value => ({ ...value, to: event.target.value, actorKey: '', targetKey: '', tenantKey: '' }))} />
              <Field select fullWidth label="Outcome" value={filters.outcome} onChange={event => setFilters(value => ({ ...value, outcome: event.target.value }))}><MenuItem value="">All outcomes</MenuItem>{['Started', 'Ended', 'Expired', 'Denied'].map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</Field>
            </Stack>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={1.5}>
              {data.actorScopeFixed ? <Field fullWidth disabled label="Actor" value="Authenticated operator" /> : <Field select fullWidth label="Actor" value={filters.actorKey} onChange={event => setFilters(value => ({ ...value, actorKey: event.target.value }))}><MenuItem value="">All actors</MenuItem>{data.actors.map(row => <MenuItem key={row.key} value={row.key}>{row.label}</MenuItem>)}</Field>}
              <Field select fullWidth label="Acting as" value={filters.targetKey} onChange={event => setFilters(value => ({ ...value, targetKey: event.target.value }))}><MenuItem value="">All users</MenuItem>{data.targets.map(row => <MenuItem key={row.key} value={row.key}>{row.label}</MenuItem>)}</Field>
              {data.tenants.length ? <Field select fullWidth label="Business" value={filters.tenantKey} onChange={event => setFilters(value => ({ ...value, tenantKey: event.target.value }))}><MenuItem value="">All businesses</MenuItem>{data.tenants.map(row => <MenuItem key={row.key} value={row.key}>{row.label}</MenuItem>)}</Field> : <Field fullWidth disabled label="Business" value={result.scopeName} />}
              <Button type="submit" variant="contained" sx={{ minHeight: 48, minWidth: 130 }}>Apply filters</Button>
            </Stack>
          </Stack>
        </Panel>
        <Panel title="Sessions" description={`${data.totalCount} authorized result${data.totalCount === 1 ? '' : 's'}. Actor and acting-as identities stay separate.`}>
          {!data.items.length ? <EmptyState title="No assisted-access sessions" description="Try a different authorized period or filter." /> : <>
            <Table sx={{ display: { xs: 'none', md: 'table' } }}><TableHead><TableRow><TableCell>Requested</TableCell><TableCell>Actor</TableCell><TableCell>Acting as</TableCell><TableCell>Business</TableCell><TableCell>Outcome</TableCell><TableCell align="right">Details</TableCell></TableRow></TableHead><TableBody>{data.items.map(row => <TableRow key={row.recordId}><TableCell>{displayDate(row.requestedAtUtc)}</TableCell><TableCell>{row.actor.displayName}<Typography variant="caption" display="block" color="text.secondary">{row.actor.role}</Typography></TableCell><TableCell>{row.effective.displayName}<Typography variant="caption" display="block" color="text.secondary">{row.effective.role}</Typography></TableCell><TableCell>{row.tenant.name}</TableCell><TableCell><Chip size="small" label={row.outcome} color={row.outcome === 'Denied' ? 'error' : row.outcome === 'Started' ? 'warning' : 'default'} /></TableCell><TableCell align="right"><Button onClick={() => void inspect(row.recordId)}>View</Button></TableCell></TableRow>)}</TableBody></Table>
            <Stack spacing={1.5} sx={{ display: { xs: 'flex', md: 'none' } }}>{data.items.map(row => <Stack key={row.recordId} spacing={1} sx={{ p: 2, border: '1px solid var(--aura-border)', borderRadius: 'var(--aura-radius)' }}><Stack direction="row" justifyContent="space-between" gap={1}><Typography fontWeight={750}>{row.tenant.name}</Typography><Chip size="small" label={row.outcome} /></Stack><Typography>Actor: {row.actor.displayName} · {row.actor.role}</Typography><Typography>Acting as: {row.effective.displayName} · {row.effective.role}</Typography><Typography color="text.secondary">{displayDate(row.requestedAtUtc)}</Typography><Button onClick={() => void inspect(row.recordId)} sx={{ alignSelf: 'flex-start' }}>View details</Button></Stack>)}</Stack>
          </>}
          <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" alignItems={{ sm: 'center' }} spacing={1.5} sx={{ mt: 2 }}><Typography color="text.secondary">Page {data.page}</Typography><Stack direction="row" spacing={1}><Button disabled={!data.previousPage} onClick={() => navigate(data.previousPage, data)}>Previous</Button><Button disabled={!data.nextPage} onClick={() => navigate(data.nextPage, data)}>Next</Button></Stack></Stack>
        </Panel>
      </> : null}
    </Stack>
    <DialogFrame open={detailBusy || Boolean(detail)} title="Assisted-access details" onClose={() => { if (!detailBusy) setDetail(null); }} closeDisabled={detailBusy} actions={<Button onClick={() => setDetail(null)} disabled={detailBusy}>Close</Button>}>
      {detailBusy ? <LoadingState label="Loading protected details…" /> : detail ? <Stack spacing={1.5}><Typography><strong>Actor:</strong> {detail.actor.displayName} · {detail.actor.role}</Typography><Typography><strong>Acting as:</strong> {detail.effective.displayName} · {detail.effective.role}</Typography><Typography><strong>Business:</strong> {detail.tenant.name}</Typography><Chip label={detail.outcome} sx={{ alignSelf: 'flex-start' }} /><Divider /><Typography fontWeight={750}>Recorded reason</Typography><Typography sx={{ overflowWrap: 'anywhere' }}>{detail.reason}</Typography><Divider /><Typography fontWeight={750}>Timeline</Typography>{detail.timeline.map((row, index) => <Typography key={`${row.occurredAtUtc}-${index}`}>{row.event} · {displayDate(row.occurredAtUtc)}</Typography>)}</Stack> : null}
    </DialogFrame>
  </AppShell>;
}
