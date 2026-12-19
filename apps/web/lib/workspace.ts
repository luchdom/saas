import { cache } from 'react';
import { AssistedAccessError, getAssistedAccessStatus, getCurrentTenant, getMe, type ServerCurrentUserProfile } from './backend';
import { activeMembershipById, activeMemberships, type CurrentUserProfile, type ProfileTenantMembership } from './contracts';
import { getSessionLookup, withTenant, type WebSession } from './session';
import { redirect } from 'next/navigation';

export type WorkspaceResolution =
  | { kind: 'unavailable'; profile: CurrentUserProfile }
  | { kind: 'reconcile' }
  | { kind: 'ready'; profile: CurrentUserProfile; memberships: ProfileTenantMembership[]; session: WebSession & { tenantId: string }; tenantName: string };

// Share the verified context between a layout and its page in the same server render.
export const getWorkspacePageSession = cache(getSessionLookup);

export const resolveWorkspace = cache(async (session: WebSession): Promise<WorkspaceResolution> => {
  let assisted: Awaited<ReturnType<typeof getAssistedAccessStatus>> | null = null;
  if (session.mode === 'oidc' && session.assisted) {
    try { assisted = await getAssistedAccessStatus(session); } catch (error) { if (error instanceof AssistedAccessError && error.kind === 'transient') throw error; redirect('/auth/assisted-recover'); }
  }
  let profile: ServerCurrentUserProfile;
  try { profile = await getMe(session); } catch (error) {
    if (session.mode === 'oidc' && session.assisted && !(error instanceof AssistedAccessError && error.kind === 'transient')) redirect('/auth/assisted-recover');
    throw error;
  }
  if (assisted && (!profile.assisted || profile.assisted.sessionId !== assisted.sessionId || profile.assisted.actorUserId !== assisted.actor.userId || profile.assisted.effectiveUserId !== assisted.effective.userId || profile.assisted.assistedTenantId !== assisted.tenantId)) redirect('/auth/assisted-recover');
  const memberships = assisted
    ? activeMembershipById(profile.memberships, assisted.tenantId) ? [activeMembershipById(profile.memberships, assisted.tenantId)!] : []
    : activeMemberships(profile.memberships);
  if (!memberships.length) return { kind: 'unavailable', profile };
  const selected = assisted ? memberships[0] : activeMembershipById(memberships, session.tenantId);
  if (!selected) return { kind: 'reconcile' };
  const tenantSession = withTenant(session, selected.tenantId) as WebSession & { tenantId: string };
  const current = await getCurrentTenant(tenantSession);
  return { kind: 'ready', profile, memberships, session: tenantSession, tenantName: current.tenantName };
});
