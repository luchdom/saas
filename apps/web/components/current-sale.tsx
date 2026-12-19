'use client';

import { Button, IconButton } from '@mui/material';
import { useEffect, useRef, type ReactNode } from 'react';
import { isLowStockMetadata, type CatalogItem } from '../lib/catalog-contracts';
import { saleMoney, saleUnits, tipPresets, tipPreview, type SaleCommand, type SaleTicket } from '../lib/sale-draft-contracts';
import { CatalogTile } from './catalog-tile';
import { ClientTagBadge } from './people/client-tag';
import { PersonAvatar } from './people/person-avatar';
import { CatalogIcon, CloseIcon, ParkedSaleIcon, ProfileIcon, ScheduleIcon, ShoppingBagIcon } from './pos-icons';
import { PosBadge, ProviderChip, QuantityStepper, TicketLine, TipSelector, ticketControlSize } from './pos-primitives';
import styles from './sell-catalog.module.css';

export type SalePickerTarget = { kind: 'client' } | { kind: 'tip' } | { kind: 'staff'; lineId: string };

function Chevron() {
  return <svg className={styles.customerChevron} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
    <path d="m9 5 7 7-7 7"/>
  </svg>;
}

export function SaleAmounts({ ticket, showTotal = false }: Readonly<{ ticket: SaleTicket; showTotal?: boolean }>) {
  const count = saleUnits(ticket);
  return <dl className={styles.saleAmounts}>
    <div><dt>Subtotal ({count} {count === 1 ? 'item' : 'items'})</dt><dd>{saleMoney(ticket.subtotal)}</dd></div>
    <div><dt>{ticket.pricesIncludeTax ? 'Tax included' : 'Tax'}</dt><dd>{saleMoney(ticket.tax)}</dd></div>
    {ticket.tip.amount > 0 ? <div className={styles.tipAmount}><dt>Tip</dt><dd>{saleMoney(ticket.tip.amount)}</dd></div> : null}
    {showTotal ? <div className={styles.saleTotal}><dt>Total</dt><dd>{saleMoney(ticket.total)}</dd></div> : null}
  </dl>;
}

export function CurrentSale({
  ticket, disabled = false, onCommand, onPick, onCustomTip, onReview, onClose,
  catalogMedia, feedback, blockedContent, headingRef
}: Readonly<{
  ticket: SaleTicket | null;
  disabled?: boolean;
  onCommand: (command: SaleCommand) => void;
  onPick: (target: SalePickerTarget) => void;
  onCustomTip: () => void;
  onReview: () => void;
  onClose?: () => void;
  catalogMedia?: ReadonlyMap<string, CatalogItem>;
  feedback?: ReactNode;
  blockedContent?: ReactNode;
  headingRef?: React.RefObject<HTMLHeadingElement | null>;
}>) {
  const customer = ticket?.customer;
  const count = saleUnits(ticket);
  const activeTip = ticket?.tip;
  const localHeading = useRef<HTMLHeadingElement>(null);
  const title = headingRef ?? localHeading;
  const lines = useRef<HTMLUListElement>(null);
  const removedControl = useRef<{ lineId: string; index: number } | null>(null);

  useEffect(() => {
    const removed = removedControl.current;
    if (removed && !ticket?.lines.some(line => line.id === removed.lineId)) {
      removedControl.current = null;
      if (document.activeElement !== document.body) return;
      const rows = lines.current?.children;
      const next = rows?.item(Math.min(removed.index, rows.length - 1));
      (next?.querySelector<HTMLButtonElement>('button:not(:disabled)') ?? title.current)?.focus();
    }
  }, [ticket, title]);

  function changeLine(command: SaleCommand, lineId: string, index: number, removes: boolean) {
    if (removes) removedControl.current = { lineId, index };
    onCommand(command);
  }

  const canClear = count > 0 || !!customer || (activeTip && activeTip.mode !== 'none');
  const customerLabel = customer ? `Change customer, ${customer.fullName}` : 'Add customer, Walk-in sale';
  return <aside className={styles.ticket} aria-label="Current Sale">
    <header className={styles.ticketHead}>
      <div className={styles.ticketTop}>
        <h2 ref={title} tabIndex={-1}>Current Sale <span className={styles.count}>{count}</span></h2>
        {!blockedContent ? <button className={styles.clearTicket} type="button" disabled={disabled || !canClear}
          onClick={() => onCommand({ kind: 'Clear' })}>Clear all</button> : null}
        {onClose ? <IconButton aria-label="Close current sale" onClick={onClose}><CloseIcon /></IconButton> : null}
      </div>
      {!blockedContent ? <button className={styles.customer} type="button" aria-haspopup="dialog"
        aria-label={customerLabel} disabled={disabled} onClick={() => onPick({ kind: 'client' })}>
        {customer ? <PersonAvatar fullName={customer.fullName} color={customer.avatarColor} kind="client" size={34} />
          : <span className={styles.customerAvatar}><ProfileIcon /></span>}
        <span className={styles.customerText}>
          <strong>{customer?.fullName ?? 'Add customer'}</strong>
          {customer ? <span>{customer.email ? <span>{customer.email}</span> : null}<ClientTagBadge tag={customer.tag} /></span>
            : <span>Walk-in sale</span>}
        </span>
        <Chevron />
      </button> : null}
      {feedback ? <div className={styles.peopleRetry}>{feedback}</div> : null}
    </header>
    {blockedContent ? <div className={styles.ticketScroll}>{blockedContent}</div> : ticket && count > 0 ? <>
      <div className={styles.ticketScroll}>
        <ul className={styles.ticketRows} aria-label="Sale items" ref={lines}>
          {ticket.lines.map((line, index) => {
            const item = catalogMedia?.get(line.catalogItemId);
            const service = line.type === 'Service';
            const name = service ? `${line.name}, line ${index + 1}` : line.name;
            const provider = line.provider;
            const increment = () => onCommand({ kind: 'ChangeQuantity', lineId: line.id, delta: 1 });
            const decrement = () => changeLine({ kind: 'ChangeQuantity', lineId: line.id, delta: -1 }, line.id, index, line.quantity === 1);
            const remove = <IconButton size="small" aria-label={`Remove ${name}`} disabled={disabled}
              sx={ticketControlSize}
              onClick={() => changeLine({ kind: 'RemoveLine', lineId: line.id }, line.id, index, true)}><CloseIcon /></IconButton>;
            return <li key={line.id}>
              <TicketLine title={line.name}
                thumbnail={item?.icon || item?.tileColor
                  ? <CatalogTile className={styles.thumbnail} type={line.type} icon={item.icon} color={item.tileColor} />
                  : <span className={styles.thumbnail} data-type={line.type}>{service ? <ScheduleIcon /> : <CatalogIcon />}</span>}
                metadata={line.available && isLowStockMetadata(item?.metadata) ? <span className={styles.lowStock}>{item?.metadata}</span> : item?.metadata}
                badge={<PosBadge>{line.type}</PosBadge>}
                amount={<span className={styles.money}>{saleMoney(line.total)}</span>}
                unavailable={!line.available} unavailableLabel="Item unavailable"
                provider={service ? <span className={styles.providerWrap}>
                  <ProviderChip dialog label={provider?.fullName ?? 'Assign staff'} selected={!!provider} disabled={disabled}
                    avatar={provider ? <PersonAvatar kind="staff" size={20} fullName={provider.fullName} color={provider.avatarColor} /> : undefined}
                    ariaLabel={provider ? `Change provider for ${name}, ${provider.fullName}` : `Assign provider for ${name}`}
                    onChange={() => onPick({ kind: 'staff', lineId: line.id })} />
                </span> : null}
                quantityControl={!service ? <QuantityStepper value={line.quantity}
                  decrementLabel={`Decrease quantity of ${name}`} incrementLabel={`Increase quantity of ${name}`}
                  onDecrement={decrement} onIncrement={increment} decrementDisabled={disabled}
                  incrementDisabled={disabled || !line.available} />
                  : <span className={styles.unitPrice}>{saleMoney(line.unitPrice)} each</span>}
                allowQuantityCorrection={!service}
                correction={remove} />
            </li>;
          })}
        </ul>
        <div className={styles.ticketDetails}>
          <div className={styles.tipHeading}>
            <h3>Add tip</h3>
            <button type="button" disabled={disabled} aria-pressed={activeTip?.mode === 'none'}
              onClick={() => onCommand({ kind: 'SetTip', tipMode: 'none', tipValue: 0 })}>No tip</button>
          </div>
          <TipSelector sale label="Tip percentage" value={activeTip?.mode === 'percent' ? String(activeTip.value) : null}
            options={tipPresets.map(value => ({ value: String(value), label: `${value}%`, detail: saleMoney(tipPreview(ticket, value)) }))}
            onChange={value => onCommand(value === null ? { kind: 'SetTip', tipMode: 'none', tipValue: 0 }
              : { kind: 'SetTip', tipMode: 'percent', tipValue: Number(value) })}
            disabled={disabled} />
          <Button fullWidth variant="outlined" color={activeTip?.mode === 'amount' ? 'success' : 'inherit'} aria-haspopup="dialog"
            aria-pressed={activeTip?.mode === 'amount'} disabled={disabled} onClick={onCustomTip}>
            {activeTip?.mode === 'amount' ? `Custom tip · ${saleMoney(activeTip.amount)}` : 'Custom amount'}
          </Button>
          {activeTip && activeTip.amount > 0 ? <div className={styles.tipRecipient}>
            <span>Tip goes to</span>
            <ProviderChip dialog label={activeTip.recipient?.fullName ?? 'Choose staff'} selected={!!activeTip.recipient}
              avatar={activeTip.recipient ? <PersonAvatar kind="staff" size={20} fullName={activeTip.recipient.fullName}
                color={activeTip.recipient.avatarColor} /> : undefined}
              ariaLabel={activeTip.recipient ? `Change tip recipient, ${activeTip.recipient.fullName}` : 'Choose tip recipient'}
              disabled={disabled} onChange={() => onPick({ kind: 'tip' })} />
          </div> : null}
          <SaleAmounts ticket={ticket} />
        </div>
      </div>
      <footer className={styles.ticketFoot}>
        <div className={styles.saleTotal}><span>Total</span><strong>{saleMoney(ticket.total)}</strong></div>
        <div className={styles.ticketActions}>
          <Button color="inherit" variant="outlined" startIcon={<ParkedSaleIcon />} disabled={disabled}
            onClick={() => onCommand({ kind: 'Park' })}>Park</Button>
          <Button variant="contained" disabled={disabled} aria-haspopup="dialog" onClick={onReview}>
            Charge <span className={styles.money}>{saleMoney(ticket.total)}</span>
          </Button>
        </div>
      </footer>
    </> : <div className={styles.ticketEmpty}>
      <span className={styles.bag}><ShoppingBagIcon /></span>
      <p><strong>No items yet</strong><span>Choose a product or service to start a sale.</span></p>
    </div>}
  </aside>;
}
