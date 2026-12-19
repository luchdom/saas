'use client';

import { Avatar, Badge, Box, Button, Drawer, IconButton, ListItemIcon, Menu, MenuItem, Stack, Typography } from '@mui/material';
import { useEffect, useRef, useState } from 'react';
import type { WorkspaceActionState } from '../../workspace-actions';
import type { ProfileTenantMembership } from '../../../lib/contracts';
import { AddIcon, BellIcon, CatalogIcon, ChevronDownIcon, ClientsIcon, CloseIcon, ListIcon, LogoutIcon, MenuIcon, ParkedSaleIcon, ProfileIcon, RegisterIcon, ReportsIcon, ScheduleIcon, SellIcon, ShoppingBagIcon, StaffIcon } from '../../../components/pos-icons';
import { CatalogItem, EntityCard, ParkedTicketCard, PaymentMethodTile, PosBadge, PosRailDestination, QuantityStepper, TicketLine } from '../../../components/pos-primitives';
import shellStyles from '../../../components/app-shell.module.css';
import sellStyles from '../../../components/sell-catalog.module.css';
import { TenantSwitcher } from '../../../components/tenant-switcher';
import { ThemeModeToggle } from '../../../components/theme-mode-toggle';
import { DialogFrame } from '../../../components/ui/dialog-frame';
import { Panel } from '../../../components/ui/panel';
import styles from '../catalogue.module.css';
import { Specimen } from './specimen';

const catalog = [
  { id: 'shampoo', title: 'Repair Shampoo', type: 'Product', icon: '🧴', metadata: '24 in stock', amount: 3200 },
  { id: 'haircut', title: 'Haircut', type: 'Service', icon: '✂️', metadata: '45 min', amount: 6500 },
  { id: 'hair-oil', title: 'Argan Hair Oil', type: 'Product', icon: '💧', metadata: '8 in stock', amount: 4600 }
] as const;

const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });
const formatAmount = (minorUnits: number) => currency.format(minorUnits / 100);

function SampleItem({ item, variant, onSelect }: Readonly<{
  item: (typeof catalog)[number];
  variant: 'card' | 'row';
  onSelect?: () => void;
}>) {
  return (
    <CatalogItem
      variant={variant}
      title={item.title}
      price={formatAmount(item.amount)}
      metadata={item.metadata}
      image={<span aria-hidden="true" className={sellStyles.thumbnail} data-type={item.type} style={{ width: '100%', height: '100%' }}>{item.icon}</span>}
      action={onSelect ? <IconButton aria-label={`Add ${item.title}`} onClick={onSelect}><AddIcon /></IconButton> : undefined}
    />
  );
}

export function CardExamples() {
  const [dialogOpen, setDialogOpen] = useState(false);
  const [feedback, setFeedback] = useState('');
  const cancelButton = useRef<HTMLButtonElement>(null);
  const closeDialog = () => setDialogOpen(false);

  useEffect(() => {
    if (!dialogOpen) return;
    const frame = requestAnimationFrame(() => cancelButton.current?.focus());
    return () => cancelAnimationFrame(frame);
  }, [dialogOpen]);

  return (
    <>
      <Specimen title="Catalog tiles">
        {catalog.slice(0, 2).map(item => <SampleItem key={item.id} item={item} variant="card" />)}
      </Specimen>
      <Specimen title="Catalog row" layout="column">
        <SampleItem item={catalog[2]} variant="row" onSelect={() => setFeedback('Argan Hair Oil selected in the example.')} />
      </Specimen>
      <Specimen title="Staff and client cards">
        <Box className={styles.entityGrid}>
          <EntityCard
            title="Ava Reid"
            avatar="AR"
            subtitle="Senior stylist"
            metadata={<Typography color="text.secondary">ava@example.test</Typography>}
            status={<PosBadge tone="success">Active</PosBadge>}
          />
          <EntityCard
            title="Marcus Chen"
            avatar="MC"
            subtitle="Client"
            metadata={<Typography color="text.secondary">marcus@example.test</Typography>}
            status={<PosBadge>Member</PosBadge>}
          />
        </Box>
      </Specimen>
      <Specimen title="Confirmation dialog">
        <Button variant="outlined" onClick={() => setDialogOpen(true)}>Open delete confirmation</Button>
        <Typography component="p" color="text.secondary" className={styles.actionStatus} role="status">{feedback}</Typography>
      </Specimen>
      <DialogFrame
        open={dialogOpen}
        title="Delete client?"
        onClose={closeDialog}
        compact
        actions={
          <>
            <Button variant="outlined" ref={cancelButton} onClick={closeDialog}>Cancel</Button>
            <Button variant="contained" color="error" onClick={() => { setFeedback('Delete confirmed in the example.'); closeDialog(); }}>Delete</Button>
          </>
        }>
        <Typography>Remove Marcus Chen from this preview?</Typography>
      </DialogFrame>
    </>
  );
}

const workspaces: ProfileTenantMembership[] = [
  { tenantId: 'aura-downtown', tenantName: 'Aura Salon & Spa', tenantSlug: 'aura-downtown', tenantStatus: 'Active', role: 'Owner', createdAtUtc: '2025-01-01T00:00:00Z' },
  { tenantId: 'aura-riverside', tenantName: 'Aura Riverside', tenantSlug: 'aura-riverside', tenantStatus: 'Active', role: 'Admin', createdAtUtc: '2025-01-01T00:00:00Z' },
  { tenantId: 'bloom-midtown', tenantName: 'Bloom Beauty Bar', tenantSlug: 'bloom-midtown', tenantStatus: 'Active', role: 'Member', createdAtUtc: '2025-01-01T00:00:00Z' }
];

const destinations = [
  ['Sell', SellIcon], ['Schedule', ScheduleIcon], ['Clients', ClientsIcon],
  ['Staff', StaffIcon], ['Catalog', CatalogIcon], ['Reports', ReportsIcon]
] as const;

const accountMenuItems = [
  ['Profile', ProfileIcon],
  ['Preferences', ListIcon],
  ['Sign out', LogoutIcon]
] as const;

export function ShellExamples() {
  const [workspace, setWorkspace] = useState(workspaces[0]);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [accountAnchor, setAccountAnchor] = useState<HTMLElement | null>(null);
  const [feedback, setFeedback] = useState('');

  function openSell() {
    setFeedback('Sell selected in the preview.');
    setDrawerOpen(false);
  }

  async function changePreviewWorkspace(previous: WorkspaceActionState, values: FormData): Promise<WorkspaceActionState> {
    const next = workspaces.find(item => item.tenantId === values.get('tenantId'));
    const sequence = previous.sequence + 1;
    if (!next) return { outcome: 'rejected', sequence, message: 'Example business unavailable.' };
    setWorkspace(next);
    return { outcome: 'accepted', sequence, tenantId: next.tenantId };
  }

  const navDestinations = (mobile: boolean) => destinations.map(([label, Icon]) => (
    <PosRailDestination
      key={label}
      label={label}
      icon={<Icon />}
      className={mobile ? shellStyles.mobileDestination : shellStyles.railButton}
      current={label === 'Sell'}
      availability={label === 'Sell' ? 'available' : 'coming-soon'}
      onClick={label === 'Sell' ? openSell : undefined}
      mobile={mobile}
    />
  ));

  return (
    <>
      <Specimen title="Header, rail and menus" layout="flush">
        <div className={`${shellStyles.shell} ${styles.previewShell}`}>
          <nav className={shellStyles.rail} aria-label="POS navigation preview">
            <div className={shellStyles.logo} aria-hidden="true">A</div>
            <div className={shellStyles.destinationList}>{navDestinations(false)}</div>
            <div className={shellStyles.railSpacer} />
            <ThemeModeToggle />
          </nav>
          <div className={shellStyles.stage}>
            <TenantSwitcher
              memberships={workspaces}
              tenantId={workspace.tenantId}
              tenantName={workspace.tenantName}
              action={changePreviewWorkspace}>
              {({ control, feedback: workspaceFeedback }) => (
                <>
                  <header className={shellStyles.topbar}>
                    <div className={shellStyles.topbarStart}>
                      <button
                        className={shellStyles.mobileMenuButton}
                        type="button"
                        aria-label="Open POS navigation preview"
                        aria-haspopup="dialog"
                        aria-expanded={drawerOpen}
                        onClick={() => setDrawerOpen(true)}>
                        <MenuIcon />
                      </button>
                      {control}
                      <span className={shellStyles.topbarDivider} aria-hidden="true" />
                      <span className={shellStyles.viewLabel}>Sell</span>
                    </div>
                    <div className={shellStyles.topbarSpacer} />
                    <div className={shellStyles.topbarEnd}>
                      <button type="button" aria-label="Notification preview" className={shellStyles.notificationButton} onClick={() => setFeedback('No new sample notifications.')}>
                        <Badge color="error" variant="dot"><BellIcon /></Badge>
                      </button>
                      <span className={shellStyles.topbarDivider} aria-hidden="true" />
                      <button
                        type="button"
                        className={shellStyles.accountButton}
                        aria-label="Open account preview"
                        aria-haspopup="menu"
                        aria-expanded={Boolean(accountAnchor)}
                        onClick={event => setAccountAnchor(event.currentTarget)}>
                        <span className={shellStyles.accountAvatar} aria-hidden="true">JR</span>
                        <span className={shellStyles.accountName}>Jordan Rivera</span>
                        <ChevronDownIcon className={shellStyles.chevron} />
                      </button>
                    </div>
                  </header>
                  <div className={styles.previewContent}>
                    {workspaceFeedback}
                    <Typography variant="h2" component="h3">Workspace preview</Typography>
                    <Typography color="text.secondary">Try switching businesses or opening the account menu.</Typography>
                    <Typography color="text.secondary" role="status">{feedback}</Typography>
                  </div>
                </>
              )}
            </TenantSwitcher>
          </div>
        </div>
      </Specimen>
      <Menu
        open={Boolean(accountAnchor)}
        anchorEl={accountAnchor}
        onClose={() => setAccountAnchor(null)}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
        transformOrigin={{ vertical: 'top', horizontal: 'right' }}
        slotProps={{
          paper: { className: shellStyles.dropdownPaper },
          list: { className: shellStyles.dropdownList, 'aria-label': 'Sample account options' }
        }}>
        <li className={shellStyles.accountMenuHeader} role="presentation">
          <span className={shellStyles.menuAvatar} aria-hidden="true">JR</span>
          <span className={shellStyles.accountMenuInfo}>
            <span className={shellStyles.accountMenuName}>Jordan Rivera</span>
            <span className={shellStyles.accountMenuRole}>Owner</span>
          </span>
        </li>
        {accountMenuItems.map(([label, Icon]) => (
          <MenuItem
            key={label}
            className={shellStyles.accountMenuItem}
            onClick={() => { setFeedback(`${label} selected in the preview.`); setAccountAnchor(null); }}>
            <ListItemIcon><Icon /></ListItemIcon>{label}
          </MenuItem>
        ))}
      </Menu>
      <Drawer
        open={drawerOpen}
        onClose={() => setDrawerOpen(false)}
        slotProps={{ paper: { role: 'dialog', 'aria-modal': true, 'aria-labelledby': 'catalogue-pos-drawer', sx: { width: 'min(320px, calc(100% - 32px))' } } }}>
        <div className={shellStyles.drawerHeader}>
          <div className={shellStyles.drawerBrand} id="catalogue-pos-drawer">POS navigation preview</div>
          <button type="button" aria-label="Close POS navigation preview" className={shellStyles.drawerClose} onClick={() => setDrawerOpen(false)}><CloseIcon /></button>
        </div>
        <nav aria-label="Preview destinations" className={shellStyles.drawerBody}>
          <div className={shellStyles.mobileDestinationList}>{navDestinations(true)}</div>
          <div className={shellStyles.drawerTheme}><ThemeModeToggle variant="drawer" /></div>
        </nav>
      </Drawer>
      <Specimen title="Avatar sizes">
        {[[30, 'Header'], [38, 'Menu'], [48, 'Entity card'], [72, 'Profile hero']].map(([size, usage]) => (
          <Stack alignItems="center" spacing={0.5} key={usage}>
            <Avatar sx={{ height: size, width: size, bgcolor: 'var(--aura-business-violet)', color: 'var(--aura-on-strong)', fontWeight: 750, fontSize: Number(size) * 0.36 }}>JR</Avatar>
            <Typography variant="body2">{size}px · {usage}</Typography>
          </Stack>
        ))}
      </Specimen>
    </>
  );
}

type ItemId = (typeof catalog)[number]['id'];
const tenders = [
  { value: 'cash', label: 'Cash', detail: 'Cash tender example', icon: <RegisterIcon /> },
  { value: 'card', label: 'Card', detail: 'Demo only', icon: <CatalogIcon /> },
  { value: 'wallet', label: 'Tap / Wallet', detail: 'Demo only', icon: <SellIcon /> },
  { value: 'gift', label: 'Gift Balance', detail: 'Demo only', icon: <ShoppingBagIcon /> }
];

export function SaleExamples() {
  const [lines, setLines] = useState<Partial<Record<ItemId, number>>>({ shampoo: 2, haircut: 1 });
  const [tender, setTender] = useState('cash');
  const [preview, setPreview] = useState(false);
  const activeLines = catalog.filter(item => (lines[item.id] ?? 0) > 0);
  const total = activeLines.reduce((amount, item) => amount + (lines[item.id] ?? 0) * item.amount, 0);

  function changeQuantity(id: ItemId, delta: number) {
    setLines(current => ({ ...current, [id]: Math.max(0, (current[id] ?? 0) + delta) }));
    setPreview(false);
  }

  return (
    <>
      <p className={styles.description}>Try the basket, tender selector and parked sale with local sample items.</p>
      <Specimen title="Current sale" layout="column">
        <Box className={styles.saleGrid}>
          <Stack spacing={1}>
            {catalog.map(item => <SampleItem key={item.id} item={item} variant="row" onSelect={() => changeQuantity(item.id, 1)} />)}
          </Stack>
          <Panel title="Current sale" description="Walk-in sample">
            {activeLines.map(item => (
              <TicketLine
                key={item.id}
                title={item.title}
                metadata={formatAmount(item.amount)}
                amount={formatAmount(item.amount * (lines[item.id] ?? 0))}
                quantityControl={
                  <QuantityStepper
                    value={lines[item.id]}
                    decrementLabel={`Decrease ${item.title} quantity`}
                    incrementLabel={`Increase ${item.title} quantity`}
                    onDecrement={() => changeQuantity(item.id, -1)}
                    onIncrement={() => changeQuantity(item.id, 1)}
                  />
                }
              />
            ))}
            {activeLines.length === 0 ? <Typography color="text.secondary">No items in this sale.</Typography> : null}
            <Typography component="p" fontWeight={700} aria-live="polite">Total {formatAmount(total)}</Typography>
          </Panel>
        </Box>
      </Specimen>
      <Specimen title="Payment methods" layout="column">
        <div className={styles.tenderGrid} role="group" aria-label="Example payment methods">
          {tenders.map(method => (
            <PaymentMethodTile key={method.value} {...method} selected={tender === method.value} onChange={value => { setTender(value); setPreview(false); }} />
          ))}
        </div>
        <Box>
          <Button variant="contained" disabled={total === 0} onClick={() => setPreview(true)}>Preview tender</Button>
          {preview ? <Typography component="p" role="status" sx={{ mt: 1 }}>
            {tenders.find(method => method.value === tender)?.label} selected for the {formatAmount(total)} sample sale.
          </Typography> : null}
        </Box>
      </Specimen>
      <Specimen title="Parked sale">
        <ParkedTicketCard
          identifier="Sale A-008"
          ageOrStatus="Parked 4 minutes ago"
          amount={formatAmount(4600)}
          metadata="1 item · walk-in"
          actions={
            <Button variant="outlined" startIcon={<ParkedSaleIcon />} onClick={() => { setLines({ 'hair-oil': 1 }); setPreview(false); }}>
              Resume parked sample
            </Button>
          }
        />
      </Specimen>
    </>
  );
}
