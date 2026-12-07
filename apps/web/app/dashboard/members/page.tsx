import { redirect } from 'next/navigation';
import { AnalyticsIdentity } from '../../../components/analytics-boundary';
import { AppShell } from '../../../components/app-shell';
import { ErrorState } from '../../../components/ui/error-state';
import { NoticeBanner } from '../../../components/ui/notice-banner';
import {
  isForbiddenMemberFailure,
  loadMemberAdministrationPage,
  resolveMemberAdministration,
  type MemberAdministrationAccess
} from '../../../lib/member-administration';
import { isDemoModeEnabled } from '../../../lib/session';
import { updateWorkspaceAction } from '../../workspace-actions';
import { MemberAdministrationClient } from './member-administration-client';

function WorkspaceShell({
  access,
  children
}: Readonly<{
  access: Omit<MemberAdministrationAccess, 'role'>;
  children: React.ReactNode;
}>) {
  return (
    <AppShell
      accountName={access.profile.accountDisplayName}
      heading="Membros"
      subheading="Gerencie quem pode acessar este negócio."
      platformRole={access.profile.platformRole}
      workspace={{
        memberships: access.memberships,
        tenantId: access.session.tenantId,
        tenantName: access.tenantName
      }}
      updateWorkspaceAction={updateWorkspaceAction}
      workspaceNavigation peopleNavigation={access.session.mode === 'oidc'}>
      {children}
    </AppShell>
  );
}

export default async function MembersPage() {
  const resolution = await resolveMemberAdministration();
  if (resolution.kind === 'missing') redirect('/dashboard');
  if (resolution.kind === 'reconcile') {
    redirect('/api/workspace/reconcile?returnTo=/dashboard/members');
  }

  if (resolution.kind === 'assisted') {
    return (
      <AppShell
        contextLabel="Acesso assistido"
        heading="Acesso indisponível"
        subheading="A administração de membros fica bloqueada durante o acesso assistido."
        workspaceNavigation>
        <ErrorState
          message="Encerre o acesso assistido para administrar os membros deste negócio."
          actionLabel="Voltar ao painel"
          actionHref="/dashboard"
        />
      </AppShell>
    );
  }

  if (resolution.kind === 'unavailable') {
    return (
      <>
        <AnalyticsIdentity
          userId={resolution.profile.userId}
          platformRole={resolution.profile.platformRole}
        />
        <AppShell
          accountName={resolution.profile.accountDisplayName}
          contextLabel="Negócio indisponível"
          heading="Acesso indisponível"
          subheading="Esta área não está disponível para a conta atual."
          platformRole={resolution.profile.platformRole}>
          <ErrorState
            message="Não foi possível confirmar acesso à administração de membros."
            actionLabel="Voltar ao painel"
            actionHref="/dashboard"
          />
        </AppShell>
      </>
    );
  }

  if (resolution.kind === 'denied') {
    return (
      <WorkspaceShell access={resolution.access}>
        <ErrorState
          message="A administração de membros não está disponível para sua função neste negócio."
          actionLabel="Voltar ao painel"
          actionHref="/dashboard"
        />
      </WorkspaceShell>
    );
  }

  let initialPage = null;
  let initialLoadFailed = false;
  try {
    initialPage = await loadMemberAdministrationPage(resolution.access, {
      page: 1,
      search: '',
      status: 'Active'
    });
  } catch (error) {
    if (isForbiddenMemberFailure(error)) {
      return (
        <WorkspaceShell access={resolution.access}>
          <ErrorState
            message="Não foi possível confirmar acesso à administração de membros."
            actionLabel="Voltar ao painel"
            actionHref="/dashboard"
          />
        </WorkspaceShell>
      );
    }
    initialLoadFailed = true;
  }

  return (
    <WorkspaceShell access={resolution.access}>
      <AnalyticsIdentity
        userId={resolution.access.profile.userId}
        tenantId={resolution.access.session.tenantId}
        platformRole={resolution.access.profile.platformRole}
      />
      {isDemoModeEnabled() ? (
        <NoticeBanner severity="warning">
          Demonstração publicada · dados sintéticos · as alterações podem ser redefinidas
        </NoticeBanner>
      ) : null}
      <MemberAdministrationClient
        initialLoadFailed={initialLoadFailed}
        initialPage={initialPage}
        viewerRole={resolution.access.role}
      />
    </WorkspaceShell>
  );
}
