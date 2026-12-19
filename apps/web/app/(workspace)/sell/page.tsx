import { redirect } from 'next/navigation';
import { AnalyticsIdentity } from '../../../components/analytics-boundary';
import { SellCatalog } from '../../../components/sell-catalog';
import { ErrorState } from '../../../components/ui/error-state';
import { NoticeBanner } from '../../../components/ui/notice-banner';
import { isForbiddenCatalogFailure, loadCatalogPage } from '../../../lib/catalog';
import type { LoadCatalogResult } from '../../../lib/catalog-contracts';
import { getWorkspaceScope, isDemoModeEnabled } from '../../../lib/session';
import { getWorkspacePageSession, resolveWorkspace } from '../../../lib/workspace';
import { loadPosShop } from '../../../lib/pos-shop';
import { WorkspacePage } from '../_workspace-page';

interface SellPageProps {
  searchParams: Promise<{ auth?: string | string[] }>;
}

export default async function SellPage({ searchParams }: SellPageProps) {
  const lookup = await getWorkspacePageSession();
  if (!lookup.session) {
    if (lookup.stale) redirect('/auth/recover');

    const { auth } = await searchParams;
    redirect(auth === 'session_ended' || auth === 'signin_failed' ? `/?auth=${auth}` : '/');
  }
  const workspace = await resolveWorkspace(lookup.session);
  if (workspace.kind === 'reconcile') redirect('/api/workspace/reconcile?returnTo=/sell');
  const demoMode = isDemoModeEnabled();
  if (workspace.kind === 'unavailable') {
    const me = workspace.profile;
    const platformOnly = me.platformRole === 'Support' || me.platformRole === 'Admin';
    return (
      <>
        <AnalyticsIdentity userId={me.userId} platformRole={me.platformRole} />
        <WorkspacePage
          route="/sell"
          context={{ session: lookup.session, profile: me, contextLabel: 'No workspace available' }}
          heading={platformOnly ? 'Workspace unavailable' : 'No workspace yet'}
          subheading="This signed-in account is not connected to an active merchant workspace.">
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
        </WorkspacePage>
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
    <WorkspacePage
      route="/sell"
      context={workspace}
      heading="Sell"
      layout="sell">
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
    </WorkspacePage>
  );
}
