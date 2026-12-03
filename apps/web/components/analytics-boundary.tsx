'use client';

import { Alert, Button, Stack } from '@mui/material';
import { usePathname } from 'next/navigation';
import { Component, useEffect, type ErrorInfo, type ReactNode } from 'react';
import type { PlatformRole } from '../lib/contracts';
import { useAssistedAccessPresentation } from './app-shell';
import {
  captureAnalyticsError,
  clearAnalyticsIdentity,
  initializeBrowserAnalytics,
  isProtectedAnalyticsPath,
  setAnalyticsIdentity
} from '../lib/analytics';

class AnalyticsErrorBoundary extends Component<{ children: ReactNode }, { failed: boolean }> {
  state = { failed: false };

  static getDerivedStateFromError() {
    return { failed: true };
  }

  componentDidCatch(error: Error, _info: ErrorInfo) {
    void captureAnalyticsError(error);
  }

  render() {
    if (!this.state.failed) return this.props.children;
    return (
      <Stack spacing={2} sx={{ m: 3 }}>
        <Alert severity="error">The page hit an unexpected client error.</Alert>
        <Button variant="outlined" onClick={() => this.setState({ failed: false })}>Try again</Button>
      </Stack>
    );
  }
}

export function AnalyticsBoundary({ children }: Readonly<{ children: ReactNode }>) {
  const pathname = usePathname();
  useEffect(() => {
    void initializeBrowserAnalytics();
    if (!isProtectedAnalyticsPath(pathname) && pathname !== '/support/assisted-access') void clearAnalyticsIdentity();
  }, [pathname]);
  return <AnalyticsErrorBoundary>{children}</AnalyticsErrorBoundary>;
}

export function AnalyticsIdentity({
  userId,
  tenantId,
  platformRole
}: Readonly<{ userId: string; tenantId?: string; platformRole: PlatformRole }>) {
  const assisted = Boolean(useAssistedAccessPresentation());
  useEffect(() => {
    void setAnalyticsIdentity(userId, assisted ? undefined : tenantId, platformRole);
    return () => { if (!assisted) void clearAnalyticsIdentity(); };
  }, [assisted, platformRole, tenantId, userId]);
  return null;
}
