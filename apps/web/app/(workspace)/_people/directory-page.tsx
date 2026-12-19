import { redirect } from 'next/navigation';
import { AnalyticsIdentity } from '../../../components/analytics-boundary';
import { ErrorState } from '../../../components/ui/error-state';
import { peopleRoutes, type PersonKind } from '../../../lib/people-contracts';
import { canManageStaff, loadPeopleDirectory, peopleFailure, peopleRole } from '../../../lib/people-directory';
import { getWorkspaceScope } from '../../../lib/session';
import { getWorkspacePageSession, resolveWorkspace } from '../../../lib/workspace';
import { WorkspacePage } from '../_workspace-page';
import { PeopleDirectory } from './people-directory';

export async function PeopleDirectoryPage({ kind }: Readonly<{ kind: PersonKind }>) {
  const route = peopleRoutes[kind];
  const lookup = await getWorkspacePageSession();
  if (!lookup.session) redirect(lookup.stale ? '/auth/recover' : `/auth/login?returnTo=${route}`);
  if (lookup.session.mode !== 'oidc') redirect('/sell');

  const workspace = await resolveWorkspace(lookup.session);
  if (workspace.kind === 'reconcile') redirect(`/api/workspace/reconcile?returnTo=${route}`);
  if (workspace.kind === 'unavailable') redirect('/sell');

  const role = peopleRole(workspace);
  const canArchive = canManageStaff(workspace);
  const tenantId = workspace.session.tenantId;
  const title = kind === 'client' ? 'Clients' : 'Staff';
  const denied = <ErrorState message={kind === 'staff' ? 'Only a shop owner or admin can manage staff profiles.' : 'An active shop membership is required to open Clients.'}
    actionLabel="Back to Sell" actionHref="/sell"/>;
  let content: React.ReactNode = denied;
  let loaded = false;

  if (role && (kind === 'client' || canArchive)) {
    try {
      const [initial, scope] = await Promise.all([
        loadPeopleDirectory(workspace, kind, { page: 1, search: '' }),
        getWorkspaceScope(workspace.session, workspace.profile.userId)
      ]);
      content = <PeopleDirectory key={scope} kind={kind} context={{ tenantId, scope }} initial={initial} canArchive={canArchive}/>;
      loaded = true;
    } catch (error) {
      if (peopleFailure(error).outcome !== 'forbidden') content = <ErrorState
        message="The directory could not be loaded." actionLabel="Retry" actionHref={route}/>;
    }
  }

  return <WorkspacePage route={route} context={workspace} heading={title} layout={loaded ? 'directory' : 'page'}>
    <AnalyticsIdentity userId={workspace.profile.userId} tenantId={tenantId} platformRole={workspace.profile.platformRole}/>
    {content}
  </WorkspacePage>;
}
