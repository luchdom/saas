import Link from 'next/link';
import { redirect } from 'next/navigation';
import { AnalyticsIdentity } from '../../../components/analytics-boundary';
import { AppShell } from '../../../components/app-shell';
import { BusinessMark } from '../../../components/business-mark';
import { ThemeModeToggle } from '../../../components/theme-mode-toggle';
import { EmptyState } from '../../../components/ui/empty-state';
import { NoticeBanner } from '../../../components/ui/notice-banner';
import { SignOutButton } from '../../../components/sign-out-confirmation';
import type { PlatformRole, ProfileTenantMembership } from '../../../lib/contracts';
import { personInitials } from '../../../lib/identity-presentation';
import { getSessionLookup, isDemoModeEnabled } from '../../../lib/session';
import { resolveWorkspace } from '../../../lib/workspace';
import { updateWorkspaceAction } from '../../workspace-actions';
import styles from './profile.module.css';

function UnavailableRow({ label, description }: Readonly<{ label: string; description?: string }>) {
  return (
    <div className={styles.row}>
      <div className={styles.rowInfo}>
        <div className={styles.rowLabel}>{label}</div>
        <div className={styles.rowSub}>{description ?? 'Unavailable — not provided by this authorized profile.'}</div>
      </div>
      <span className={styles.unavailablePill}>Unavailable</span>
    </div>
  );
}

function AccountProfile({
  accountName,
  platformRole,
  memberships,
  currentTenantId,
  demoMode,
  platformOnly
}: Readonly<{
  accountName: string;
  platformRole: PlatformRole;
  memberships: ProfileTenantMembership[];
  currentTenantId?: string;
  demoMode: boolean;
  platformOnly: boolean;
}>) {
  return (
    <div className={styles.profile}>
      {demoMode ? <NoticeBanner severity="warning">Published demo · deterministic sample data only · changes may be reset</NoticeBanner> : null}
      {platformOnly ? <NoticeBanner severity="info">Platform access does not grant access to a merchant workspace.</NoticeBanner> : null}

      <section className={styles.hero} aria-labelledby="account-profile-title">
        <span className={styles.heroAvatar} aria-hidden="true">{personInitials(accountName)}</span>
        <div className={styles.heroInfo}>
          <div className={styles.heroName} id="account-profile-title">
            {accountName}
            <span className={styles.roleBadge}>{platformRole}</span>
          </div>
          <div className={styles.heroMeta}>
            <div className={styles.heroRow}>Platform role: {platformRole}</div>
            <div className={styles.heroRow}>{memberships.length} active workspace {memberships.length === 1 ? 'membership' : 'memberships'}</div>
          </div>
        </div>
        <SignOutButton className={styles.ghostButton} />
      </section>

      <div className={styles.grid}>
        <section className={styles.card} aria-labelledby="personal-details-title">
          <h2 id="personal-details-title">Personal details</h2>
          <div className={styles.cardSub}>Information available to this workspace</div>
          <div className={styles.row}>
            <div className={styles.rowInfo}>
              <div className={styles.rowLabel}>Name</div>
              <div className={styles.rowSub}>{accountName}</div>
            </div>
          </div>
          <UnavailableRow label="Email" />
          <UnavailableRow label="Phone" />
          <UnavailableRow label="Job title" />
        </section>

        <section className={styles.card} aria-labelledby="preferences-title">
          <h2 id="preferences-title">Preferences</h2>
          <div className={styles.cardSub}>Personalize the available interface</div>
          <div className={styles.row}>
            <div className={styles.rowInfo}>
              <div className={styles.rowLabel}>Appearance</div>
              <div className={styles.rowSub}>Light or dark interface</div>
            </div>
            <ThemeModeToggle variant="segmented" />
          </div>
          <UnavailableRow label="Default Sell view" />
          <UnavailableRow label="Email receipt by default" />
          <UnavailableRow label="Sound on completed sale" />
        </section>

        <section className={styles.card} aria-labelledby="memberships-title">
          <h2 id="memberships-title">Workspace memberships</h2>
          <div className={styles.cardSub}>Active memberships authorized for this account</div>
          {memberships.length ? memberships.map(membership => (
            <div className={styles.membershipRow} key={membership.tenantId}>
              <BusinessMark businessId={membership.tenantId} className={styles.membershipMark} name={membership.tenantName} />
              <div className={styles.membershipInfo}>
                <div className={styles.membershipName} title={membership.tenantName}>{membership.tenantName}</div>
                <div className={styles.membershipMeta}>
                  {membership.role} · {membership.tenantStatus} since {new Intl.DateTimeFormat('en', { dateStyle: 'medium' }).format(new Date(membership.createdAtUtc))}
                </div>
              </div>
              {membership.tenantId === currentTenantId ? <span className={styles.currentPill}>Current</span> : null}
            </div>
          )) : (
            <EmptyState title="No workspace memberships" description="This account is not connected to an active merchant workspace." />
          )}
        </section>

        <section className={styles.card} aria-labelledby="security-title">
          <h2 id="security-title">Security</h2>
          <div className={styles.cardSub}>Hosted Identity remains the authority</div>
          <UnavailableRow label="Password" />
          <UnavailableRow label="Two-factor authentication" />
          <UnavailableRow label="Active sessions" />
          <SignOutButton className={styles.dangerButton} />
        </section>
      </div>
    </div>
  );
}

export default async function ProfilePage() {
  const lookup = await getSessionLookup();
  if (!lookup.session) redirect('/dashboard');
  const workspace = await resolveWorkspace(lookup.session);
  if (workspace.kind === 'reconcile') redirect('/api/workspace/reconcile?returnTo=/dashboard/profile');
  const demoMode = isDemoModeEnabled();

  if (workspace.kind === 'unavailable') {
    const platformRole = workspace.profile.platformRole;
    const platformOnly = platformRole === 'Support' || platformRole === 'Admin';
    return (
      <>
        <AnalyticsIdentity userId={workspace.profile.userId} platformRole={platformRole} />
        <AppShell
          accountName={workspace.profile.accountDisplayName}
          contextLabel="No workspace available"
          heading="Account"
          subheading="Your authorized profile, preferences, and workspace memberships."
          platformRole={platformRole}>
          <AccountProfile
            accountName={workspace.profile.accountDisplayName}
            demoMode={demoMode}
            memberships={[]}
            platformOnly={platformOnly}
            platformRole={platformRole}
          />
        </AppShell>
      </>
    );
  }

  return (
    <AppShell
      accountName={workspace.profile.accountDisplayName}
      heading="Account"
      subheading="Your authorized profile, preferences, and workspace memberships."
      platformRole={workspace.profile.platformRole}
      workspace={{ memberships: workspace.memberships, tenantId: workspace.session.tenantId, tenantName: workspace.tenantName }}
      updateWorkspaceAction={updateWorkspaceAction}
      workspaceNavigation peopleNavigation={workspace.session.mode === 'oidc'}>
      <AnalyticsIdentity userId={workspace.profile.userId} tenantId={workspace.session.tenantId} platformRole={workspace.profile.platformRole} />
      <AccountProfile
        accountName={workspace.profile.accountDisplayName}
        currentTenantId={workspace.session.tenantId}
        demoMode={demoMode}
        memberships={workspace.memberships}
        platformOnly={false}
        platformRole={workspace.profile.platformRole}
      />
    </AppShell>
  );
}
