import { redirect } from 'next/navigation';
import { AnalyticsIdentity } from '../../../components/analytics-boundary';
import { ProfileBusinesses, ProfileCard, ProfilePreferences, ProfileRow } from '../../../components/profile-settings';
import { NoticeBanner } from '../../../components/ui/notice-banner';
import { SignOutButton } from '../../../components/sign-out-confirmation';
import type { PlatformRole, ProfileTenantMembership } from '../../../lib/contracts';
import { personInitials } from '../../../lib/identity-presentation';
import { getWorkspacePageSession, resolveWorkspace } from '../../../lib/workspace';
import { WorkspacePage } from '../_workspace-page';
import styles from './profile.module.css';

function AccountProfile({
  accountName,
  platformRole,
  memberships,
  currentTenantId,
  platformOnly
}: Readonly<{
  accountName: string;
  platformRole: PlatformRole;
  memberships: ProfileTenantMembership[];
  currentTenantId?: string;
  platformOnly: boolean;
}>) {
  return (
    <div className={styles.profile}>
      {platformOnly ? <NoticeBanner severity="info">Platform access does not grant access to a merchant workspace.</NoticeBanner> : null}

      <section className={styles.hero} aria-labelledby="account-profile-title">
        <span className={styles.heroAvatar} aria-hidden="true">{personInitials(accountName)}</span>
        <div className={styles.heroInfo}>
          <div className={styles.heroName} id="account-profile-title">
            {accountName}
            <span className={styles.roleBadge}>{platformRole}</span>
          </div>
          <div className={styles.heroMeta}>
            <div className={styles.heroRow}>{memberships.length} {memberships.length === 1 ? 'business' : 'businesses'}</div>
          </div>
        </div>
        <SignOutButton className={styles.ghostButton} />
      </section>

      <div className={styles.grid}>
        <ProfileCard title="Personal details">
          <ProfileRow label="Full name" detail={accountName} />
        </ProfileCard>
        <ProfilePreferences />
        <ProfileBusinesses memberships={memberships} currentTenantId={currentTenantId} />
        <ProfileCard title="Security" description="Manage how you sign in">
          <SignOutButton className={styles.dangerButton} />
        </ProfileCard>
      </div>
    </div>
  );
}

export default async function ProfilePage() {
  const lookup = await getWorkspacePageSession();
  if (!lookup.session) redirect('/sell');
  const workspace = await resolveWorkspace(lookup.session);
  if (workspace.kind === 'reconcile') redirect('/api/workspace/reconcile?returnTo=/profile');
  if (workspace.kind === 'unavailable') {
    const platformRole = workspace.profile.platformRole;
    const platformOnly = platformRole === 'Support' || platformRole === 'Admin';
    return (
      <>
        <AnalyticsIdentity userId={workspace.profile.userId} platformRole={platformRole} />
        <WorkspacePage
          route="/profile"
          context={{ session: lookup.session, profile: workspace.profile, contextLabel: 'No workspace available' }}
          heading="Profile"
          subheading="Your account, preferences and businesses">
          <AccountProfile
            accountName={workspace.profile.accountDisplayName}
            memberships={[]}
            platformOnly={platformOnly}
            platformRole={platformRole}
          />
        </WorkspacePage>
      </>
    );
  }

  return (
    <WorkspacePage
      route="/profile"
      context={workspace}
      heading="Profile"
      subheading="Your account, preferences and businesses">
      <AnalyticsIdentity userId={workspace.profile.userId} tenantId={workspace.session.tenantId} platformRole={workspace.profile.platformRole} />
      <AccountProfile
        accountName={workspace.profile.accountDisplayName}
        currentTenantId={workspace.session.tenantId}
        memberships={workspace.memberships}
        platformOnly={false}
        platformRole={workspace.profile.platformRole}
      />
    </WorkspacePage>
  );
}
