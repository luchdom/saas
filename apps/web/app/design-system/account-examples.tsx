'use client';

import { Button, Stack } from '@mui/material';
import { useState } from 'react';
import { AccountMenu } from '../../components/account-menu';
import { ProfileBusinesses, ProfilePreferences } from '../../components/profile-settings';
import type { ProfileTenantMembership } from '../../lib/contracts';

const businesses = [
  { tenantId: 'aura-centre', tenantName: 'Aura Centre', role: 'Owner' },
  { tenantId: 'aura-east', tenantName: 'Aura East', role: 'Admin' }
] satisfies Array<Pick<ProfileTenantMembership, 'tenantId' | 'tenantName' | 'role'>>;

export function AccountExamples() {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const [business, setBusiness] = useState(businesses[0].tenantId);
  const close = () => setAnchor(null);

  return (
    <Stack spacing={2}>
      <div>
        <Button
          variant="outlined"
          aria-haspopup="menu"
          aria-expanded={Boolean(anchor)}
          aria-controls={anchor ? 'account-menu' : undefined}
          onClick={event => setAnchor(event.currentTarget)}>
          Account options
        </Button>
        <AccountMenu anchor={anchor} accountName="Marina Souza" accountRole="User" onClose={close} onSignOut={close} profileHref="#account-preferences" />
      </div>
      <Stack id="account-preferences" direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ '& > section': { flex: 1 } }}>
        <ProfilePreferences />
        <ProfileBusinesses memberships={businesses} currentTenantId={business} onSwitch={setBusiness} />
      </Stack>
    </Stack>
  );
}
