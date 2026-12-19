'use client';

import { usePathname, useRouter } from 'next/navigation';
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { updateWorkspaceAction } from '../app/workspace-actions';
import { AppShell, type AppShellChrome } from './app-shell';
import { WorkspaceContent, WorkspacePending, type WorkspaceContentProps } from './workspace-content';

const routeHeadings = {
  '/sell': 'Sell',
  '/clients': 'Clients',
  '/staff': 'Staff',
  '/catalog': 'Catalog',
  '/members': 'Membros',
  '/profile': 'Profile'
};

export type WorkspaceRoute = keyof typeof routeHeadings;

export interface WorkspacePresentation {
  scope: string;
  chrome: AppShellChrome;
}

interface PagePresentation {
  route: WorkspaceRoute;
  heading: string;
  chrome?: AppShellChrome;
}

const WorkspaceShellContext = createContext<{
  scope: string;
  publish: (page: PagePresentation) => void;
} | null>(null);

export function useWorkspaceShellScope() {
  return useContext(WorkspaceShellContext)?.scope;
}

export function WorkspaceShell({ initial, children }: Readonly<{ initial: WorkspacePresentation; children: React.ReactNode }>) {
  const pathname = usePathname();
  const [view, setView] = useState<{ initial: WorkspacePresentation; page: PagePresentation }>();
  const publish = useCallback((page: PagePresentation) => setView({ initial, page }), [initial]);
  const context = useMemo(() => ({ scope: initial.scope, publish }), [initial.scope, publish]);

  // A layout refresh supplies the authoritative presentation before the page publishes again.
  const page = view?.initial === initial ? view.page : undefined;
  const chrome = page?.chrome ?? initial.chrome;
  const heading = page?.route === pathname ? page.heading : routeHeadings[pathname as WorkspaceRoute] ?? 'Workspace';

  return (
    <WorkspaceShellContext.Provider value={context}>
      <AppShell
        {...chrome}
        heading={heading}
        updateWorkspaceAction={chrome.workspace ? updateWorkspaceAction : undefined}
        contentOutlet>
        {children}
      </AppShell>
    </WorkspaceShellContext.Provider>
  );
}

export function WorkspacePageContent({ route, scope, chrome, ...content }: WorkspaceContentProps & {
  route: WorkspaceRoute;
  scope: string;
  chrome?: AppShellChrome;
}) {
  const frame = useContext(WorkspaceShellContext);
  const pathname = usePathname();
  const router = useRouter();
  const refreshedScope = useRef<string | null>(null);
  const scopeChanged = Boolean(frame && frame.scope !== scope);

  useEffect(() => {
    if (!frame || pathname !== route) return;
    if (scopeChanged) {
      // The cookie can change in another tab while this layout stays mounted.
      if (refreshedScope.current !== scope) {
        refreshedScope.current = scope;
        router.refresh();
      }
      return;
    }
    refreshedScope.current = null;
    frame.publish({ route, heading: content.heading, chrome });
  }, [chrome, content.heading, frame, pathname, route, router, scope, scopeChanged]);

  if (scopeChanged) return <WorkspacePending />;
  if (frame) return <WorkspaceContent {...content} />;

  return <AppShell {...chrome} {...content} updateWorkspaceAction={chrome?.workspace ? updateWorkspaceAction : undefined} />;
}
