import { NextResponse } from 'next/server';
import {
  buildLogoutUrl,
  clearLoginTransaction,
  clearAssistedSession,
  clearSession,
  createLoginTransaction,
  exchangeAuthorizationCode,
  getAuthConfig,
  getOidcSession,
  getSession,
  getSessionLookup,
  loadLoginTransaction,
  sanitizeReturnTo,
  saveLoginTransaction,
  saveOidcSession,
  timingSafeEqualText,
  verifyIdToken
} from '../../../lib/session';
import { exitAssistedAccessAction, startAssistedAccessAction } from '../../workspace-actions';
import { AssistedAccessError, endAssistedAccess, getAssistedAccessStatus } from '../../../lib/backend';

type RouteContext = { params: Promise<{ action: string }> };

function failureRedirect(): NextResponse {
  return NextResponse.redirect(new URL('/?auth=signin_failed', getAuthConfig().webBaseUrl));
}

async function beginLogin(request: Request, accountPath?: '/Account/Register'): Promise<NextResponse> {
  const requestUrl = new URL(request.url);
  const returnToValues = requestUrl.searchParams.getAll('returnTo');
  const transaction = createLoginTransaction(returnToValues.length === 1 ? returnToValues[0] : null);
  await saveLoginTransaction(transaction);

  const config = getAuthConfig();
  const authorizeUrl = new URL('/connect/authorize', config.issuer);
  for (const [key, value] of Object.entries({
    client_id: config.clientId,
    redirect_uri: new URL('/auth/callback', config.webBaseUrl).toString(),
    response_type: 'code',
    scope: 'openid profile email tasks tenant',
    state: transaction.state,
    nonce: transaction.nonce,
    code_challenge: transaction.challenge,
    code_challenge_method: 'S256'
  })) authorizeUrl.searchParams.set(key, value);

  if (accountPath) {
    const accountUrl = new URL(accountPath, config.issuer);
    accountUrl.searchParams.set('returnUrl', `${authorizeUrl.pathname}${authorizeUrl.search}`);
    return NextResponse.redirect(accountUrl);
  }
  return NextResponse.redirect(authorizeUrl);
}

async function recoverSession(): Promise<NextResponse> {
  const lookup = await getSessionLookup();
  const { webBaseUrl } = getAuthConfig();
  if (!lookup.stale) return NextResponse.redirect(new URL(lookup.session ? '/sell' : '/', webBaseUrl));
  if (await getOidcSession()) {
    await clearAssistedSession();
    return NextResponse.redirect(new URL('/sell', webBaseUrl));
  }
  await clearSession();
  return NextResponse.redirect(new URL('/?auth=session_ended', webBaseUrl));
}

function sameOrigin(request: Request): boolean {
  const origin = request.headers.get('origin');
  const host = request.headers.get('host');
  if (!origin || !host) return false;
  try {
    const originUrl = new URL(origin);
    return originUrl.host === host
      && originUrl.protocol === new URL(request.url).protocol
      && originUrl.origin === getAuthConfig().webBaseUrl.origin;
  } catch { return false; }
}

async function assistedTransport(request: Request, action: string): Promise<NextResponse> {
  if (!sameOrigin(request)) return NextResponse.json({ error: 'Not found.' }, { status: 404 });
  if (action !== 'assisted') return NextResponse.json({ error: 'Not found.' }, { status: 404 });
  const result = request.method === 'POST' ? await startAssistedAccessAction(await request.formData()) : await exitAssistedAccessAction();
  return NextResponse.json({ outcome: result.outcome === 'accepted' ? 'accepted' : 'rejected' }, { status: result.outcome === 'retry' ? 503 : result.outcome === 'accepted' ? 200 : 400 });
}

async function recoverAssisted(): Promise<NextResponse> {
  const lookup = await getSessionLookup();
  if (lookup.session?.mode === 'oidc' && lookup.session.assisted) {
    try { await getAssistedAccessStatus(lookup.session); return NextResponse.redirect(new URL('/sell', getAuthConfig().webBaseUrl)); }
    catch (error) { if (error instanceof AssistedAccessError && error.kind === 'transient') return NextResponse.json({ error: 'Recovery unavailable.' }, { status: 503 }); }
  }
  await clearAssistedSession();
  return NextResponse.redirect(new URL('/support/assisted-access?assisted=recovered', getAuthConfig().webBaseUrl));
}

async function endCurrentAssisted(keepOnTransient = false): Promise<void> {
  const session = await getSession();
  if (session?.mode === 'oidc' && session.assisted) try { await endAssistedAccess(session); } catch (error) { if (keepOnTransient && error instanceof AssistedAccessError && error.kind === 'transient') throw error; }
}

async function completeLogin(request: Request): Promise<NextResponse> {
  let stage = 'authorization-response';
  const existing = await getSession();
  try {
    const params = new URL(request.url).searchParams;
    const errors = params.getAll('error');
    const codes = params.getAll('code');
    const states = params.getAll('state');
    if (errors.length !== 0 || codes.length !== 1 || states.length !== 1 || !codes[0] || !states[0]) {
      throw new Error('Invalid authorization response.');
    }

    stage = 'transaction';
    const transaction = await loadLoginTransaction();
    await clearLoginTransaction();
    if (!transaction || !timingSafeEqualText(states[0], transaction.state)) {
      throw new Error('Invalid authorization transaction.');
    }

    stage = 'token-exchange';
    const tokens = await exchangeAuthorizationCode(codes[0], transaction.verifier);
    stage = 'id-token-verification';
    const verifiedIdToken = await verifyIdToken(tokens.idToken, transaction.nonce);
    stage = 'session-persistence';
    await endCurrentAssisted(true);
    await saveOidcSession(tokens, verifiedIdToken);
    return NextResponse.redirect(new URL(sanitizeReturnTo(transaction.returnTo), getAuthConfig().webBaseUrl));
  } catch (error) {
    console.error(`OIDC callback failed during ${stage}.`);
    if (existing || error instanceof AssistedAccessError && error.kind === 'transient') return failureRedirect();
    await clearSession();
    return failureRedirect();
  }
}

async function completeLogout(): Promise<NextResponse> {
  const current = await getSession();
  const session = current?.mode === 'oidc' ? current : await getOidcSession();
  const logoutUrl = session ? buildLogoutUrl(session) : null;
  await endCurrentAssisted();
  await clearSession();
  return NextResponse.redirect(logoutUrl ?? new URL('/', getAuthConfig().webBaseUrl));
}

export async function GET(request: Request, context: RouteContext) {
  const { action } = await context.params;
  if (action === 'login') return beginLogin(request);
  if (action === 'register') return beginLogin(request, '/Account/Register');
  if (action === 'recover') return recoverSession();
  if (action === 'assisted-recover') return recoverAssisted();
  if (action === 'callback') return completeLogin(request);
  if (action === 'logout') return completeLogout();
  return NextResponse.json({ error: 'Not found.' }, { status: 404 });
}

export async function POST(request: Request, context: RouteContext) { return assistedTransport(request, (await context.params).action); }
export async function DELETE(request: Request, context: RouteContext) { return assistedTransport(request, (await context.params).action); }
