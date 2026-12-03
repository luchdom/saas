import { cookies } from 'next/headers';
import { NextResponse, type NextRequest } from 'next/server';
import { getMe } from '../../../../lib/backend';
import { activeMembershipById, activeMemberships } from '../../../../lib/contracts';
import { getAuthConfig, getSession, sanitizeReturnTo, saveSelectedTenant } from '../../../../lib/session';

export async function GET(request: NextRequest) {
  const returnTo = sanitizeReturnTo(request.nextUrl.searchParams.get('returnTo'));
  const webBaseUrl = getAuthConfig().webBaseUrl;
  const session = await getSession();
  if (!session) return NextResponse.redirect(new URL(`/auth/login?returnTo=${encodeURIComponent(returnTo)}`, webBaseUrl));
  const memberships = activeMemberships((await getMe(session)).memberships);
  let changed = false;
  if (memberships.length && !activeMembershipById(memberships, session.tenantId)) {
    await saveSelectedTenant(session, memberships[0].tenantId);
    changed = true;
  }
  const response = NextResponse.redirect(new URL(returnTo, webBaseUrl));
  if (changed) {
    const production = process.env.NODE_ENV === 'production';
    const name = `${production ? '__Host-' : ''}${session.mode === 'development' ? 'saas-development' : 'saas-access'}`;
    const selected = (await cookies()).get(name);
    if (!selected) throw new Error('Selected workspace session cookie was not created.');
    response.cookies.set(name, selected.value, { httpOnly: true, sameSite: 'lax', secure: production, path: '/', ...(session.mode === 'oidc' ? { expires: new Date(session.expiresAt * 1000) } : {}) });
  }
  return response;
}
