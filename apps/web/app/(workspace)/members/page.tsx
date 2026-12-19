import { redirect } from 'next/navigation';
import { AnalyticsIdentity } from '../../../components/analytics-boundary';
import { ErrorState } from '../../../components/ui/error-state';
import {
  isForbiddenMemberFailure,
  loadMemberAdministrationPage,
  resolveMemberAdministration,
  type MemberAdministrationAccess
} from '../../../lib/member-administration';
import { getWorkspacePageSession } from '../../../lib/workspace';
import { WorkspacePage } from '../_workspace-page';
import { MemberAdministrationClient } from './member-administration-client';

function MembersWorkspacePage({
  access,
  children
}: Readonly<{
  access: Omit<MemberAdministrationAccess, 'role'>;
  children: React.ReactNode;
}>) {
  return (
    <WorkspacePage
      route="/members"
      context={access}
      heading="Membros"
      subheading="Gerencie quem pode acessar este negócio.">
      {children}
    </WorkspacePage>
  );
}

export default async function MembersPage() {
  const resolution = await resolveMemberAdministration();
  if (resolution.kind === 'missing') redirect('/sell');
  if (resolution.kind === 'reconcile') {
    redirect('/api/workspace/reconcile?returnTo=/members');
  }

  if (resolution.kind === 'assisted') {
    return (
      <WorkspacePage
        route="/members"
        heading="Acesso indisponível"
        subheading="A administração de membros fica bloqueada durante o acesso assistido.">
        <ErrorState
          message="Encerre o acesso assistido para administrar os membros deste negócio."
          actionLabel="Voltar ao painel"
          actionHref="/sell"
        />
      </WorkspacePage>
    );
  }

  if (resolution.kind === 'unavailable') {
    const { session } = await getWorkspacePageSession();
    if (!session) redirect('/sell');
    return (
      <>
        <AnalyticsIdentity
          userId={resolution.profile.userId}
          platformRole={resolution.profile.platformRole}
        />
        <WorkspacePage
          route="/members"
          context={{ session, profile: resolution.profile, contextLabel: 'Negócio indisponível' }}
          heading="Acesso indisponível"
          subheading="Esta área não está disponível para a conta atual.">
          <ErrorState
            message="Não foi possível confirmar acesso à administração de membros."
            actionLabel="Voltar ao painel"
            actionHref="/sell"
          />
        </WorkspacePage>
      </>
    );
  }

  if (resolution.kind === 'denied') {
    return (
      <MembersWorkspacePage access={resolution.access}>
        <ErrorState
          message="A administração de membros não está disponível para sua função neste negócio."
          actionLabel="Voltar ao painel"
          actionHref="/sell"
        />
      </MembersWorkspacePage>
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
        <MembersWorkspacePage access={resolution.access}>
          <ErrorState
            message="Não foi possível confirmar acesso à administração de membros."
            actionLabel="Voltar ao painel"
            actionHref="/sell"
          />
        </MembersWorkspacePage>
      );
    }
    initialLoadFailed = true;
  }

  return (
    <MembersWorkspacePage access={resolution.access}>
      <AnalyticsIdentity
        userId={resolution.access.profile.userId}
        tenantId={resolution.access.session.tenantId}
        platformRole={resolution.access.profile.platformRole}
      />
      <MemberAdministrationClient
        initialLoadFailed={initialLoadFailed}
        initialPage={initialPage}
        viewerRole={resolution.access.role}
      />
    </MembersWorkspacePage>
  );
}
