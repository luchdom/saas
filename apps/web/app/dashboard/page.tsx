import { redirect } from 'next/navigation';
import { AnalyticsIdentity } from '../../components/analytics-boundary';
import { AppShell } from '../../components/app-shell';
import { SellCatalog } from '../../components/sell-catalog';
import { ErrorState } from '../../components/ui/error-state';
import { NoticeBanner } from '../../components/ui/notice-banner';
import { UnauthenticatedGateway, type GatewayRecovery } from '../../components/unauthenticated-gateway';
import { isForbiddenCatalogFailure, loadCatalogPage } from '../../lib/catalog';
import type { LoadCatalogResult } from '../../lib/catalog-contracts';
import { getAuthConfig, getSessionLookup, getWorkspaceScope, isDemoModeEnabled } from '../../lib/session';
import { resolveWorkspace } from '../../lib/workspace';
import { loadPosShop } from '../../lib/pos-shop';
import { updateWorkspaceAction } from '../workspace-actions';

interface DashboardPageProps {
  searchParams: Promise<{ auth?: string | string[] }>;
}

export default async function DashboardPage({ searchParams }: DashboardPageProps) {
  const lookup = await getSessionLookup();
  if (!lookup.session) {
    if (lookup.stale) redirect('/auth/recover');

    const requestedRecovery = (await searchParams).auth;
    const recovery: GatewayRecovery = requestedRecovery === 'session_ended'
      ? 'session-ended'
      : requestedRecovery === 'signin_failed'
        ? 'signin-failed'
        : null;
    const helpUrl = new URL('/Account/ForgotPassword', getAuthConfig().issuer).toString();
    return <UnauthenticatedGateway recovery={recovery} helpUrl={helpUrl} demoMode={isDemoModeEnabled()} />;
  }
  const workspace = await resolveWorkspace(lookup.session);
  if (workspace.kind === 'reconcile') redirect('/api/workspace/reconcile?returnTo=/dashboard');
  const demoMode = isDemoModeEnabled();
  if (workspace.kind === 'unavailable') {
    const me = workspace.profile;
    const platformOnly = me.platformRole === 'Support' || me.platformRole === 'Admin';
    return (
      <>
        <AnalyticsIdentity userId={me.userId} platformRole={me.platformRole} />
        <AppShell
          accountName={me.accountDisplayName}
          contextLabel="No workspace available"
          heading={platformOnly ? 'Workspace unavailable' : 'No workspace yet'}
          subheading="This signed-in account is not connected to an active merchant workspace."
          platformRole={me.platformRole}>
          {demoMode ? <NoticeBanner severity="warning">Published demo · deterministic sample data only · changes may be reset</NoticeBanner> : null}
          {platformOnly ? (
            <ErrorState
              message="Platform access does not grant access to a merchant workspace. Ask for an authorized tenant membership."
              actionLabel="Sign out"
              actionHref="/auth/logout"
            />
          ) : (
            <NoticeBanner severity="info">
              Ask a workspace administrator to add this account, then sign in again.
            </NoticeBanner>
          )}
        </AppShell>
      </>
    );
  }

  const shopRequest = loadPosShop(workspace.session).catch(() => null);
  let initialCatalog: LoadCatalogResult;
  try {
    initialCatalog = {
      outcome: 'accepted',
      data: await loadCatalogPage(workspace.session, { type: 'Product', search: '', page: 1, pageSize: 24 })
    };
  } catch (error) {
    initialCatalog = { outcome: isForbiddenCatalogFailure(error) ? 'forbidden' : 'retry' };
  }

  const scope = await getWorkspaceScope(workspace.session, workspace.profile.userId);
  const peopleEnabled = workspace.session.mode === 'oidc' && !workspace.session.assisted && workspace.profile.platformRole === 'User';
  const shop = await shopRequest;
  return (
    <AppShell
      accountName={workspace.profile.accountDisplayName}
      heading="Sell"
      layout="sell"
      platformRole={workspace.profile.platformRole}
      workspace={{ memberships: workspace.memberships, tenantId: workspace.session.tenantId, tenantName: workspace.tenantName }}
      updateWorkspaceAction={updateWorkspaceAction}
      peopleNavigation={peopleEnabled}
      workspaceNavigation>
      <AnalyticsIdentity userId={workspace.profile.userId} tenantId={workspace.session.tenantId} platformRole={workspace.profile.platformRole} />
      {workspace.session.mode === 'development' ? <NoticeBanner severity="warning">Simulated development context is active.</NoticeBanner> : null}
      <SellCatalog
        key={`${scope}:${shop?.registerId ?? 'unconfigured'}`}
        initialResult={initialCatalog}
        tenantId={workspace.session.tenantId}
        workspaceScope={scope}
        peopleEnabled={peopleEnabled}
        tenantName={workspace.tenantName}
        shop={shop}
        accountName={workspace.profile.accountDisplayName}
        demoMode={demoMode}
      />
    </AppShell>
  );
}
