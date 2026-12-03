import { notFound } from 'next/navigation';
import { DevelopmentSessionAdapter } from '../../../components/development-session-adapter';
import { getSession, isDevelopmentSessionAdapterEnabled } from '../../../lib/session';
export default async function DevelopmentSessionPage() {
  if (!isDevelopmentSessionAdapterEnabled()) notFound();
  const session = await getSession();
  return (
    <DevelopmentSessionAdapter
      initialSession={session?.mode === 'development' ? session : null}
    />
  );
}
