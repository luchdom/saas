'use client';

import type { ReactNode } from 'react';
import type { ProfileTenantMembership } from '../lib/contracts';
import { BusinessMark } from './business-mark';
import { useTenantSwitch } from './tenant-switcher';
import { ThemeModeToggle } from './theme-mode-toggle';
import { SegmentedControl } from './ui/segmented-control';
import { useCatalogView } from './use-catalog-view';
import styles from './profile-settings.module.css';

export function ProfileCard({ title, description, children }: Readonly<{
  title: string; description?: string; children: ReactNode;
}>) {
  return (
    <section className={styles.card} aria-label={title}>
      <h2>{title}</h2>
      {description ? <p className={styles.description}>{description}</p> : null}
      {children}
    </section>
  );
}

export function ProfileRow({ label, detail, children }: Readonly<{
  label: string; detail?: string; children?: ReactNode;
}>) {
  return (
    <div className={styles.row}>
      <div className={styles.rowText}>
        <div className={styles.label}>{label}</div>
        {detail ? <div className={styles.detail}>{detail}</div> : null}
      </div>
      {children}
    </div>
  );
}

export function ProfilePreferences() {
  const [view, selectView] = useCatalogView();
  return (
    <ProfileCard title="Preferences" description="Personalize how the register looks and behaves">
      <ProfileRow label="Theme" detail="Light or dark interface">
        <ThemeModeToggle variant="segmented" />
      </ProfileRow>
      <ProfileRow label="Default catalog view" detail="Card or list layout for Sell">
        <SegmentedControl
          label="Default catalog view"
          value={view}
          options={[{ value: 'grid', label: 'Card' }, { value: 'list', label: 'List' }]}
          onChange={selectView}
        />
      </ProfileRow>
    </ProfileCard>
  );
}

export function ProfileBusinesses({ memberships, currentTenantId, onSwitch }: Readonly<{
  memberships: Array<Pick<ProfileTenantMembership, 'tenantId' | 'tenantName' | 'role'>>;
  currentTenantId?: string;
  onSwitch?: (tenantId: string) => void;
}>) {
  const switcher = useTenantSwitch();
  return (
    <ProfileCard title="Businesses" description="Businesses you can access">
      {memberships.length === 0 ? <p className={styles.detail}>This account has no active business memberships.</p> : null}
      {memberships.map(({ tenantId, tenantName, role }) => (
        <div className={styles.row} key={tenantId}>
          <BusinessMark businessId={tenantId} className={styles.businessMark} name={tenantName} />
          <div className={styles.rowText}>
            <div className={styles.label}>{tenantName}</div>
            <div className={styles.detail}>{role}</div>
          </div>
          {tenantId === currentTenantId ? <span className={styles.active}>Active</span> : null}
          {tenantId !== currentTenantId && (onSwitch || switcher) ? (
            <button
              className={styles.switchButton}
              type={onSwitch ? 'button' : 'submit'}
              form={switcher?.formId}
              name="tenantId"
              value={tenantId}
              disabled={switcher?.switching}
              aria-label={`Switch to ${tenantName}`}
              onClick={onSwitch ? () => onSwitch(tenantId) : undefined}>
              Switch
            </button>
          ) : null}
        </div>
      ))}
    </ProfileCard>
  );
}
