import { AppShell, AssistedAccessProvider, type AssistedAccessPresentation } from '../../../components/app-shell';
import { Stack } from '@mui/material';
import { ErrorState } from '../../../components/ui/error-state';
import { AssistedAccessError, getAssistedAccessStatus } from '../../../lib/backend';
import { getSessionLookup } from '../../../lib/session';

export default async function AssistedAccessLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  const session = (await getSessionLookup()).session;
  let assisted: AssistedAccessPresentation = null;
  if (session?.mode === 'oidc' && session.assisted) {
    try { const status = await getAssistedAccessStatus(session); assisted = { kind: 'active', actorId: status.actor.userId, actorName: status.actor.accountDisplayName, actorRole: status.actor.platformRole, effectiveName: status.effective.accountDisplayName, tenantRole: status.effective.tenantRole, tenantName: status.tenantName, expiresAt: status.expiresAt }; }
    catch (error) { assisted = error instanceof AssistedAccessError && error.kind === 'transient' ? { kind: 'transient' } : { kind: 'terminal' }; }
  }
  return <AssistedAccessProvider value={assisted}>{assisted && assisted.kind !== 'active'
    ? <AppShell contextLabel="Assisted access" heading="Assisted access" subheading="The operator console is hidden until the session can be verified." workspaceNavigation><Stack sx={{ width: '100%', maxWidth: 760, mx: 'auto' }}><ErrorState message="The assisted session could not be verified safely. Try again or exit assisted access." actionLabel="Try again" actionHref="/support/assisted-access" /></Stack></AppShell>
    : children}</AssistedAccessProvider>;
}
