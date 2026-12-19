'use client';

import { useRouter } from 'next/navigation';
import { startTransition, useEffect } from 'react';
import { ErrorState } from '../../components/ui/error-state';
import { WorkspaceContent } from '../../components/workspace-content';
import { useWorkspaceShellScope } from '../../components/workspace-shell';
import { readWorkspaceScopeAction } from '../workspace-actions';

export default function WorkspaceError({ reset }: Readonly<{ reset: () => void }>) {
  const router = useRouter();
  const scope = useWorkspaceShellScope();

  useEffect(() => {
    if (!scope) return;
    let current = true;
    void readWorkspaceScopeAction().then(latest => {
      if (current && latest !== scope) router.refresh();
    }, () => {});
    return () => { current = false; };
  }, [router, scope]);

  const retry = () => startTransition(() => {
    router.refresh();
    reset();
  });

  return (
    <WorkspaceContent heading="Workspace unavailable" subheading="The workspace could not be loaded safely.">
      <ErrorState message="Try loading the workspace again. If the problem continues, sign out and retry." actionLabel="Try again" onAction={retry} />
    </WorkspaceContent>
  );
}
