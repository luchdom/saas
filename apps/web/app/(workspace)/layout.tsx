import { unstable_rethrow } from 'next/navigation';
import { AppShell, AssistedAccessProvider, AssistedAccessUnavailable, type AssistedAccessPresentation } from '../../components/app-shell';
import { WorkspaceShell } from '../../components/workspace-shell';
import { AssistedAccessError, getAssistedAccessStatus } from '../../lib/backend';
import { getWorkspacePageSession, resolveWorkspace } from '../../lib/workspace';
import { getWorkspacePresentation } from './_workspace-page';

export default async function WorkspaceLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  const { session } = await getWorkspacePageSession();
  let assisted: AssistedAccessPresentation = null;
  if (session?.mode === 'oidc' && session.assisted) {
    try { const status = await getAssistedAccessStatus(session); assisted = { kind: 'active', actorId: status.actor.userId, actorName: status.actor.accountDisplayName, actorRole: status.actor.platformRole, effectiveName: status.effective.accountDisplayName, tenantRole: status.effective.tenantRole, tenantName: status.tenantName, expiresAt: status.expiresAt }; }
    catch (error) { assisted = error instanceof AssistedAccessError && error.kind === 'transient' ? { kind: 'transient' } : { kind: 'terminal' }; }
  }
  if (assisted && assisted.kind !== 'active') {
    return (
      <AssistedAccessProvider value={assisted}>
        <AppShell contextLabel="Assisted access" heading="Assisted access" subheading="The protected workspace is hidden until the session can be verified." workspaceNavigation>
          <AssistedAccessUnavailable />
        </AppShell>
      </AssistedAccessProvider>
    );
  }

  const workspace = session ? await resolveWorkspace(session).catch(error => {
    // Page-level errors belong to the content boundary below this layout.
    unstable_rethrow(error);
    return null;
  }) : null;
  const presentation = workspace?.kind === 'ready'
    ? await getWorkspacePresentation(workspace)
    : workspace?.kind === 'unavailable' && session
      ? await getWorkspacePresentation({ session, profile: workspace.profile, contextLabel: 'No workspace available' })
      : null;

  return (
    <AssistedAccessProvider value={assisted}>
      {presentation ? <WorkspaceShell initial={presentation}>{children}</WorkspaceShell> : children}
    </AssistedAccessProvider>
  );
}
