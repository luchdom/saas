'use client';
import { useRef, useState } from 'react';
import { Box, Button, Container, MenuItem, Stack, Typography } from '@mui/material';
import type { PlatformRole } from '../lib/contracts';
import type { DevelopmentSession } from '../lib/session';
import { EmptyState } from './ui/empty-state';
import { Field } from './ui/field';
import { LoadingState } from './ui/loading-state';
import { NoticeBanner } from './ui/notice-banner';
import { Panel } from './ui/panel';
const defaultTenantId = '4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201';
const tenantOptions = [{ id: defaultTenantId, label: 'Example Retail' }, { id: '4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202', label: 'Starter Demo' }];
const roles: PlatformRole[] = ['User', 'Support', 'Admin'];
const tenantIdPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

type FieldErrors = Partial<Record<'userId' | 'tenantId' | 'platformRole', string>>;
export function DevelopmentSessionAdapter({ initialSession }: Readonly<{ initialSession: DevelopmentSession | null }>) {
  const [active, setActive] = useState(initialSession);
  const [userId, setUserId] = useState(initialSession?.userId ?? 'dev-user-001');
  const [tenantId, setTenantId] = useState(initialSession?.tenantId ?? defaultTenantId);
  const [platformRole, setPlatformRole] = useState<PlatformRole>(initialSession?.platformRole ?? 'User');
  const [errors, setErrors] = useState<FieldErrors>({});
  const [pending, setPending] = useState<'start' | 'reset' | null>(null);
  const [status, setStatus] = useState<string | null>(null);
  const [failure, setFailure] = useState<string | null>(null);
  const userRef = useRef<HTMLInputElement>(null);
  const tenantRef = useRef<HTMLInputElement>(null);
  const roleRef = useRef<HTMLInputElement>(null);
  function validate(): FieldErrors {
    return {
      ...(userId.trim().length === 0 || userId.trim().length > 128 ? { userId: 'Enter a user ID.' } : {}),
      ...(!tenantIdPattern.test(tenantId.trim()) ? { tenantId: 'Enter a valid tenant ID.' } : {}),
      ...(!roles.includes(platformRole) ? { platformRole: 'Choose a supported platform role.' } : {})
    };
  }
  function focusFirst(nextErrors: FieldErrors) {
    if (nextErrors.userId) userRef.current?.focus(); else if (nextErrors.tenantId) tenantRef.current?.focus(); else if (nextErrors.platformRole) roleRef.current?.focus();
  }
  async function start(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const nextErrors = validate();
    setErrors(nextErrors);
    setStatus(null);
    setFailure(null);
    if (Object.keys(nextErrors).length > 0) {
      focusFirst(nextErrors);
      return;
    }
    setPending('start');
    try {
      const body = new FormData();
      body.set('userId', userId.trim());
      body.set('tenantId', tenantId.trim());
      body.set('platformRole', platformRole);
      body.set('redirectTo', '/dashboard');
      const response = await fetch('/api/dev/session', { method: 'POST', headers: { Accept: 'application/json' }, body });
      const result = await response.json() as { ok?: boolean; fieldErrors?: FieldErrors };
      if (!response.ok) {
        if (response.status === 400 && result.fieldErrors) {
          setErrors(result.fieldErrors);
          focusFirst(result.fieldErrors);
        } else {
          setFailure('We couldn’t start the simulated context. Check the values and try again.');
        }
        return;
      }

      setActive({ mode: 'development', userId: userId.trim(), tenantId: tenantId.trim(), platformRole });
      setStatus('Simulated context started. Open dashboard to continue.');
      window.setTimeout(() => window.location.assign('/dashboard'), 700);
    } catch {
      setFailure('We couldn’t start the simulated context. Check the values and try again.');
    } finally {
      setPending(null);
    }
  }
  async function reset() {
    if (!active) return;
    setPending('reset');
    setStatus(null);
    setFailure(null);
    try {
      const response = await fetch('/api/dev/session', { method: 'DELETE' });
      if (!response.ok) throw new Error('reset failed');
      setActive(null);
      setStatus('Simulated context reset.');
      document.getElementById('adapter-form-intro')?.focus();
    } catch {
      setFailure('We couldn’t reset the simulated context. Try again.');
    } finally {
      setPending(null);
    }
  }
  const disabled = pending !== null;
  return (
    <Container component="main" maxWidth="sm" sx={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', py: { xs: 2, sm: 5 } }}>
      <Box sx={{ width: '100%', maxWidth: 560 }}>
        <Panel sx={{ p: { xs: 3, sm: 4 } }}>
          <Stack spacing={3}>
            <Stack spacing={1}><Typography variant="overline" color="warning.main">LOCAL DEVELOPMENT TOOL</Typography><Typography variant="h1">Development Session Adapter</Typography></Stack>
            <NoticeBanner severity="warning">
              <strong>Simulated development context</strong><br />
              This tool sends Development-only debug headers to your local backend. It is not a customer sign-in, published demo, or support-assisted-access feature.
            </NoticeBanner>
            {active ? (
              <Box component="section" aria-labelledby="active-context-title" sx={{ bgcolor: 'background.surface2', border: '1px solid', borderColor: 'divider', borderRadius: 2.5, p: 2, overflowWrap: 'anywhere' }}>
                <Typography id="active-context-title" fontWeight={700}>Active simulated context</Typography>
                <Box component="dl" sx={{ display: 'grid', gridTemplateColumns: 'auto minmax(0, 1fr)', gap: 1, m: 0, mt: 1.5 }}>
                  <Typography component="dt" color="text.secondary">User ID</Typography><Typography component="dd" sx={{ m: 0 }}>{active.userId}</Typography><Typography component="dt" color="text.secondary">Tenant ID</Typography><Typography component="dd" sx={{ m: 0 }}>{active.tenantId}</Typography><Typography component="dt" color="text.secondary">Platform role</Typography><Typography component="dd" sx={{ m: 0 }}>{active.platformRole}</Typography>
                </Box>
              </Box>
            ) : (
              <EmptyState title="No simulated context is active." description="Use the local values below to start one." />
            )}
            {status ? <NoticeBanner severity="success" role="status" ariaLive="polite">{status}</NoticeBanner> : null}
            {failure ? <NoticeBanner severity="error">{failure}</NoticeBanner> : null}
            {pending ? <LoadingState label={pending === 'start' ? 'Starting simulated context…' : 'Resetting simulated context…'} /> : null}
            <Stack component="form" spacing={2} onSubmit={start} noValidate aria-labelledby="adapter-form-intro">
              <Typography id="adapter-form-intro" tabIndex={-1}>Start or replace a local simulated context.</Typography>
              <Field inputRef={userRef} name="userId" label="User ID" value={userId} onChange={event => setUserId(event.target.value)} error={Boolean(errors.userId)} helperText={errors.userId} disabled={disabled} inputProps={{ maxLength: 128 }} />
              <Field select inputRef={tenantRef} name="tenantId" label="Tenant ID" value={tenantId} onChange={event => setTenantId(event.target.value)} error={Boolean(errors.tenantId)} helperText={errors.tenantId} disabled={disabled}>{tenantOptions.map(tenant => <MenuItem key={tenant.id} value={tenant.id}>{tenant.label}</MenuItem>)}</Field>
              <Field select inputRef={roleRef} name="platformRole" label="Platform role" value={platformRole} onChange={event => setPlatformRole(event.target.value as PlatformRole)} error={Boolean(errors.platformRole)} helperText={errors.platformRole} disabled={disabled}>{roles.map(role => <MenuItem key={role} value={role}>{role}</MenuItem>)}</Field>
              <Button type="submit" variant="contained" size="large" disabled={disabled} sx={{ minHeight: 52 }}>{pending === 'start' ? 'Starting simulated context…' : 'Start simulated context'}</Button>
              <Button type="button" variant="outlined" disabled={disabled || !active} onClick={reset} sx={{ minHeight: 44 }}>{pending === 'reset' ? 'Resetting simulated context…' : 'Reset simulated context'}</Button>
              {!active ? <Typography variant="caption" color="text.secondary">There is no simulated context to reset.</Typography> : null}
            </Stack>
          </Stack>
        </Panel>
      </Box>
    </Container>
  );
}
