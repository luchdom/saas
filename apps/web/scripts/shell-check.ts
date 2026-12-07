import { readFileSync } from 'node:fs';
// @ts-ignore Node's type-stripping runtime requires the explicit TypeScript extension.
import { activeMembershipById, activeMemberships, type ProfileTenantMembership } from '../lib/contracts.ts';
// @ts-ignore Node's type-stripping runtime requires the explicit TypeScript extension.
import { businessColorToken, businessColorTokens, personInitials } from '../lib/identity-presentation.ts';

const shell = readFileSync('./components/app-shell.tsx', 'utf8');
const shellStyles = readFileSync('./components/app-shell.module.css', 'utf8');
const globalStyles = readFileSync('./app/globals.css', 'utf8');
const switcher = readFileSync('./components/tenant-switcher.tsx', 'utf8');
const businessMark = readFileSync('./components/business-mark.tsx', 'utf8');
const signOut = readFileSync('./components/sign-out-confirmation.tsx', 'utf8');
const signOutStyles = readFileSync('./components/sign-out-confirmation.module.css', 'utf8');
const themeToggle = readFileSync('./components/theme-mode-toggle.tsx', 'utf8');
const profileStyles = readFileSync('./app/dashboard/profile/profile.module.css', 'utf8');
const emptyState = readFileSync('./components/ui/empty-state.tsx', 'utf8');
const theme = readFileSync('./theme.ts', 'utf8');
const gateway = readFileSync('./components/unauthenticated-gateway.tsx', 'utf8');
const rootLayout = readFileSync('./app/layout.tsx', 'utf8');
const dashboard = readFileSync('./app/dashboard/page.tsx', 'utf8');
const profile = readFileSync('./app/dashboard/profile/page.tsx', 'utf8');
const action = readFileSync('./app/workspace-actions.ts', 'utf8');
const workspace = readFileSync('./lib/workspace.ts', 'utf8');
const backend = readFileSync('./lib/backend.ts', 'utf8');
const reconcile = readFileSync('./app/api/workspace/reconcile/route.ts', 'utf8');
const loading = readFileSync('./app/dashboard/loading.tsx', 'utf8');
const error = readFileSync('./app/dashboard/error.tsx', 'utf8');
const assistedConsole = readFileSync('./app/support/assisted-access/page.tsx', 'utf8');
const assistedConsoleLayout = readFileSync('./app/support/assisted-access/layout.tsx', 'utf8');
const assistedHistory = readFileSync('./app/support/assisted-access/history/page.tsx', 'utf8');
const dashboardLayout = readFileSync('./app/dashboard/layout.tsx', 'utf8');
const analyticsBoundary = readFileSync('./components/analytics-boundary.tsx', 'utf8');
const dialogFrame = readFileSync('./components/ui/dialog-frame.tsx', 'utf8');
const authRoute = readFileSync('./app/auth/[action]/route.ts', 'utf8');
const ok = (value: unknown, message: string) => { if (!value) throw new Error(message); };

const expectedOrder = ["'Sell'", "'Schedule'", "'Clients'", "'Staff'", "'Catalog'", "'Reports'"];
let position = -1;
for (const destination of expectedOrder) { const next = shell.indexOf(destination); ok(next > position, `Destination order is incorrect at ${destination}`); position = next; }
for (const sourceShape of ['grid-template-columns: 72px minmax(0, 1fr)', 'grid-template-rows: 56px minmax(0, 1fr)', 'height: 56px', '@media (max-width: 1100px)', 'grid-template-columns: 64px minmax(0, 1fr)', '@media (max-width: 900px)', '.rail {', 'display: none', '.pageHead', '.pageBody']) {
  ok(shellStyles.includes(sourceShape), `Shell source composition is missing: ${sourceShape}`);
}
ok(shell.includes('className={styles.rail}') && shell.includes('className={styles.topbar}') && shell.includes('className={styles.workspace}') && shell.includes('className={styles.page}'), 'Shell DOM does not follow the frozen rail/topbar/workspace/page hierarchy');
ok(shell.includes("aria-label=\"Notifications — Coming soon\"") && shell.includes('aria-disabled="true"'), 'Unavailable notification control is incomplete');
ok(shell.includes('PosRailDestination') && shell.includes('BellIcon') && shell.includes('MenuIcon') && shell.includes('CloseIcon'), 'Shell does not use the shared POS foundation');
ok((shell.match(/id="account-menu"/g) ?? []).length === 1 && (shell.match(/<MenuItem/g) ?? []).length === 1 && shell.includes('href="/dashboard/profile"') && shell.includes('<SignOutMenuItem'), 'Account menu must be unique and contain Profile/confirmed Sign out only');
ok(shell.includes("accountName = 'Account'") && shell.includes('Account for ${accountName}') && shell.includes('{accountName}</span>') && shell.includes('personInitials(accountName)'), 'Account control does not render the authorized display name and initials');
for (const confirmationRule of ['export function SignOutConfirmationDialog', 'Sign out?', 'get back to the register.', 'Close sign out confirmation', '>Cancel</Button>', 'href="/auth/logout"', 'styles.confirmButton', 'slotProps={{']) ok(signOut.includes(confirmationRule), `Sign-out confirmation is missing: ${confirmationRule}`);
for (const shellConfirmationRule of ['const [signOutOpen, setSignOutOpen] = useState(false)', 'setAccountAnchor(null);', 'setSignOutOpen(true);', '<SignOutConfirmationDialog', 'accountButtonRef.current?.focus()']) ok(shell.includes(shellConfirmationRule), `The account menu lost its durable sign-out confirmation behavior: ${shellConfirmationRule}`);
ok(shell.indexOf('<SignOutConfirmationDialog') > shell.indexOf('</Menu>'), 'The sign-out confirmation must remain outside the transient Account menu lifecycle');
for (const sourceModalRule of [
  'background: rgba(10, 14, 22, 0.55)',
  'backdrop-filter: blur(4px)',
  'width: min(480px, calc(100% - 48px))',
  'max-height: 92vh',
  'display: flex',
  'flex-direction: column',
  'border-radius: var(--aura-radius-large)',
  'padding: 20px 24px',
  'border-bottom: 1px solid var(--aura-border)',
  'padding: 22px 24px',
  'font-size: 14px',
  'line-height: 1.5',
  'padding: 16px 24px',
  'border-top: 1px solid var(--aura-border)',
  'background: var(--aura-surface-2)',
  'height: 52px',
  'border-radius: 13px',
  'transition: 150ms',
  'background: var(--aura-danger)',
  'color: var(--aura-on-strong)',
  '@media (prefers-reduced-motion: reduce)'
]) ok(signOutStyles.includes(sourceModalRule), `Sign-out dialog lost the frozen modal rule: ${sourceModalRule}`);
ok(/\.closeButton::after\s*\{[\s\S]*?inset:\s*-5px;/.test(signOutStyles), 'The 34px source close control does not retain a 44px effective target');
ok(/\.closeButton svg\s*\{[\s\S]*?width:\s*34px;[\s\S]*?height:\s*34px;/.test(signOutStyles), 'The source-sized sign-out close icon changed');
ok(/\.accountMenuInfo\s*\{[\s\S]*?display:\s*flex;[\s\S]*?flex-direction:\s*column;/.test(shellStyles), 'Account menu identity must preserve the frozen stacked name/role composition');
ok(shell.includes('aria-label="Open POS navigation"') && shell.includes('aria-label="Close POS navigation"'), 'Mobile navigation names missing');
ok(shell.includes('<ThemeModeToggle />') && shell.includes('<ThemeModeToggle variant="drawer" />') && themeToggle.includes("variant?: 'icon' | 'segmented' | 'drawer'"), 'Frozen rail/drawer appearance controls are incomplete');
ok(dashboard.includes('heading="Sell"') && dashboard.includes('layout="sell"') && dashboard.includes('initialResult={initialCatalog}') && dashboard.includes('loadCatalogPage(workspace.session') && !dashboard.includes('getTasks') && !dashboard.includes('Sell is coming soon'), 'Sell catalog route is not server-authorized and source-shaped');
for (const required of ['accountName', 'Platform role', 'Workspace memberships', 'Appearance', 'Unavailable — not provided by this authorized profile.', 'ThemeModeToggle variant="segmented"', 'membership.tenantName', 'membership.createdAtUtc', 'Platform access does not grant access to a merchant workspace.', '<SignOutButton']) ok(profile.includes(required), `Profile truth contract missing: ${required}`);
for (const forbidden of ['tenantSlug', 'canReadAcrossTenants', 'Assisted access', 'Settings']) ok(!profile.includes(forbidden), `Profile exposes unsupported data/control: ${forbidden}`);
for (const profileShape of ['width: 72px', 'font-size: 23px', 'grid-template-columns: repeat(auto-fit, minmax(min(340px, 100%), 1fr))', 'border-radius: var(--aura-radius)', 'background: var(--aura-surface)']) ok(profileStyles.includes(profileShape), `Profile frozen composition is missing: ${profileShape}`);
ok(emptyState.includes("variant?: 'card' | 'workspace'") && emptyState.includes('aria-label={title}'), 'Shared empty state cannot render the frozen workspace composition');
ok(theme.includes("text3: '#666e7e'") && theme.includes("text3: '#8f97a7'"), 'Shared tertiary tokens do not preserve the approved AA deviation');
for (const token of businessColorTokens) ok(theme.includes(`--aura-business-${token}`), `Shared business color token is missing: ${token}`);
ok(theme.includes("auraOnStrong = '#ffffff'") && globalStyles.includes('[data-business-mark]') && businessMark.includes('data-business-color={businessColorToken(businessId)}'), 'Business marks do not consume the shared strong-color token contract');
ok(businessColorToken('business-one') === businessColorToken('business-one') && businessColorTokens.includes(businessColorToken('business-one')), 'Business color selection is not stable or bounded');
ok(personInitials('Demo User') === 'DU' && personInitials('Admin') === 'AD', 'Account initials are not derived from the authorized display name');
ok(globalStyles.includes('body:has([data-pos-shell]) [data-demo-banner]'), 'The global demo banner still displaces the frozen authenticated shell');
const membership = (tenantId: string, tenantStatus: string): ProfileTenantMembership => ({ tenantId, tenantStatus, tenantName: tenantId, tenantSlug: tenantId, role: 'Member', createdAtUtc: '' });
const fixture = [membership('one', 'Active'), membership('two', 'active'), membership('inactive', 'Inactive')];
ok(activeMemberships(fixture).map(item => item.tenantId).join('|') === 'one|two', 'Inactive memberships remain selectable');
ok(activeMembershipById(fixture, 'two')?.tenantId === 'two' && !activeMembershipById(fixture, 'inactive'), 'Workspace selection accepts an unauthorized value');
ok(workspace.includes("kind: 'reconcile'") && workspace.indexOf('getMe(session)') < workspace.indexOf('getCurrentTenant(tenantSession)'), 'Shared workspace resolution is not fail closed');
ok(backend.includes('const loadAssistedAccessStatus = cache(') && backend.includes('JSON.stringify(session)'), 'Assisted status is not deduplicated across the server layout/page render');
ok(reconcile.includes('sanitizeReturnTo') && reconcile.includes('saveSelectedTenant') && reconcile.includes('activeMembershipById'), 'Stale workspace reconciliation is unsafe');
ok(action.lastIndexOf('getCurrentTenant(candidate)') < action.lastIndexOf('saveSelectedTenant') && action.includes("revalidatePath('/', 'layout')"), 'Workspace mutation precedes server validation or misses shared revalidation');
ok(shell.includes('<TenantSwitcher') && shell.includes('maskContent ? <LoadingState') && shell.includes('Loading the selected business…') && switcher.includes('Current business:') && switcher.includes('Switching business…'), 'Header business-switch ownership or pending content mask is missing');
for (const tenantShape of ['tenantMark', 'tenantText', 'tenantName', 'tenantRole', 'dropdownEyebrow', 'tenantMenuItem', 'menuTenantMark', 'menuTenantRole', 'menuCheck']) ok(switcher.includes(`styles.${tenantShape}`), `Tenant switcher source composition is missing: ${tenantShape}`);
ok(switcher.includes('Business changed to') && switcher.includes("'Switch business'") && switcher.includes('>Switch business</li>') && !switcher.includes('Choose business') && switcher.includes('aria-live="assertive"') && switcher.includes('6000') && switcher.includes('closeText='), 'Business selector parity or feedback semantics are incomplete');
ok(loading.includes('LoadingState') && error.includes('ErrorState'), 'Route states are incomplete');
for (const assistedActionRule of ['loadAssistedAccessConsoleAction', 'loadAssistedAccessTargetsAction', "delete headers['Content-Type']", 'response.body.getReader()', 'reader.cancel()', 'loadAssistedAccessPresentationAction']) ok(action.includes(assistedActionRule), `Assisted server action contract is missing: ${assistedActionRule}`);
for (const assistedConsoleRule of ["'/support/assisted-access'", 'disabled={busy || !valid', 'reviewButton.current?.focus()', "setTenantKey('')", '<DialogFrame open={review}', 'onBlur={() => setTouched', 'The authorized list was refreshed', "assisted?.kind === 'active'", 'userId={assisted.actorId}']) ok(assistedConsole.includes(assistedConsoleRule), `Assisted console contract is missing: ${assistedConsoleRule}`);
ok(assistedConsole.indexOf('setConsoleData(null)') < assistedConsole.indexOf('loadAssistedAccessConsoleAction()'), 'Console reauthorization can expose stale chooser data');
for (const dialogRule of ["'calc(100vw - 32px)'", "'@media (max-width: 360px)'", 'closeDisabled', 'maxWidth={compact ? false', 'minHeight: 52']) ok(dialogFrame.includes(dialogRule), `Shared dialog contract is missing: ${dialogRule}`);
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
for (const gatewayTarget of ['href="/"', 'href={helpUrl}', 'minHeight: 44']) ok(gateway.includes(gatewayTarget), `Gateway link target contract is missing: ${gatewayTarget}`);
for (const gatewayTemplateRule of [
  "'@media (min-width: 1001px)': { gridTemplateColumns: 'minmax(0, 1fr) minmax(0, 1fr)' }",
  "minWidth: 0, width: '100%', maxWidth: 420",
  "fontSize: 26, fontWeight: 820, letterSpacing: '-.02em'",
  "height: 48, minHeight: 48, borderRadius: '12px'",
  "background: 'linear-gradient(160deg, var(--aura-brand) 0%, #3c1f8f 100%)'",
  "backgroundImage: 'radial-gradient(rgba(255,255,255,.22) 1px, transparent 1px)'",
  "const brandBullets = ['Credentials handled by hosted Identity', 'Authorization Code + PKCE', 'Server-owned tenant access', 'Role-aware workspace return']",
  'Secure access to the right workspace, from one screen.',
  'Credentials stay on the authorization server. Workspace access continues only after the secure flow completes.',
  'Authorization boundary',
  'data-account-gateway',
  "demoMode ? 'Published demo' : 'Hosted Identity'",
  "aria-label={demoMode ? 'Published demo mode' : 'Hosted Identity boundary'}",
  'useThemeMode()'
]) ok(gateway.includes(gatewayTemplateRule), `Gateway frozen-template contract is missing: ${gatewayTemplateRule}`);
for (const unsupportedGatewayClaim of ['Everything your front desk needs', 'Sell in seconds', 'Scheduling built in', 'Memberships & tips', 'Reports that make sense', 'testimonial']) {
  ok(!gateway.toLowerCase().includes(unsupportedGatewayClaim.toLowerCase()), `Gateway contains unsupported capability or testimonial copy: ${unsupportedGatewayClaim}`);
}
ok(dashboard.includes('demoMode={isDemoModeEnabled()}'), 'Gateway does not receive the server-owned published-demo state');
ok(rootLayout.includes('data-demo-banner') && rootLayout.includes("body:has(main[data-account-gateway]) &"), 'Gateway does not fit the published-demo disclosure into the template card');
for (const forbiddenGatewayBehavior of ['<form', 'type="password"', 'getSessionLookup', 'getCurrentTenant', '<Panel']) ok(!gateway.includes(forbiddenGatewayBehavior), `Gateway crossed its routing-only boundary: ${forbiddenGatewayBehavior}`);
