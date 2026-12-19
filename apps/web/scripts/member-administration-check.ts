import { readFileSync } from 'node:fs';
// @ts-ignore Node's type-stripping runtime requires the explicit TypeScript extension.
import { parseMemberAdministrationPage, validateMembershipMutationResponse } from '../lib/member-administration-contracts.ts';

const server = readFileSync('./lib/member-administration.ts', 'utf8');
const actions = readFileSync('./app/(workspace)/members/actions.ts', 'utf8');
const page = readFileSync('./app/(workspace)/members/page.tsx', 'utf8');
const client = readFileSync('./app/(workspace)/members/member-administration-client.tsx', 'utf8');
const styles = readFileSync('./app/(workspace)/members/members.module.css', 'utf8');
const shell = readFileSync('./components/app-shell.tsx', 'utf8');
const shellStyles = readFileSync('./components/app-shell.module.css', 'utf8');
const dialog = readFileSync('./components/ui/dialog-frame.tsx', 'utf8');
const dialogStyles = readFileSync('./components/ui/dialog-frame.module.css', 'utf8');

const ok = (value: unknown, message: string) => { if (!value) throw new Error(message); };
const membershipId = '4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202';
const tenantId = '7ee6af81-ddf0-4c17-a0cf-f98fa9202eb7';
const validPage = {
  items: [{
    membershipId,
    userId: 'synthetic-member',
    email: 'member@example.test',
    displayName: 'Synthetic Member',
    role: 'Member',
    status: 'Active',
    createdAtUtc: '2026-08-15T12:00:00Z',
    updatedAtUtc: '2026-08-15T12:00:00Z',
    version: 3
  }],
  page: 1,
  pageSize: 25,
  totalCount: 1
};

const parsed = parseMemberAdministrationPage(validPage);
ok(parsed?.items.length === 1 && parsed.items[0].displayName === 'Synthetic Member', 'Valid member page was rejected.');
ok(parsed && !('userId' in parsed.items[0]), 'Server-only account identifier crossed into the client view model.');
ok(!parseMemberAdministrationPage({ ...validPage, pageSize: 100 }), 'Unexpected page size was accepted.');
ok(!parseMemberAdministrationPage({ ...validPage, items: [{ ...validPage.items[0], userId: '<script>' }] }), 'Invalid internal identity was accepted.');
ok(!parseMemberAdministrationPage({ ...validPage, items: [{ ...validPage.items[0], role: 'Support' }] }), 'Platform role was accepted as a tenant role.');
ok(validateMembershipMutationResponse({ id: membershipId, tenantId, userId: 'synthetic-member', role: 'Member', status: 'Active', createdAtUtc: '2026-08-15T12:00:00Z', updatedAtUtc: '2026-08-15T12:00:00Z', version: 4 }, tenantId, membershipId), 'Valid mutation response was rejected.');
ok(!validateMembershipMutationResponse({ id: membershipId, tenantId: membershipId, userId: 'synthetic-member', role: 'Member', status: 'Active', createdAtUtc: '2026-08-15T12:00:00Z', updatedAtUtc: '2026-08-15T12:00:00Z', version: 4 }, tenantId, membershipId), 'Cross-tenant mutation response was accepted.');

for (const rule of [
  "if (lookup.session.mode === 'oidc' && lookup.session.assisted) return { kind: 'assisted' }",
  "if ('assisted' in workspace.profile) return { kind: 'assisted' }",
  "workspace.profile.platformRole !== 'User'",
  'activeMembershipById(workspace.memberships, workspace.session.tenantId)',
  "membership?.role === 'Owner' || membership?.role === 'Admin'",
  'const profile = await getMe(resolution.access.session)',
  "profile.platformRole !== 'User'",
  "headers['X-Tenant-Id'] !== access.session.tenantId",
  'createBackendHeaders(access.session, false)',
  "if (!init?.body) delete headers['Content-Type']",
  'validateMembershipMutationResponse(value, access.session.tenantId',
  "role: 'Member'",
  'expectedVersion: input.expectedVersion'
]) ok(server.includes(rule), `Trusted member boundary is missing: ${rule}`);

ok(!/export async function \w+Action\([^)]*tenantId/.test(actions), 'A member server action accepts a client-provided tenant identifier.');
for (const rule of [
  'reauthorizeMemberAdministration()',
  "if (!access || access.role !== 'Owner')",
  "return await reauthorizeMemberAdministration()",
  "return { outcome: 'forbidden' }",
  "return { outcome: 'unavailable' }"
]) ok(actions.includes(rule), `Server action authorization/privacy contract is missing: ${rule}`);
ok(!actions.includes('claimedRole') && !server.includes('claimedRole'), 'A client-claimed tenant role became mutation authority.');

ok(page.indexOf("resolution.kind === 'assisted'") < page.indexOf('loadMemberAdministrationPage('), 'Assisted access can start a roster fetch.');
ok(page.includes("redirect('/api/workspace/reconcile?returnTo=/members')"), 'Stale workspace reconciliation does not preserve the members route.');
ok(!client.includes('tenantId') && !client.includes('userId') && !client.includes('platformRole'), 'Client member surface consumes a raw authority identifier or platform role.');
for (const rule of [
  'Esta conta não pode ser adicionada a este negócio.',
  'Os membros foram alterados em outro lugar.',
  'Todo negócio ativo deve manter um Proprietário.',
  'actionTrigger.current?.focus()',
  "trigger?.isConnected",
  'aria-busy={loading || undefined}',
  '<table>',
  '<ul className={styles.mobileList}',
  'aria-label={`Ações para ${member.displayName}`}',
  'narrowActionOrder="source"'
]) ok(client.includes(rule), `Member interaction/accessibility contract is missing: ${rule}`);

for (const rule of [
  "const showMemberAdministrationEntry = !assisted && platformRole === 'User'",
  "currentMembership?.role === 'Owner' || currentMembership?.role === 'Admin'",
  'href="/members"',
  'Membros',
  'href="/support/assisted-access"'
]) ok(shell.includes(rule), `Contextual Members navigation contract is missing: ${rule}`);
ok(shell.indexOf('href="/members"') < shell.indexOf('href="/support/assisted-access"'), 'Members must precede Assisted access in contextual actions.');
ok(!shell.includes("{ label: 'Members'"), 'Account membership administration replaced a POS destination.');
for (const rule of [
  "{ label: 'Staff', href: '/staff'",
  'const canOpenStaff = peopleNavigation && showMemberAdministrationEntry',
  "if (destination.label === 'Staff' && !canOpenStaff) return null"
]) ok(shell.includes(rule), `Staff directory navigation contract is missing: ${rule}`);
ok(shell.match(/canOpenStaff=\{canOpenStaff\}/g)?.length === 2, 'Staff role gating must apply to desktop and mobile navigation.');
ok(shellStyles.includes(".operatorAction[aria-current='page']") && shellStyles.includes(".drawerOperatorActionButton[aria-current='page']"), 'Contextual action lacks current-page presentation.');

for (const rule of [
  'max-width: 1120px',
  '@media (max-width: 767px)',
  '@media (max-width: 700px)',
  '@media (max-width: 260px)',
  '@media (prefers-reduced-motion: reduce)',
  'min-height: 44px',
  'overflow-wrap: anywhere',
  'var(--aura-brand)',
  'var(--aura-danger)'
]) ok(styles.includes(rule), `Responsive/Aura member styling is missing: ${rule}`);
ok(!/#(?:[0-9a-f]{3}|[0-9a-f]{6})\b/i.test(styles), 'Member styles introduced a raw color literal.');
ok(dialog.includes("closeLabel = 'Close dialog'") && dialog.includes('data-stack-order={stackActions ? narrowActionOrder') &&
  dialogStyles.includes('.footer[data-stack-order]') && dialogStyles.includes('flex-direction: column;'), 'Shared dialog lacks localized close text or source-order narrow actions.');

console.log('Tenant member administration structural checks passed.');
