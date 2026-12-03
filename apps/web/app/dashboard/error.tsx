'use client';

import { AppShell } from '../../components/app-shell';
import { ErrorState } from '../../components/ui/error-state';

export default function DashboardError() {
  return (
    <AppShell heading="Workspace unavailable" subheading="The workspace could not be loaded safely.">
      <ErrorState message="Try loading the workspace again. If the problem continues, sign out and retry." actionLabel="Try again" actionHref="/dashboard" />
    </AppShell>
  );
}
