'use client';

import { Avatar, Box, Button, Checkbox, Chip, FormControlLabel, IconButton, InputAdornment, MenuItem, Stack, Switch, Typography } from '@mui/material';
import type { SxProps, Theme } from '@mui/material/styles';
import { useState } from 'react';
import { AddIcon, ListIcon, SearchIcon, SellIcon } from '../../../components/pos-icons';
import { PosBadge, ProviderChip, QuantityStepper, TipSelector } from '../../../components/pos-primitives';
import sellStyles from '../../../components/sell-catalog.module.css';
import { Field } from '../../../components/ui/field';
import styles from '../catalogue.module.css';
import { Specimen } from './specimen';

const avatarColors = [
  ['Rose', 'rose'], ['Blue', 'blue'], ['Violet', 'violet'], ['Green', 'green'], ['Orange', 'orange']
] as const;

const avatarSpecimens = [
  ['AR', 'rose'], ['MC', 'blue'], ['JO', 'green'], ['PN', 'violet']
] as const;

const tabs = [
  ['Product', 'Products'], ['Service', 'Services'], ['Contract', 'Contracts'], ['GiftCard', 'Gift cards']
] as const;

const tipOptions = [
  { value: '15', label: '15%', detail: '$9.75' },
  { value: '20', label: '20%', detail: '$13.00' },
  { value: '25', label: '25%', detail: '$16.25' }
];

export function ActionExamples() {
  const [feedback, setFeedback] = useState('');
  const [segment, setSegment] = useState('Member');
  const [category, setCategory] = useState('Product');
  const [view, setView] = useState('Grid');
  const [quantity, setQuantity] = useState(2);
  const [tip, setTip] = useState<string | null>('20');

  return (
    <>
      <Specimen title="Buttons">
        <Button variant="contained" size="large" onClick={() => setFeedback('Charge action previewed.')}>Charge $124.50</Button>
        <Button variant="outlined" size="large" onClick={() => setFeedback('Action canceled.')}>Cancel</Button>
        <Button variant="contained" color="error" size="large" onClick={() => setFeedback('Delete action previewed.')}>Delete</Button>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setFeedback('Add staff action previewed.')}>Add staff</Button>
        <IconButton aria-label="Search fields" onClick={() => document.getElementById('catalogue-search')?.focus()}>
          <SearchIcon />
        </IconButton>
        <Button variant="outlined" disabled>Disabled</Button>
        <Button variant="contained" color="primary" loading loadingPosition="start" startIcon={<AddIcon />}>Saving</Button>
        <Typography className={styles.actionStatus} color="text.secondary" component="p" role="status">{feedback}</Typography>
      </Specimen>
      <Specimen title="Chips, tabs & segmented toggle">
        <Stack direction="row" flexWrap="wrap" gap={0.5} role="group" aria-label="Customer tags">
          {['Member', 'Regular', 'VIP'].map(label => (
            <ProviderChip key={label} label={label} selected={segment === label} onChange={() => setSegment(label)} />
          ))}
        </Stack>
        <div className={`${sellStyles.tabs} ${styles.catalogueTabs}`} role="group" aria-label="Catalog categories">
          {tabs.map(([type, label]) => (
            <button type="button" key={type} aria-pressed={type === category} data-type={type} onClick={() => setCategory(type)}>
              <span className={sellStyles.tabDot} aria-hidden="true" />{label}
            </button>
          ))}
        </div>
        <div className={sellStyles.viewToggle} role="group" aria-label="Catalog view">
          <button type="button" aria-label="Grid view" aria-pressed={view === 'Grid'} onClick={() => setView('Grid')}><SellIcon /></button>
          <button type="button" aria-label="List view" aria-pressed={view === 'List'} onClick={() => setView('List')}><ListIcon /></button>
        </div>
      </Specimen>
      <Specimen title="Quantity stepper & tip buttons">
        <QuantityStepper
          value={quantity}
          decrementLabel="Decrease example quantity"
          incrementLabel="Increase example quantity"
          decrementDisabled={quantity <= 1}
          onDecrement={() => setQuantity(current => current - 1)}
          onIncrement={() => setQuantity(current => current + 1)}
        />
        <Box sx={{ flex: '0 1 300px', minWidth: 0 }}>
          <TipSelector label="Example tip" options={tipOptions} value={tip} onChange={setTip} />
        </Box>
      </Specimen>
      <Specimen title="Badges & tags">
        <Chip size="small" color="primary" label="GIFT" />
        <PosBadge>RECURRING</PosBadge>
        <PosBadge tone="success">SERVICE</PosBadge>
        <PosBadge tone="warning">VIP</PosBadge>
        <Chip size="small" label="Member" />
      </Specimen>
      <Specimen title="Avatars">
        {avatarSpecimens.map(([initials, color]) => (
          <Avatar key={initials} sx={{ bgcolor: `var(--aura-business-${color})`, color: 'var(--aura-on-strong)', fontWeight: 750, fontSize: 15, width: 44, height: 44 }}>
            {initials}
          </Avatar>
        ))}
      </Specimen>
    </>
  );
}

export function FieldExamples() {
  const [email, setEmail] = useState('olivia@');
  const [note, setNote] = useState('');
  const [avatarColor, setAvatarColor] = useState('rose');
  const validEmail = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);

  return (
    <Specimen layout="column">
      <form className={styles.fieldGrid} autoComplete="off" onSubmit={event => event.preventDefault()}>
        <Field label="Full name" defaultValue="Olivia Bennett" autoComplete="off" fullWidth />
        <Field
          label="Email"
          type="email"
          autoComplete="off"
          value={email}
          onChange={event => setEmail(event.target.value)}
          error={!validEmail}
          helperText={validEmail ? 'Email format accepted.' : 'Enter an email address such as olivia@example.test.'}
          fullWidth
        />
        <Field
          id="catalogue-search"
          label="Search sample catalog"
          type="search"
          placeholder="Search by name"
          slotProps={{ input: { startAdornment: <InputAdornment position="start"><SearchIcon /></InputAdornment> } }}
          fullWidth
        />
        <Field label="Category" select defaultValue="products" hint="Choose a category for this item." fullWidth>
          <MenuItem value="products">Products</MenuItem>
          <MenuItem value="services">Services</MenuItem>
          <MenuItem value="gifts">Gift cards</MenuItem>
        </Field>
        <Field label="Sample password" type="password" hint="Use fictional data in this example." autoComplete="new-password" fullWidth />
        <Field
          label="Note"
          value={note}
          onChange={event => setNote(event.target.value)}
          helperText={`${note.length} / 80 characters`}
          slotProps={{ htmlInput: { maxLength: 80 } }}
          fullWidth
        />
        <div>
          <Typography fontWeight={650} id="avatar-color-label">Avatar color</Typography>
          <div className={styles.avatarColors} role="group" aria-labelledby="avatar-color-label">
            {avatarColors.map(([label, color]) => (
              <button
                key={color}
                type="button"
                aria-label={label}
                aria-pressed={avatarColor === color}
                style={{ background: `var(--aura-business-${color})` }}
                onClick={() => setAvatarColor(color)}
              />
            ))}
          </div>
        </div>
        <FormControlLabel control={<Checkbox defaultChecked />} label="Email receipt" />
      </form>
    </Specimen>
  );
}

const switchSx: SxProps<Theme> = {
  width: 50,
  height: 36,
  padding: '6px 4px',
  '& .MuiSwitch-switchBase': {
    p: '9px 7px',
    color: 'var(--aura-on-strong)',
    '&.Mui-checked': {
      transform: 'translateX(18px)',
      color: 'var(--aura-on-strong)',
      '& + .MuiSwitch-track': { bgcolor: 'primary.main', opacity: 1, borderColor: 'primary.main' }
    },
    '&.Mui-focusVisible .MuiSwitch-thumb': { outline: '2px solid var(--aura-brand)', outlineOffset: 4 }
  },
  '& .MuiSwitch-thumb': { width: 18, height: 18, boxShadow: 'var(--aura-shadow-small)' },
  '& .MuiSwitch-track': { bgcolor: 'background.surface3', opacity: 1, border: '1px solid var(--aura-border)', borderRadius: 99 }
};

export function SwitchExamples() {
  return (
    <>
      <Specimen title="Switch states">
        <FormControlLabel control={<Switch sx={switchSx} />} label="Initially off" labelPlacement="bottom" />
        <FormControlLabel control={<Switch defaultChecked sx={switchSx} />} label="Initially on" labelPlacement="bottom" />
        <FormControlLabel control={<Switch disabled sx={switchSx} />} label="Disabled" labelPlacement="bottom" />
      </Specimen>
      <Specimen title="Settings rows" layout="column">
        <div className={styles.settingsList}>
          <div className={styles.settingsRow}>
            <div>
              <label htmlFor="receipt-switch">Email receipt by default</label>
              <div id="receipt-switch-hint">Send a receipt automatically</div>
            </div>
            <Switch defaultChecked sx={switchSx} slotProps={{ input: { id: 'receipt-switch', 'aria-describedby': 'receipt-switch-hint' } }} />
          </div>
          <div className={styles.settingsRow}>
            <div>
              <label htmlFor="security-switch">Two-factor authentication</label>
              <div id="security-switch-hint">Add a second sign-in step</div>
            </div>
            <Switch sx={switchSx} slotProps={{ input: { id: 'security-switch', 'aria-describedby': 'security-switch-hint' } }} />
          </div>
        </div>
      </Specimen>
    </>
  );
}
