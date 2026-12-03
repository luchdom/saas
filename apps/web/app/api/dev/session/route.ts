import { NextResponse } from 'next/server';
import {
  clearDevelopmentSession,
  isDevelopmentSessionAdapterEnabled,
  saveDevelopmentSession
} from '../../../../lib/session';
import type { PlatformRole } from '../../../../lib/contracts';

const platformRoles = new Set<PlatformRole>(['User', 'Support', 'Admin']);
const tenantIdPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

function isSameOrigin(request: Request): boolean {
  const origin = request.headers.get('origin');
  const host = request.headers.get('host');
  if (!origin || !host) return false;
  try {
    const originUrl = new URL(origin);
    return originUrl.host === host && originUrl.protocol === new URL(request.url).protocol;
  } catch {
    return false;
  }
}

export async function POST(request: Request) {
  if (!isDevelopmentSessionAdapterEnabled()) {
    return NextResponse.json({ error: 'Not found.' }, { status: 404 });
  }
  if (!isSameOrigin(request)) return NextResponse.json({ error: 'Forbidden.' }, { status: 403 });

  const formData = await request.formData();
  const tenantId = `${formData.get('tenantId') ?? ''}`.trim();
  const userId = `${formData.get('userId') ?? ''}`.trim();
  const platformRole = `${formData.get('platformRole') ?? ''}`.trim() as PlatformRole;
  const requestedRedirect = `${formData.get('redirectTo') ?? '/dashboard'}`;
  const redirectTo = requestedRedirect.startsWith('/') && !requestedRedirect.startsWith('//')
    ? requestedRedirect
    : '/dashboard';

  const fieldErrors = {
    ...(userId.length === 0 || userId.length > 128 ? { userId: 'Enter a user ID.' } : {}),
    ...(!tenantIdPattern.test(tenantId) ? { tenantId: 'Enter a valid tenant ID.' } : {}),
    ...(!platformRoles.has(platformRole) ? { platformRole: 'Choose a supported platform role.' } : {})
  };
  if (Object.keys(fieldErrors).length > 0) {
    return NextResponse.json({ ok: false, fieldErrors }, { status: 400 });
  }

  await saveDevelopmentSession({
    tenantId,
    userId,
    platformRole
  });

  if (request.headers.get('accept')?.includes('application/json')) {
    return NextResponse.json({ ok: true, redirectTo });
  }
  return NextResponse.redirect(new URL(redirectTo, request.url), 303);
}

export async function DELETE(request: Request) {
  if (!isDevelopmentSessionAdapterEnabled()) {
    return NextResponse.json({ error: 'Not found.' }, { status: 404 });
  }
  if (!isSameOrigin(request)) return NextResponse.json({ error: 'Forbidden.' }, { status: 403 });

  await clearDevelopmentSession();
  return NextResponse.json({ ok: true });
}
