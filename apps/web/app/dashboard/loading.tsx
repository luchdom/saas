import { AppShell } from '../../components/app-shell';
import { LoadingState } from '../../components/ui/loading-state';

export default function DashboardLoading() {
  return (
    <AppShell heading="Loading workspace" subheading="Checking your authorized merchant context.">
      <LoadingState label="Loading your workspace…" />
    </AppShell>
  );
}
