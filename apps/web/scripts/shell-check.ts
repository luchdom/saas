import { readFileSync } from 'node:fs';
// @ts-ignore Node's type-stripping runtime requires the explicit TypeScript extension.
import { activeMembershipById, activeMemberships, type ProfileTenantMembership } from '../lib/contracts.ts';
// @ts-ignore Node's type-stripping runtime requires the explicit TypeScript extension.
import { businessColorToken, businessColorTokens, personInitials } from '../lib/identity-presentation.ts';

const shell = readFileSync('./components/app-shell.tsx', 'utf8');
const shellStyles = readFileSync('./components/app-shell.module.css', 'utf8');
const accountMenu = readFileSync('./components/account-menu.tsx', 'utf8');
const accountExamples = readFileSync('./app/design-system/account-examples.tsx', 'utf8');
const globalStyles = readFileSync('./app/globals.css', 'utf8');
const switcher = readFileSync('./components/tenant-switcher.tsx', 'utf8');
const toast = readFileSync('./components/ui/toast.tsx', 'utf8');
const toastStyles = readFileSync('./components/ui/toast.module.css', 'utf8');
const toastConsumers = Object.fromEntries([
  './app/(workspace)/catalog/catalog-manager.tsx',
  './app/(workspace)/_people/people-directory.tsx',
  './app/(workspace)/members/member-administration-client.tsx',
  './components/tax-rates-dialog.tsx',
  './components/development-session-adapter.tsx',
  './app/support/assisted-access/page.tsx'
].map(file => [file, readFileSync(file, 'utf8')]));
const businessMark = readFileSync('./components/business-mark.tsx', 'utf8');
const signOut = readFileSync('./components/sign-out-confirmation.tsx', 'utf8');
const signOutStyles = readFileSync('./components/sign-out-confirmation.module.css', 'utf8');
const themeToggle = readFileSync('./components/theme-mode-toggle.tsx', 'utf8');
const profileStyles = readFileSync('./app/(workspace)/profile/profile.module.css', 'utf8');
const profileSettings = readFileSync('./components/profile-settings.tsx', 'utf8');
const profileSettingsStyles = readFileSync('./components/profile-settings.module.css', 'utf8');
const emptyState = readFileSync('./components/ui/empty-state.tsx', 'utf8');
const theme = readFileSync('./theme.ts', 'utf8');
const rootLayout = readFileSync('./app/layout.tsx', 'utf8');
const dashboard = readFileSync('./app/(workspace)/sell/page.tsx', 'utf8');
const profile = readFileSync('./app/(workspace)/profile/page.tsx', 'utf8');
const action = readFileSync('./app/workspace-actions.ts', 'utf8');
const workspace = readFileSync('./lib/workspace.ts', 'utf8');
const backend = readFileSync('./lib/backend.ts', 'utf8');
const reconcile = readFileSync('./app/api/workspace/reconcile/route.ts', 'utf8');
const loading = readFileSync('./app/(workspace)/loading.tsx', 'utf8');
const error = readFileSync('./app/(workspace)/error.tsx', 'utf8');
const assistedConsole = readFileSync('./app/support/assisted-access/page.tsx', 'utf8');
const assistedConsoleLayout = readFileSync('./app/support/assisted-access/layout.tsx', 'utf8');
const assistedHistory = readFileSync('./app/support/assisted-access/history/page.tsx', 'utf8');
const dashboardLayout = readFileSync('./app/(workspace)/layout.tsx', 'utf8');
const workspaceShell = readFileSync('./components/workspace-shell.tsx', 'utf8');
const workspaceContent = readFileSync('./components/workspace-content.tsx', 'utf8');
const routeLoaderStyles = readFileSync('./components/ui/pos-route-loader.module.css', 'utf8');
const catalogue = readFileSync('./app/design-system/page.tsx', 'utf8');
const analyticsBoundary = readFileSync('./components/analytics-boundary.tsx', 'utf8');
const dialogFrame = readFileSync('./components/ui/dialog-frame.tsx', 'utf8');
const dialogStyles = readFileSync('./components/ui/dialog-frame.module.css', 'utf8');
const authRoute = readFileSync('./app/auth/[action]/route.ts', 'utf8');
const ok = (value: unknown, message: string) => { if (!value) throw new Error(message); };

const expectedOrder = ["'Sell'", "'Schedule'", "'Clients'", "'Staff'", "'Catalog'", "'Reports'"];
let position = -1;
for (const destination of expectedOrder) { const next = shell.indexOf(destination); ok(next > position, `Destination order is incorrect at ${destination}`); position = next; }
for (const sourceShape of ['grid-template-columns: 72px minmax(0, 1fr)', 'grid-template-rows: 56px minmax(0, 1fr)', 'height: 56px', '@media (max-width: 1100px)', 'grid-template-columns: 64px minmax(0, 1fr)', '@media (max-width: 900px)', '.rail {', 'display: none', '.pageHead', '.pageBody']) {
  ok(shellStyles.includes(sourceShape), `Shell source composition is missing: ${sourceShape}`);
}
ok(shell.includes('className={styles.rail}') && shell.includes('className={styles.topbar}') &&
  shell.includes('className={styles.workspace}') && workspaceContent.includes('className={styles.page}'),
  'Shell DOM does not follow the frozen rail/topbar/workspace/page hierarchy');
ok(shell.includes("aria-label=\"Notifications — Coming soon\"") && shell.includes('aria-disabled="true"'), 'Unavailable notification control is incomplete');
ok(shell.includes('PosRailDestination') && shell.includes('BellIcon') && shell.includes('MenuIcon') && shell.includes('CloseIcon'), 'Shell does not use the shared POS foundation');
ok(shell.includes('<AccountMenu') && accountExamples.includes('<AccountMenu') &&
  accountMenu.includes('id="account-menu"') && accountMenu.includes("profileHref = '/profile'") && accountMenu.includes('<SignOutMenuItem') &&
  /role="separator"[\s\S]+<SignOutMenuItem/.test(accountMenu) && /\.accountMenuItem\s*\{[^}]*width: 100%/.test(shellStyles),
  'The shared account menu must use a full-width separator before Sign out');
ok(shell.includes("accountName = 'Account'") && shell.includes('Account for ${accountName}') && shell.includes('{accountName}</span>') && shell.includes('personInitials(accountName)'), 'Account control does not render the authorized display name and initials');
for (const confirmationRule of ['export function SignOutConfirmationDialog', 'Sign out?', 'get back to the register.', 'Close sign out confirmation', '<DialogCancelButton', 'href="/auth/logout"', 'styles.confirmButton', '<DialogFrame']) ok(signOut.includes(confirmationRule), `Sign-out confirmation is missing: ${confirmationRule}`);
for (const shellConfirmationRule of ['const [signOutOpen, setSignOutOpen] = useState(false)', 'setAccountAnchor(null);', 'setSignOutOpen(true);', '<SignOutConfirmationDialog', 'accountButtonRef.current?.focus()']) ok(shell.includes(shellConfirmationRule), `The account menu lost its durable sign-out confirmation behavior: ${shellConfirmationRule}`);
ok(shell.indexOf('<SignOutConfirmationDialog') > shell.indexOf('<AccountMenu'), 'The sign-out confirmation must remain outside the transient Account menu lifecycle');
for (const sourceModalRule of [
  'background: rgba(10, 14, 22, .55)',
  'backdrop-filter: blur(4px)',
  'border-radius: var(--aura-radius-large)',
  'padding: 18px 24px',
  'border-bottom: 1px solid var(--aura-border)',
  'padding: 22px 24px',
  'font-size: 14px',
  'line-height: 1.5',
  'padding: 16px 24px',
  'border-top: 1px solid var(--aura-border)',
  'background: var(--aura-surface-2)',
  'min-height: 52px',
  'background: var(--aura-danger)',
  'color: var(--aura-on-strong)'
]) ok((dialogStyles + signOutStyles).includes(sourceModalRule), `Shared sign-out dialog is missing: ${sourceModalRule}`);
ok(/\.close:global\(\.MuiIconButton-root\)\s*\{[^}]*width:\s*44px;[^}]*height:\s*44px;/.test(dialogStyles), 'Shared dialog close control must retain a 44px target');
ok(/\.accountMenuInfo\s*\{[\s\S]*?display:\s*flex;[\s\S]*?flex-direction:\s*column;/.test(shellStyles), 'Account menu identity must preserve the frozen stacked name/role composition');
ok(shell.includes('aria-label="Open POS navigation"') && shell.includes('aria-label="Close POS navigation"'), 'Mobile navigation names missing');
ok(shell.includes('<ThemeModeToggle />') && shell.includes('<ThemeModeToggle variant="drawer" />') && themeToggle.includes("variant?: 'icon' | 'segmented' | 'drawer'"), 'Frozen rail/drawer appearance controls are incomplete');
ok(dashboard.includes('heading="Sell"') && dashboard.includes('layout="sell"') && dashboard.includes('initialResult={initialCatalog}') && dashboard.includes('loadCatalogPage(workspace.session') && !dashboard.includes('getTasks') && !dashboard.includes('Sell is coming soon'), 'Sell catalog route is not server-authorized and source-shaped');
for (const required of ['accountName', 'heading="Profile"', '<ProfilePreferences', '<ProfileBusinesses', 'Platform access does not grant access to a merchant workspace.', '<SignOutButton']) ok(profile.includes(required), `Profile truth contract missing: ${required}`);
ok(accountExamples.includes('<ProfilePreferences') && accountExamples.includes('<ProfileBusinesses') &&
  profileSettings.includes('useCatalogView()') && profileSettings.includes('useTenantSwitch()') &&
  profileSettings.includes('form={switcher?.formId}') && profileSettings.includes('name="tenantId"'),
  'Profile and catalogue must reuse preferences and the authorized business switch');
for (const forbidden of ['tenantSlug', 'canReadAcrossTenants']) ok(!(profile + profileSettings).includes(forbidden), `Profile exposes unsupported data/control: ${forbidden}`);
for (const profileShape of ['width: 72px', 'font-size: 23px', 'grid-template-columns: repeat(auto-fit, minmax(min(340px, 100%), 1fr))', 'border-radius: var(--aura-radius)', 'background: var(--aura-surface)']) ok((profileStyles + profileSettingsStyles).includes(profileShape), `Profile frozen composition is missing: ${profileShape}`);
ok(emptyState.includes("variant?: 'card' | 'workspace'") && emptyState.includes('aria-label={title}'), 'Shared empty state cannot render the frozen workspace composition');
ok(theme.includes("text3: '#666e7e'") && theme.includes("text3: '#8f97a7'"), 'Shared tertiary tokens do not preserve the approved AA deviation');
for (const token of businessColorTokens) ok(theme.includes(`--aura-business-${token}`), `Shared business color token is missing: ${token}`);
ok(theme.includes("auraOnStrong = '#ffffff'") && globalStyles.includes('[data-business-mark]') && businessMark.includes('data-business-color={businessColorToken(businessId)}'), 'Business marks do not consume the shared strong-color token contract');
ok(businessColorToken('business-one') === businessColorToken('business-one') && businessColorTokens.includes(businessColorToken('business-one')), 'Business color selection is not stable or bounded');
ok(personInitials('Demo User') === 'DU' && personInitials('Admin') === 'AD', 'Account initials are not derived from the authorized display name');
const membership = (tenantId: string, tenantStatus: string): ProfileTenantMembership => ({ tenantId, tenantStatus, tenantName: tenantId, tenantSlug: tenantId, role: 'Member', createdAtUtc: '' });
const fixture = [membership('one', 'Active'), membership('two', 'active'), membership('inactive', 'Inactive')];
ok(activeMemberships(fixture).map(item => item.tenantId).join('|') === 'one|two', 'Inactive memberships remain selectable');
ok(activeMembershipById(fixture, 'two')?.tenantId === 'two' && !activeMembershipById(fixture, 'inactive'), 'Workspace selection accepts an unauthorized value');
ok(workspace.includes("kind: 'reconcile'") && workspace.indexOf('getMe(session)') < workspace.indexOf('getCurrentTenant(tenantSession)'), 'Shared workspace resolution is not fail closed');
ok(backend.includes('const loadAssistedAccessStatus = cache(') && backend.includes('JSON.stringify(session)'), 'Assisted status is not deduplicated across the server layout/page render');
ok(reconcile.includes('sanitizeReturnTo') && reconcile.includes('saveSelectedTenant') && reconcile.includes('activeMembershipById'), 'Stale workspace reconciliation is unsafe');
ok(action.lastIndexOf('getCurrentTenant(candidate)') < action.lastIndexOf('saveSelectedTenant') && action.includes("revalidatePath('/', 'layout')"), 'Workspace mutation precedes server validation or misses shared revalidation');
ok(shell.includes('<TenantSwitcher') && shell.includes('maskContent ? <WorkspacePending') && shell.includes('Loading the selected business…') && switcher.includes('Current business:') && switcher.includes('Switching business…'), 'Header business-switch ownership or pending content mask is missing');
for (const tenantShape of ['tenantMark', 'tenantText', 'tenantName', 'tenantRole', 'dropdownEyebrow', 'tenantMenuItem', 'menuTenantMark', 'menuTenantRole', 'menuCheck']) ok(switcher.includes(`styles.${tenantShape}`), `Tenant switcher source composition is missing: ${tenantShape}`);
ok(switcher.includes('Business changed to') && switcher.includes("'Switch business'") && switcher.includes('>Switch business</li>') && !switcher.includes('Choose business') && switcher.includes('<Toast') && !switcher.includes('<Alert') && switcher.includes("severity: 'error'") && switcher.includes('closeLabel="Dismiss business notification"'), 'Business selector parity or feedback semantics are incomplete');
ok(!shell.includes('styles.feedback') && shell.includes('{feedback}'), 'Shell feedback must float instead of taking space above the page');
ok(toast.includes('createPortal(') && toast.includes("role={urgent ? 'alert' : 'status'}") && toast.includes("aria-live={urgent ? 'assertive' : 'polite'}") && toast.includes('AUTO_HIDE_MS = 5_000') && toast.includes("severity === 'success' || severity === 'info' ? AUTO_HIDE_MS : null") && toast.includes('onMouseEnter') && toast.includes('onFocus') && toast.includes('aria-label={closeLabel}'), 'Toast semantics, auto-hide or pause rules are incomplete');
ok(toastStyles.includes('position: fixed') && toastStyles.includes('z-index: 1500') && toastStyles.includes('pointer-events: none') && toastStyles.includes('background: var(--aura-text)') && toastStyles.includes('color: var(--aura-bg)') && toastStyles.includes('prefers-reduced-motion') && toastStyles.includes('width: 40px'), 'Toast must float above dialogs in the inverse Aura style');
for (const [file, source] of Object.entries(toastConsumers)) ok(source.includes('<Toast') && !/<(Alert|NoticeBanner)[^>]*severity="success"/.test(source), `${file} must show confirmations in a floating toast`);
ok(dashboardLayout.includes('<WorkspaceShell initial={presentation}>{children}</WorkspaceShell>') &&
  dashboardLayout.indexOf('<SellDraftProvider') < dashboardLayout.indexOf('<WorkspaceShell') &&
  workspaceShell.includes('<AppShell') && shell.includes('<main className={styles.workspace}>'),
  'The shared layout must own the sidebar, top bar, page outlet and scoped sale draft');
for (const page of ['sell/page', 'clients/page', 'staff/page', '_people/directory-page', 'catalog/page', 'members/page', 'profile/page']) {
  const source = readFileSync(`./app/(workspace)/${page}.tsx`, 'utf8');
  ok(/<(WorkspacePage|MembersWorkspacePage|PeopleDirectoryPage)\b/.test(source) && !source.includes('<AppShell'), `Workspace page ${page} must use the shared content layout`);
}
ok(loading.includes('<WorkspacePending') && error.includes('<WorkspaceContent') && error.includes('<ErrorState') &&
  !loading.includes('<AppShell') && !error.includes('<AppShell'), 'Workspace route states must stay inside the main outlet');
ok(catalogue.includes('<PosRouteLoader') && routeLoaderStyles.includes('prefers-reduced-motion: reduce'),
  'Demonstrate the shared route loader in the catalogue and honor reduced motion');
for (const assistedActionRule of ['loadAssistedAccessConsoleAction', 'loadAssistedAccessTargetsAction', "delete headers['Content-Type']", 'response.body.getReader()', 'reader.cancel()', 'loadAssistedAccessPresentationAction']) ok(action.includes(assistedActionRule), `Assisted server action contract is missing: ${assistedActionRule}`);
for (const assistedConsoleRule of ["'/support/assisted-access'", 'disabled={busy || !valid', 'reviewButton.current?.focus()', "setTenantKey('')", '<DialogFrame open={review}', 'onBlur={() => setTouched', 'The authorized list was refreshed', "assisted?.kind === 'active'", 'userId={assisted.actorId}']) ok(assistedConsole.includes(assistedConsoleRule), `Assisted console contract is missing: ${assistedConsoleRule}`);
ok(assistedConsole.indexOf('setConsoleData(null)') < assistedConsole.indexOf('loadAssistedAccessConsoleAction()'), 'Console reauthorization can expose stale chooser data');
for (const dialogRule of ["'calc(100vw - 32px)'", 'data-stack-order', 'closeDisabled', 'maxWidth={compact ? false']) ok(dialogFrame.includes(dialogRule), `Shared dialog contract is missing: ${dialogRule}`);
for (const assistedShellRule of ['function AssistedAccessBanner', 'Assisted access active', 'const showNavigation = workspaceNavigation', "secondary=\"Assisted business\"", "router.replace('/support/assisted-access?assisted=recovered')", 'setNow(Date.now())', 'loading local time…']) ok(shell.includes(assistedShellRule), `Assisted shell contract is missing: ${assistedShellRule}`);
for (const globalWarningRule of ["data-assisted={assisted ? 'true' : 'false'}", 'className={styles.assistedBanner}', 'className={styles.assistedBannerExit}', "{pending ? 'Ending…' : 'Exit'}"]) ok(shell.includes(globalWarningRule), `Global assisted warning strip is missing: ${globalWarningRule}`);
ok(shell.indexOf('{assisted ? <AssistedAccessBanner value={assisted} /> : null}') < shell.indexOf('{showNavigation ? ('), 'Assisted warning strip must precede the navigation rail and top bar');
for (const globalWarningStyle of [".shell[data-assisted='true']", 'grid-template-rows: auto minmax(0, 1fr)', '.assistedBanner {', 'grid-column: 1 / -1', 'background: var(--aura-warning)', '.assistedBannerDetails {', 'font-size: 12px', '.assistedBannerExit {', 'min-height: 32px']) ok(shellStyles.includes(globalWarningStyle), `Compact full-width assisted warning styling is missing: ${globalWarningStyle}`);
for (const operatorEntryRule of ["const canOpenAssistedAccess = !assisted && pathname !== '/support/assisted-access'", "platformRole === 'Support' || platformRole === 'Admin'", 'const showWorkspaceOperatorEntry = canOpenAssistedAccess && Boolean(workspace)', 'className={styles.operatorAction}', 'className={styles.drawerOperatorActionButton}', 'href="/support/assisted-access"']) ok(shell.includes(operatorEntryRule), `Workspace assisted-access entry is missing: ${operatorEntryRule}`);
ok(!shell.includes("!workspace && pathname !== '/support/assisted-access'"), 'Workspace membership must not hide the Support/Admin assisted-access entry');
for (const operatorEntryStyle of ['.operatorAction {', 'min-height: 44px', '.drawerOperatorActionButton {', '@media (max-width: 900px)', 'display: none !important']) ok(shellStyles.includes(operatorEntryStyle), `Responsive assisted-access entry styling is missing: ${operatorEntryStyle}`);
ok(assistedConsole.includes('workspaceNavigation') && assistedConsole.includes("maxWidth: 760, mx: 'auto'"), 'Assisted console must retain POS navigation and center every console state');
for (const historyRule of ['Assisted-access history', 'Actor', 'Acting as', 'All outcomes', '<Table', "display: { xs: 'flex', md: 'none' }", '<DialogFrame', 'Recorded reason', 'previousPage', 'snapshotUtc']) ok(assistedHistory.includes(historyRule), `Assisted history contract is missing: ${historyRule}`);
ok(assistedHistory.indexOf('setResult(null); setDetail(null)') < assistedHistory.indexOf('loadAssistedAccessAuditHistoryAction(input)') && assistedHistory.includes("else if (response.outcome === 'rejected') { setResult(null)"), 'Assisted history does not clear records and protected detail before reauthorization failure');
ok(assistedHistory.includes('async function inspect(recordId: string) { const current = ++sequence.current') && assistedHistory.indexOf('if (current !== sequence.current) return;', assistedHistory.indexOf('async function inspect')) > assistedHistory.indexOf('loadAssistedAccessAuditDetailAction(recordId)'), 'Protected detail can repopulate after a newer scope reauthorization clears history');
for (const historyActionRule of ['loadAssistedAccessAuditHistoryAction', 'loadAssistedAccessAuditDetailAction', 'auditAccess()', 'session.assisted', 'membership?.role !== \'Owner\'', 'if (stripTenant)', 'targetKey', 'tenantKey', 'actorScopeFixed']) ok(action.includes(historyActionRule), `Assisted history BFF contract is missing: ${historyActionRule}`);
ok(!assistedHistory.includes('userId') && !assistedHistory.includes('tenantId') && !assistedHistory.includes('sessionId') && action.includes('/api/assisted-access/audit-history'), 'Assisted history renders or routes raw authority identifiers');
ok(assistedConsoleLayout.includes('workspaceNavigation') && assistedConsoleLayout.includes("maxWidth: 760, mx: 'auto'"), 'Assisted verification boundary must retain POS navigation and centered recovery content');
ok(dashboardLayout.includes('getAssistedAccessStatus(session)') && dashboardLayout.includes("{ kind: 'terminal' }") && !dashboardLayout.includes('clearAssistedSession'), 'Dashboard terminal recovery must delegate cookie cleanup to the client-invoked route handler');
ok(assistedConsoleLayout.includes('getAssistedAccessStatus(session)') && assistedConsoleLayout.includes('<AssistedAccessProvider value={assisted}>') && assistedConsoleLayout.includes("{ kind: 'terminal' }"), 'Direct assisted console access is missing its validated persistent warning boundary');
ok(analyticsBoundary.includes('assisted ? undefined : tenantId') && analyticsBoundary.includes('if (!assisted) void clearAnalyticsIdentity()') && analyticsBoundary.includes("pathname !== '/support/assisted-access'") && action.includes('actorId: status.actor.userId') && authRoute.includes('/support/assisted-access?assisted=recovered'), 'Assisted analytics or terminal recovery boundary is incomplete');
const signedInSurfaces = [
  dashboard, profile, rootLayout, readFileSync('./components/sell-catalog.tsx', 'utf8'),
  ...['_people/directory-page', 'catalog/page', 'members/page'].map(page => readFileSync(`./app/(workspace)/${page}.tsx`, 'utf8'))
];
ok(signedInSurfaces.every(source => !/data-demo-banner|Published demo ·|Demonstração publicada|· Demo data/.test(source)), 'Keep sample-data notices out of signed-in workspace surfaces');
