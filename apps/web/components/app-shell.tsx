'use client';

import Link from 'next/link';
import { createContext, useContext, useEffect, useRef, useState } from 'react';
import { Button, Drawer, Menu, MenuItem } from '@mui/material';
import { usePathname, useRouter } from 'next/navigation';
import {
  BellIcon,
  CatalogIcon,
  ChevronDownIcon,
  ClientsIcon,
  CloseIcon,
  MenuIcon,
  ProfileIcon,
  ReportsIcon,
  ScheduleIcon,
  SellIcon,
  StaffIcon,
  type PosIconProps
} from './pos-icons';
import { PosRailDestination } from './pos-primitives';
import { SignOutConfirmationDialog, SignOutMenuItem } from './sign-out-confirmation';
import { TenantSwitcher } from './tenant-switcher';
import { ThemeModeToggle } from './theme-mode-toggle';
import { LoadingState } from './ui/loading-state';
import { exitAssistedAccessAction, loadAssistedAccessPresentationAction, type WorkspaceActionState } from '../app/workspace-actions';
import { activeMembershipById, type PlatformRole, type ProfileTenantMembership } from '../lib/contracts';
import { personInitials } from '../lib/identity-presentation';
import styles from './app-shell.module.css';

export type AssistedAccessPresentation = null | { kind: 'transient' | 'terminal' } | { kind: 'active'; actorId: string; actorName: string; actorRole: 'Support' | 'Admin'; effectiveName: string; tenantRole: string; tenantName: string; expiresAt: number };
const AssistedAccessContext = createContext<AssistedAccessPresentation>(null);
export function AssistedAccessProvider({ children, value }: Readonly<{ children: React.ReactNode; value: AssistedAccessPresentation }>) { return <AssistedAccessContext.Provider value={value}>{children}</AssistedAccessContext.Provider>; }
export function useAssistedAccessPresentation() { return useContext(AssistedAccessContext); }

const destinations = [
  { label: 'Sell', href: '/dashboard', icon: SellIcon, availability: 'available' },
  { label: 'Schedule', href: undefined, icon: ScheduleIcon, availability: 'coming-soon' },
  { label: 'Clients', href: '/dashboard/clients', icon: ClientsIcon, availability: 'available' },
  { label: 'Staff', href: '/dashboard/staff', icon: StaffIcon, availability: 'available' },
  { label: 'Catalog', href: undefined, icon: CatalogIcon, availability: 'coming-soon' },
  { label: 'Reports', href: undefined, icon: ReportsIcon, availability: 'coming-soon' }
] as const satisfies ReadonlyArray<{
  label: string;
  href?: string;
  icon: React.ComponentType<PosIconProps>;
  availability: 'available' | 'coming-soon';
}>;

interface AppShellProps {
  accountName?: string;
  children: React.ReactNode;
  heading: string;
  subheading?: string;
  layout?: 'page' | 'sell' | 'catalog' | 'directory';
  contextLabel?: string;
  platformRole?: PlatformRole;
  workspace?: { memberships: ProfileTenantMembership[]; tenantId: string; tenantName: string };
  updateWorkspaceAction?: (state: WorkspaceActionState, formData: FormData) => Promise<WorkspaceActionState>;
  workspaceNavigation?: boolean;
  peopleNavigation?: boolean;
}

function DestinationList({
  mobile = false,
  pathname,
  canOpenCatalog,
  canOpenClients,
  canOpenStaff,
  onNavigate
}: Readonly<{ mobile?: boolean; pathname: string; canOpenCatalog: boolean; canOpenClients: boolean; canOpenStaff: boolean; onNavigate?: () => void }>) {
  return (
    <div className={mobile ? styles.mobileDestinationList : styles.destinationList}>
      {destinations.map(destination => {
        const Icon = destination.icon;
        if (destination.label === 'Catalog' && !canOpenCatalog) return null;
        if (destination.label === 'Clients' && !canOpenClients) return null;
        if (destination.label === 'Staff' && !canOpenStaff) return null;
        const href = destination.label === 'Catalog' ? '/dashboard/catalog' : destination.href;
        return (
          <PosRailDestination
            {...destination}
            className={mobile ? styles.mobileDestination : styles.railButton}
            href={href}
            availability={href ? 'available' : destination.availability}
            current={pathname === href}
            icon={<Icon />}
            key={destination.label}
            mobile={mobile}
            onClick={href ? onNavigate : undefined}
          />
        );
      })}
    </div>
  );
}

function ContextControl({ label, secondary = 'Authorized account', href }: Readonly<{ label: string; secondary?: string; href?: string }>) {
  const content = <>
      <span className={`${styles.tenantMark} ${styles.contextMark}`} aria-hidden="true">L</span>
      <span className={styles.tenantText}>
        <span className={styles.tenantName}>{label}</span>
        <span className={styles.tenantRole}>{secondary}</span>
      </span>
    </>;
  return href ? <Link className={styles.tenantStatic} href={href} aria-label={label}>{content}</Link> : <div className={styles.tenantStatic} aria-label={label}>{content}</div>;
}

function AssistedAccessBanner({ value }: Readonly<{ value: Exclude<AssistedAccessPresentation, null> }>) {
  const router = useRouter(); const [now, setNow] = useState<number | null>(null); const [pending, setPending] = useState(false); const [failed, setFailed] = useState(false);
  useEffect(() => { setNow(Date.now()); const timer = window.setInterval(() => setNow(Date.now()), 60_000); return () => window.clearInterval(timer); }, []);
  const active = value.kind === 'active'; const minutes = active && now !== null ? Math.ceil((value.expiresAt * 1000 - now) / 60_000) : null;
  const end = active && now !== null ? new Date(value.expiresAt * 1000).toLocaleTimeString(undefined, { timeStyle: 'short' }) : 'loading local time…';
  const remaining = minutes === null ? 'checking time…' : minutes > 1 ? `${minutes} min left` : minutes === 1 ? '<1 min left' : 'expired — ending…';
  async function exit() { if (pending) return; setPending(true); setFailed(false); const result = await exitAssistedAccessAction(); if (result.outcome === 'accepted') { router.replace('/support/assisted-access?assisted=ended'); router.refresh(); return; } setPending(false); setFailed(true); }
  return <div className={styles.assistedBanner} role="region" aria-label="Assisted access status">
    <svg className={styles.assistedBannerIcon} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M10.3 3.4 2.2 17.5A2 2 0 0 0 3.9 20h16.2a2 2 0 0 0 1.7-2.5L13.7 3.4a2 2 0 0 0-3.4 0Z" /><path d="M12 9v4" /><path d="M12 17h.01" /></svg>
    <div className={styles.assistedBannerCopy}>
      <strong className={styles.assistedBannerTitle}>{active ? 'Assisted access active' : 'Assisted access warning'}</strong>
      <span className={styles.assistedBannerDetails}>{active ? <>{value.actorName} ({value.actorRole}) → {value.effectiveName} ({value.tenantRole}) · {value.tenantName} · until {end} · {remaining} · Reason secured.</> : <>Session verification is unavailable. Keep this warning visible and try to exit.</>}</span>
      {failed ? <strong className={styles.assistedBannerError}>Could not exit. Try again.</strong> : null}
    </div>
    <Button className={styles.assistedBannerExit} variant="outlined" disabled={pending} onClick={exit}>{pending ? 'Ending…' : 'Exit'}</Button>
  </div>;
}

export function AppShell({
  accountName = 'Account',
  children,
  heading,
  subheading,
  layout = 'page',
  contextLabel,
  platformRole,
  workspace,
  updateWorkspaceAction,
  workspaceNavigation = false,
  peopleNavigation = false
}: AppShellProps) {
  const pathname = usePathname();
  const router = useRouter();
  const contextAssisted = useAssistedAccessPresentation(); const [assisted, setAssisted] = useState(contextAssisted);
  const [mobileOpen, setMobileOpen] = useState(false);
  const [accountAnchor, setAccountAnchor] = useState<HTMLElement | null>(null);
  const [signOutOpen, setSignOutOpen] = useState(false);
  const accountButtonRef = useRef<HTMLButtonElement>(null);
  const accountRole = assisted?.kind === 'active' ? assisted.actorRole : platformRole ?? 'Authorized account';
  const resolvedAccountName = assisted?.kind === 'active' ? assisted.actorName : accountName;
  const showNavigation = workspaceNavigation;
  const accountMark = assisted?.kind === 'active' ? personInitials(resolvedAccountName) : personInitials(accountName);
  const accountLabel = assisted?.kind === 'active' ? `Account for ${resolvedAccountName}` : `Account for ${accountName}`;
  const canOpenAssistedAccess = !assisted && pathname !== '/support/assisted-access' && (platformRole === 'Support' || platformRole === 'Admin');
  const showWorkspaceOperatorEntry = canOpenAssistedAccess && Boolean(workspace);
  const currentMembership = workspace ? activeMembershipById(workspace.memberships, workspace.tenantId) : undefined;
  const showMemberAdministrationEntry = !assisted && platformRole === 'User' &&
    (currentMembership?.role === 'Owner' || currentMembership?.role === 'Admin');
  const canOpenClients = peopleNavigation && !assisted && platformRole === 'User' &&
    (showMemberAdministrationEntry || currentMembership?.role === 'Member');
  const canOpenStaff = peopleNavigation && showMemberAdministrationEntry;
  useEffect(() => { setAssisted(contextAssisted); if (contextAssisted?.kind === 'terminal') { router.replace('/auth/assisted-recover'); return; } if (contextAssisted?.kind === 'transient') void loadAssistedAccessPresentationAction().then(result => { if (result.outcome === 'accepted') setAssisted({ kind: 'active', actorId: result.actorId, actorName: result.actorName, actorRole: result.actorRole, effectiveName: result.effectiveName, tenantRole: result.tenantRole, tenantName: result.tenantName, expiresAt: result.expiresAt }); else if (result.outcome === 'recovered') router.replace('/auth/assisted-recover'); }); }, [contextAssisted, router]);
  useEffect(() => { if (assisted?.kind !== 'active') return; const delay = Math.max(1_000, Math.min(60_000, assisted.expiresAt * 1000 - Date.now() + 250)); const timer = window.setTimeout(() => { void loadAssistedAccessPresentationAction().then(result => { if (result.outcome === 'accepted') setAssisted({ kind: 'active', actorId: result.actorId, actorName: result.actorName, actorRole: result.actorRole, effectiveName: result.effectiveName, tenantRole: result.tenantRole, tenantName: result.tenantName, expiresAt: result.expiresAt }); else if (result.outcome === 'recovered') router.replace('/support/assisted-access?assisted=recovered'); else setAssisted({ kind: 'transient' }); }); }, delay); return () => window.clearTimeout(timer); }, [assisted, router]);

  const closeSignOutConfirmation = () => {
    setSignOutOpen(false);
    window.requestAnimationFrame(() => accountButtonRef.current?.focus());
  };

  const frame = ({
    control,
    feedback,
    maskContent
  }: {
    control: React.ReactNode;
    feedback: React.ReactNode;
    maskContent: boolean;
  }) => (
    <div
      className={styles.shell}
      data-assisted={assisted ? 'true' : 'false'}
      data-navigation={showNavigation ? 'true' : 'false'}
      data-pos-shell
      data-testid="pos-shell">
      {assisted ? <AssistedAccessBanner value={assisted} /> : null}

      {showNavigation ? (
        <nav className={styles.rail} aria-label="POS workspace" data-testid="desktop-navigation-rail">
          <div className={styles.logo} aria-hidden="true">A</div>
          <DestinationList pathname={pathname} canOpenCatalog={showMemberAdministrationEntry} canOpenClients={canOpenClients} canOpenStaff={canOpenStaff} />
          <div className={styles.railSpacer} />
          <div className={styles.themeRailButton}><ThemeModeToggle /></div>
        </nav>
      ) : null}

      <div className={styles.stage}>
        <header className={styles.topbar}>
          <div className={styles.topbarStart}>
            {showNavigation ? (
              <button
                className={styles.mobileMenuButton}
                type="button"
                aria-label="Open POS navigation"
                aria-expanded={mobileOpen}
                aria-controls="mobile-pos-navigation"
                onClick={() => setMobileOpen(true)}>
                <MenuIcon aria-hidden="true" />
              </button>
            ) : null}
            {control}
            <span className={styles.topbarDivider} aria-hidden="true" />
            <span className={styles.viewLabel} aria-live="polite">{heading}</span>
          </div>

          <div className={styles.topbarSpacer} />

          <div className={styles.topbarEnd}>
            {showMemberAdministrationEntry ? (
              <Button
                aria-current={pathname === '/dashboard/members' ? 'page' : undefined}
                className={styles.operatorAction}
                component={Link}
                href="/dashboard/members"
                variant="outlined">
                Membros
              </Button>
            ) : null}
            {showWorkspaceOperatorEntry ? (
              <Button
                className={styles.operatorAction}
                component={Link}
                href="/support/assisted-access"
                variant="outlined">
                Assisted access
              </Button>
            ) : null}
            {showNavigation ? (
              <>
                <button
                  className={styles.notificationButton}
                  type="button"
                  aria-label="Notifications — Coming soon"
                  aria-disabled="true"
                  onClick={event => event.preventDefault()}>
                  <BellIcon aria-hidden="true" />
                </button>
                <span className={styles.topbarDivider} aria-hidden="true" />
              </>
            ) : null}
            <button
              className={styles.accountButton}
              type="button"
              aria-label={accountLabel}
              aria-haspopup="menu"
              aria-expanded={Boolean(accountAnchor)}
              aria-controls={accountAnchor ? 'account-menu' : undefined}
              ref={accountButtonRef}
              onClick={event => setAccountAnchor(event.currentTarget)}>
              <span className={styles.accountAvatar} aria-hidden="true">{accountMark}</span>
              {assisted?.kind === 'active' ? <span className={styles.accountName} title={resolvedAccountName}>{resolvedAccountName}</span> : <span className={styles.accountName} title={accountName}>{accountName}</span>}
              <ChevronDownIcon className={styles.chevron} aria-hidden="true" />
            </button>
            <Menu
              id="account-menu"
              anchorEl={accountAnchor}
              anchorOrigin={{ horizontal: 'right', vertical: 'bottom' }}
              transformOrigin={{ horizontal: 'right', vertical: 'top' }}
              open={Boolean(accountAnchor)}
              onClose={() => setAccountAnchor(null)}
              PaperProps={{ className: `${styles.dropdownPaper} ${styles.accountMenuPaper}` }}
              MenuListProps={{ className: styles.dropdownList, 'aria-label': 'Account options' }}>
              <li className={styles.accountMenuHeader} role="presentation">
                <span className={styles.menuAvatar} aria-hidden="true">{accountMark}</span>
                <span className={styles.accountMenuInfo}>
                  <span className={styles.accountMenuName} title={resolvedAccountName}>{resolvedAccountName}</span>
                  <span className={styles.accountMenuRole}>{accountRole}</span>
                </span>
              </li>
              <MenuItem
                className={styles.accountMenuItem}
                component={Link}
                href="/dashboard/profile"
                onClick={() => setAccountAnchor(null)}>
                <ProfileIcon aria-hidden="true" />
                Profile
              </MenuItem>
              <SignOutMenuItem
                className={styles.accountMenuItem}
                dangerClassName={styles.accountMenuDanger}
                onRequestConfirmation={() => {
                  setAccountAnchor(null);
                  setSignOutOpen(true);
                }}
              />
            </Menu>
            <SignOutConfirmationDialog
              onClose={closeSignOutConfirmation}
              open={signOutOpen}
            />
          </div>
        </header>

        <section className={styles.workspace} aria-busy={maskContent || undefined}>
          <div className={styles.page}>
            {layout === 'page' ? (
              <div className={styles.pageHead}>
                <h1>{heading}</h1>
                {subheading ? <div className={styles.pageSubheading}>{subheading}</div> : null}
              </div>
            ) : null}
            <main className={layout === 'page' ? styles.pageBody : styles.sellBody}>
              <div className={layout === 'page' ? styles.contentStack : styles.sellContent}>
                {feedback ? <div className={styles.feedback}>{feedback}</div> : null}
                {maskContent ? <LoadingState label="Loading the selected business…" /> : children}
              </div>
            </main>
          </div>
        </section>
      </div>

      {showNavigation ? (
        <Drawer
          id="mobile-pos-navigation"
          open={mobileOpen}
          onClose={() => setMobileOpen(false)}
          ModalProps={{ keepMounted: true }}
          PaperProps={{ className: styles.mobileDrawerPaper }}>
          <div className={styles.drawerHeader}>
            <div className={styles.drawerBrand}><span className={styles.drawerBrandMark} aria-hidden="true">A</span>POS navigation</div>
            <button className={styles.drawerClose} type="button" aria-label="Close POS navigation" onClick={() => setMobileOpen(false)}>
              <CloseIcon aria-hidden="true" />
            </button>
          </div>
          <div className={styles.drawerBody}>
            <nav aria-label="POS workspace">
              <DestinationList mobile pathname={pathname} canOpenCatalog={showMemberAdministrationEntry} canOpenClients={canOpenClients} canOpenStaff={canOpenStaff} onNavigate={() => setMobileOpen(false)} />
            </nav>
            {showMemberAdministrationEntry || canOpenAssistedAccess ? (
              <div className={styles.drawerOperatorAction}>
                {showMemberAdministrationEntry ? (
                  <Button
                    aria-current={pathname === '/dashboard/members' ? 'page' : undefined}
                    className={styles.drawerOperatorActionButton}
                    component={Link}
                    href="/dashboard/members"
                    onClick={() => setMobileOpen(false)}
                    variant="outlined">
                    Membros
                  </Button>
                ) : null}
                {canOpenAssistedAccess ? (
                  <Button
                    className={styles.drawerOperatorActionButton}
                    component={Link}
                    href="/support/assisted-access"
                    onClick={() => setMobileOpen(false)}
                    variant="outlined">
                    Assisted access
                  </Button>
                ) : null}
              </div>
            ) : null}
            <div className={styles.drawerTheme}><ThemeModeToggle variant="drawer" /></div>
          </div>
        </Drawer>
      ) : null}
    </div>
  );

  if (!assisted && workspace && updateWorkspaceAction) {
    return (
      <TenantSwitcher {...workspace} action={updateWorkspaceAction}>
        {frame}
      </TenantSwitcher>
    );
  }

  const operatorEntry = canOpenAssistedAccess && !workspace;
  return frame({
    control: assisted?.kind === 'active' ? <ContextControl label={assisted.tenantName} secondary="Assisted business" /> : assisted ? <ContextControl label="Assisted access" secondary="Verification pending" /> : <ContextControl label={operatorEntry ? 'Open assisted access' : contextLabel ?? 'Account workspace'} href={operatorEntry ? '/support/assisted-access' : undefined} />,
    feedback: null,
    maskContent: false
  });
}
