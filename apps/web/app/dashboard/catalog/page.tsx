import { redirect } from 'next/navigation';
import { AnalyticsIdentity } from '../../../components/analytics-boundary';
import { AppShell } from '../../../components/app-shell';
import { ErrorState } from '../../../components/ui/error-state';
import { NoticeBanner } from '../../../components/ui/notice-banner';
import { canManageCatalog, CatalogManagementError, loadManagedCatalog, loadTaxRates } from '../../../lib/catalog-management';
import { loadPosShop } from '../../../lib/pos-shop';
import { getSessionLookup, isDemoModeEnabled } from '../../../lib/session';
import { resolveWorkspace } from '../../../lib/workspace';
import { updateWorkspaceAction } from '../../workspace-actions';
import { CatalogManager } from './catalog-manager';

export default async function CatalogPage() {
  const lookup = await getSessionLookup();
  if (!lookup.session) redirect(lookup.stale ? '/auth/recover' : '/auth/login?returnTo=/dashboard/catalog');
  const workspace = await resolveWorkspace(lookup.session);
  if (workspace.kind === 'reconcile') redirect('/api/workspace/reconcile?returnTo=/dashboard/catalog');
  if (workspace.kind === 'unavailable') redirect('/dashboard');

  const { tenantId } = workspace.session;
  const authorized = canManageCatalog(workspace);
  let content: React.ReactNode = <ErrorState message="A shop owner or admin can manage the catalog." actionHref="/dashboard" actionLabel="Back to Sell"/>;
  let hasManagerLayout = false;
  if (authorized) {
    try {
      const shop = await loadPosShop(workspace.session);
      if (shop) {
        const [initial, initialRates] = await Promise.all([
          loadManagedCatalog(workspace, { type: 'Product', page: 1, search: '' }),
          loadTaxRates(workspace)
        ]);
        content = <CatalogManager key={tenantId} tenantId={tenantId} initial={initial} initialRates={initialRates} pricesIncludeTax={shop.pricesIncludeTax}/>;
        hasManagerLayout = true;
      } else {
        content = <NoticeBanner severity="info">A location and register must be set up before this shop can manage its catalog.</NoticeBanner>;
      }
    } catch (error) {
      const forbidden = error instanceof CatalogManagementError && [401, 403].includes(error.status);
      if (!forbidden) content = <ErrorState message="The catalog could not be loaded." actionHref="/dashboard/catalog" actionLabel="Retry"/>;
    }
  }

  return <AppShell accountName={workspace.profile.accountDisplayName} heading="Catalog" layout={hasManagerLayout ? 'catalog' : 'page'}
    platformRole={workspace.profile.platformRole} workspace={{ memberships: workspace.memberships, tenantId, tenantName: workspace.tenantName }}
    updateWorkspaceAction={updateWorkspaceAction} workspaceNavigation peopleNavigation={workspace.session.mode === 'oidc'}>
    <AnalyticsIdentity userId={workspace.profile.userId} tenantId={tenantId} platformRole={workspace.profile.platformRole}/>
    {isDemoModeEnabled() ? <NoticeBanner severity="warning">Published demo · sample data only</NoticeBanner> : null}
    {content}
  </AppShell>;
}
