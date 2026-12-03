'use client';

import { useActionState, useEffect, useId, useState } from 'react';
import { Alert, Menu, MenuItem } from '@mui/material';
import type { WorkspaceActionState } from '../app/workspace-actions';
import type { ProfileTenantMembership } from '../lib/contracts';
import { BusinessMark } from './business-mark';
import { CheckIcon, ChevronDownIcon } from './pos-icons';
import styles from './app-shell.module.css';

interface TenantSwitcherProps {
  memberships: ProfileTenantMembership[];
  tenantId: string;
  tenantName: string;
  action: (state: WorkspaceActionState, formData: FormData) => Promise<WorkspaceActionState>;
  children: (state: { control: React.ReactNode; feedback: React.ReactNode; maskContent: boolean }) => React.ReactNode;
}

export function TenantSwitcher({ memberships, tenantId, tenantName, action, children }: TenantSwitcherProps) {
  const [state, formAction, pending] = useActionState(action, { outcome: 'idle', sequence: 0 } satisfies WorkspaceActionState);
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const [dismissed, setDismissed] = useState(-1);
  const [stalled, setStalled] = useState(false);
  const formId = useId();
  const currentMembership = memberships.find(membership => membership.tenantId === tenantId);
  const currentRole = currentMembership?.role ?? 'Active business';
  const committed = state.outcome === 'accepted' && state.tenantId === tenantId;
  const switching = pending || state.outcome === 'reconcile' || (state.outcome === 'accepted' && !committed);

  useEffect(() => {
    setStalled(false);
    if (state.outcome !== 'accepted' || committed) return;
    const timer = window.setTimeout(() => setStalled(true), 5000);
    return () => window.clearTimeout(timer);
  }, [committed, state.outcome, state.sequence]);

  useEffect(() => {
    if (!committed) return;
    const timer = window.setTimeout(() => setDismissed(state.sequence), 6000);
    return () => window.clearTimeout(timer);
  }, [committed, state.sequence]);

  const tenantIdentity = (
    <>
      <BusinessMark businessId={tenantId} className={styles.tenantMark} name={tenantName} />
      <span className={styles.tenantText}>
        <span className={styles.tenantName} data-tenant-name title={tenantName}>{tenantName}</span>
        <span className={styles.tenantRole} data-shell-contrast="text3">{currentRole}</span>
      </span>
    </>
  );

  const control = memberships.length === 1 ? (
    <div className={styles.tenantStatic} aria-label={`Current business: ${tenantName}. ${currentRole}.`}>
      {tenantIdentity}
    </div>
  ) : (
    <>
      <form action={formAction} id={formId} />
      <button
        className={styles.tenantButton}
        type="button"
        aria-label={`Current business: ${tenantName}. Change business`}
        aria-haspopup="menu"
        aria-expanded={Boolean(anchor)}
        aria-controls={anchor ? 'tenant-menu' : undefined}
        aria-busy={switching || undefined}
        disabled={switching}
        onClick={event => setAnchor(event.currentTarget)}
        onKeyDown={event => {
          if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault();
            setAnchor(event.currentTarget);
          }
        }}>
        {tenantIdentity}
        <ChevronDownIcon className={styles.chevron} aria-hidden="true" />
      </button>
      <Menu
        id="tenant-menu"
        anchorEl={anchor}
        anchorOrigin={{ horizontal: 'left', vertical: 'bottom' }}
        transformOrigin={{ horizontal: 'left', vertical: 'top' }}
        open={Boolean(anchor)}
        onClose={() => setAnchor(null)}
        PaperProps={{ className: `${styles.dropdownPaper} ${styles.tenantMenuPaper}` }}
        MenuListProps={{ className: styles.dropdownList, 'aria-label': 'Switch business' }}>
        <li className={styles.dropdownEyebrow} role="presentation">Switch business</li>
        {memberships.map(membership => {
          const selected = membership.tenantId === tenantId;
          return (
            <MenuItem
              className={styles.tenantMenuItem}
              component="button"
              disabled={selected}
              form={formId}
              key={membership.tenantId}
              name="tenantId"
              onClick={() => setAnchor(null)}
              selected={selected}
              type="submit"
              value={membership.tenantId}>
              <BusinessMark businessId={membership.tenantId} className={styles.menuTenantMark} name={membership.tenantName} />
              <span className={styles.menuTenantInfo}>
                <span className={styles.menuTenantName} data-tenant-name title={membership.tenantName}>{membership.tenantName}</span>
                <span className={styles.menuTenantRole}>{membership.role}{selected ? ' · Current' : ''}</span>
              </span>
              {selected ? <CheckIcon className={styles.menuCheck} aria-hidden="true" /> : null}
            </MenuItem>
          );
        })}
      </Menu>
    </>
  );

  let feedback: React.ReactNode = null;
  if (pending || (switching && !stalled)) {
    feedback = <Alert role="status" aria-live="polite">Switching business…</Alert>;
  }
  const dismissibleError = (message?: string) => (
    <Alert
      severity="error"
      role="alert"
      aria-live="assertive"
      closeText="Dismiss business notification"
      onClose={() => setDismissed(state.sequence)}
      sx={{ '& .MuiAlert-action button': { width: 44, height: 44 } }}>
      {message}
    </Alert>
  );
  if (stalled && dismissed !== state.sequence) {
    feedback = dismissibleError('Business selection was saved, but this page could not refresh. Reload the page to continue safely.');
  }
  if ((state.outcome === 'rejected' || state.outcome === 'reconcile') && dismissed !== state.sequence) {
    feedback = dismissibleError(state.message);
  }
  if (committed && dismissed !== state.sequence) {
    feedback = (
      <Alert
        severity="success"
        role="status"
        aria-live="polite"
        closeText="Dismiss business notification"
        onClose={() => setDismissed(state.sequence)}
        sx={{ '& .MuiAlert-action button': { width: 44, height: 44 } }}>
        Business changed to {tenantName}.
      </Alert>
    );
  }

  return children({ control, feedback, maskContent: switching });
}
