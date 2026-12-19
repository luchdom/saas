'use client';

import { createContext, useActionState, useContext, useEffect, useId, useState } from 'react';
import { Menu, MenuItem } from '@mui/material';
import type { WorkspaceActionState } from '../app/workspace-actions';
import type { ProfileTenantMembership } from '../lib/contracts';
import { BusinessMark } from './business-mark';
import { CheckIcon, ChevronDownIcon } from './pos-icons';
import { Toast } from './ui/toast';
import styles from './app-shell.module.css';

interface TenantSwitcherProps {
  memberships: ProfileTenantMembership[];
  tenantId: string;
  tenantName: string;
  action: (state: WorkspaceActionState, formData: FormData) => Promise<WorkspaceActionState>;
  children: (state: { control: React.ReactNode; feedback: React.ReactNode; maskContent: boolean }) => React.ReactNode;
}

const TenantSwitchContext = createContext<{ formId: string; switching: boolean } | null>(null);

export function useTenantSwitch() {
  return useContext(TenantSwitchContext);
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

  const dismissible = dismissed !== state.sequence;
  const dismiss = () => setDismissed(state.sequence);
  let toast: { message: string; severity: 'info' | 'success' | 'error' } | null = null;
  if (pending || (switching && !stalled)) {
    toast = { message: 'Switching business…', severity: 'info' };
  }
  if (stalled && dismissible) {
    toast = { message: 'Business selection was saved, but this page could not refresh. Reload the page to continue safely.', severity: 'error' };
  }
  if ((state.outcome === 'rejected' || state.outcome === 'reconcile') && dismissible && state.message) {
    toast = { message: state.message, severity: 'error' };
  }
  if (committed && dismissible) {
    toast = { message: `Business changed to ${tenantName}.`, severity: 'success' };
  }
  const feedback = (
    <Toast
      id={`${state.sequence}-${toast?.severity ?? 'none'}`}
      message={toast?.message}
      severity={toast?.severity}
      autoHideMs={toast?.severity === 'info' ? null : undefined}
      closeLabel="Dismiss business notification"
      onClose={toast?.severity === 'info' ? undefined : dismiss} />
  );

  return (
    <TenantSwitchContext.Provider value={memberships.length > 1 ? { formId, switching } : null}>
      {children({ control, feedback, maskContent: switching })}
    </TenantSwitchContext.Provider>
  );
}
