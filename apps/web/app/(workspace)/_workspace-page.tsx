import type { WorkspaceContentProps } from '../../components/workspace-content';
import { WorkspacePageContent, type WorkspacePresentation, type WorkspaceRoute } from '../../components/workspace-shell';
import type { CurrentUserProfile } from '../../lib/contracts';
import { getSessionWorkspaceScope, type WebSession } from '../../lib/session';
import { getWorkspacePageSession, type WorkspaceResolution } from '../../lib/workspace';

type WorkspacePageContext =
  | Omit<Extract<WorkspaceResolution, { kind: 'ready' }>, 'kind'>
  | { session: WebSession; profile: CurrentUserProfile; contextLabel: string };

export async function getWorkspacePresentation(context: WorkspacePageContext): Promise<WorkspacePresentation> {
  const { profile, session } = context;
  const scope = await getSessionWorkspaceScope(session);
  const account = { accountName: profile.accountDisplayName, platformRole: profile.platformRole };

  if ('contextLabel' in context) {
    return { scope, chrome: { ...account, contextLabel: context.contextLabel } };
  }

  return {
    scope,
    chrome: {
      ...account,
      workspace: { memberships: context.memberships, tenantId: context.session.tenantId, tenantName: context.tenantName },
      workspaceNavigation: true,
      peopleNavigation: session.mode === 'oidc'
    }
  };
}

export async function WorkspacePage({ context, ...content }: WorkspaceContentProps & {
  route: WorkspaceRoute;
  context?: WorkspacePageContext;
}) {
  const presentation = context ? await getWorkspacePresentation(context) : undefined;
  const scope = presentation?.scope ?? await getSessionWorkspaceScope((await getWorkspacePageSession()).session);
  return <WorkspacePageContent {...content} scope={scope} chrome={presentation?.chrome} />;
}
