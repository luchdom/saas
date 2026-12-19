'use client';

import Link from 'next/link';
import { Menu, MenuItem } from '@mui/material';
import { personInitials } from '../lib/identity-presentation';
import { ProfileIcon } from './pos-icons';
import { SignOutMenuItem } from './sign-out-confirmation';
import styles from './app-shell.module.css';

export function AccountMenu({
  anchor, accountName, accountRole, onClose, onSignOut, profileHref = '/profile'
}: Readonly<{
  anchor: HTMLElement | null;
  accountName: string;
  accountRole: string;
  onClose: () => void;
  onSignOut: () => void;
  profileHref?: string;
}>) {
  return (
    <Menu
      id="account-menu"
      anchorEl={anchor}
      anchorOrigin={{ horizontal: 'right', vertical: 'bottom' }}
      transformOrigin={{ horizontal: 'right', vertical: 'top' }}
      open={Boolean(anchor)}
      onClose={onClose}
      slotProps={{
        paper: { className: `${styles.dropdownPaper} ${styles.accountMenuPaper}` },
        list: { className: styles.dropdownList, 'aria-label': 'Account options' }
      }}>
      <li className={styles.accountMenuHeader} role="presentation">
        <span className={styles.menuAvatar} aria-hidden="true">{personInitials(accountName)}</span>
        <span className={styles.accountMenuInfo}>
          <span className={styles.accountMenuName} title={accountName}>{accountName}</span>
          <span className={styles.accountMenuRole}>{accountRole}</span>
        </span>
      </li>
      <MenuItem className={styles.accountMenuItem} component={Link} href={profileHref} onClick={onClose}>
        <ProfileIcon aria-hidden="true" />
        Profile
      </MenuItem>
      <li className={styles.menuDivider} role="separator" />
      <SignOutMenuItem className={styles.accountMenuItem} dangerClassName={styles.accountMenuDanger} onRequestConfirmation={onSignOut} />
    </Menu>
  );
}
