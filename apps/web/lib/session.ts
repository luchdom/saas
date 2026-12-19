import {
  createCipheriv,
  createDecipheriv,
  createHash,
  randomBytes,
  timingSafeEqual
} from 'node:crypto';
import { deflateRawSync, inflateRawSync } from 'node:zlib';
import { cookies } from 'next/headers.js';
import { createRemoteJWKSet, jwtVerify, type JWTPayload } from 'jose';
import type { PlatformRole, SessionState } from './contracts';

const CLIENT_ID = 'saas-web';
const COOKIE_LIMIT = 3800;
const LOGIN_TTL_SECONDS = 10 * 60;
const TOKEN_RESPONSE_LIMIT = 64 * 1024;
const TOKEN_TIMEOUT_MS = 8_000;
const DEVELOPMENT_SECRET = 'saas-development-session-secret-not-for-production';

type CookieKind = 'access' | 'id-token' | 'development' | 'login' | 'assisted';
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
const INTERNAL_ID = /^[A-Za-z0-9._:@|+-]{1,128}$/;

interface AccessCookiePayload {
  v: 1;
  binding: string;
  accessToken: string;
  expiresAt: number;
  tenantId?: string;
}

interface IdTokenCookiePayload {
  v: 1;
  binding: string;
  userId: string;
  platformRole: PlatformRole;
  expiresAt: number;
  verified: true;
}

interface DevelopmentCookiePayload {
  v: 1;
  userId: string;
  tenantId?: string;
  platformRole: PlatformRole;
}

interface AssistedCookiePayload {
  v: 1;
  sessionId: string;
  tenantId: string;
  actorUserId: string;
  actorRole: Extract<PlatformRole, 'Support' | 'Admin'>;
  binding: string;
  expiresAt: number;
}

export interface AssistedSessionState extends Omit<AssistedCookiePayload, 'v'> {}

export interface LoginTransaction {
  verifier: string;
  state: string;
  nonce: string;
  returnTo: string;
  expiresAt: number;
}

export interface DevelopmentSession {
  mode: 'development';
  userId: string;
  tenantId?: string;
  platformRole: PlatformRole;
}

export interface OidcSession {
  mode: 'oidc';
  userId: string;
  tenantId?: string;
  platformRole: PlatformRole;
  accessToken: string;
  binding: string;
  expiresAt: number;
  verifiedIdToken: true;
  assisted?: AssistedSessionState;
}

export type WebSession = DevelopmentSession | OidcSession;

export interface SessionLookup {
  session: WebSession | null;
  stale: boolean;
}

export type DemoModeState = 'disabled' | 'enabled' | 'invalid';

export function parseDemoMode(value = process.env.SAAS_DEMO_MODE): DemoModeState {
  if (value === undefined || value.trim() === '' || value.trim().toLowerCase() === 'false') return 'disabled';
  if (value.trim().toLowerCase() === 'true') return 'enabled';
  return 'invalid';
}

export function isDemoModeEnabled(): boolean {
  return parseDemoMode() === 'enabled';
}

export function isDevelopmentSessionAdapterEnabled(): boolean {
  return process.env.NODE_ENV === 'development'
    && process.env.SAAS_ENABLE_DEVELOPMENT_SESSION_ADAPTER === 'true'
    && parseDemoMode() === 'disabled';
}

export interface OidcTokenSet {
  accessToken: string;
  idToken: string;
  expiresIn: number;
}

export interface VerifiedIdToken {
  raw: string;
  subject: string;
  expiresAt: number;
  platformRole: PlatformRole;
  payload: JWTPayload;
  verified: true;
}

export interface AuthConfig {
  issuer: URL;
  internalBaseUrl: URL;
  webBaseUrl: URL;
  clientId: typeof CLIENT_ID;
}

function readUrl(name: string, value: string): URL {
  let url: URL;
  try {
    url = new URL(value);
  } catch {
    throw new Error(`${name} must be an absolute HTTP(S) URL.`);
  }

  if (
    (url.protocol !== 'http:' && url.protocol !== 'https:') ||
    url.username ||
    url.password ||
    url.search ||
    url.hash
  ) {
    throw new Error(`${name} must be an absolute HTTP(S) URL without userinfo, query, or fragment.`);
  }

  if (!url.pathname.endsWith('/')) {
    url.pathname += '/';
  }
  return url;
}

function allowInsecureInternalHttp(): boolean {
  return process.env.SAAS_ALLOW_INSECURE_INTERNAL_HTTP === 'true';
}

function requireSecureUrl(name: string, url: URL, allowInternalOverride = false): URL {
  const loopback = url.hostname === '127.0.0.1' || url.hostname === 'localhost' || url.hostname === '[::1]';
  if (
    process.env.NODE_ENV === 'production' &&
    url.protocol !== 'https:' &&
    !loopback &&
    !(allowInternalOverride && allowInsecureInternalHttp())
  ) {
    throw new Error(`${name} must use HTTPS outside loopback development.`);
  }
  return url;
}

export function getAuthConfig(): AuthConfig {
  const production = process.env.NODE_ENV === 'production';
  if (production && (!process.env.SAAS_AUTH_ISSUER || !process.env.SAAS_AUTH_INTERNAL_BASE_URL || !process.env.SAAS_WEB_BASE_URL)) {
    throw new Error('Production authentication URLs must be configured explicitly.');
  }
  const issuer = requireSecureUrl('SAAS_AUTH_ISSUER', readUrl('SAAS_AUTH_ISSUER', process.env.SAAS_AUTH_ISSUER ?? 'http://127.0.0.1:5078/'));
  const internalBaseUrl = requireSecureUrl('SAAS_AUTH_INTERNAL_BASE_URL', readUrl(
    'SAAS_AUTH_INTERNAL_BASE_URL',
    process.env.SAAS_AUTH_INTERNAL_BASE_URL ?? process.env.SAAS_API_BASE_URL ?? issuer.toString()
  ), true);
  const webBaseUrl = requireSecureUrl('SAAS_WEB_BASE_URL', readUrl('SAAS_WEB_BASE_URL', process.env.SAAS_WEB_BASE_URL ?? 'http://127.0.0.1:3000/'));
  return { issuer, internalBaseUrl, webBaseUrl, clientId: CLIENT_ID };
}

export function getBackendBaseUrl(): string {
  const configured = process.env.SAAS_API_BASE_URL;
  if (process.env.NODE_ENV === 'production' && !configured) {
    throw new Error('SAAS_API_BASE_URL must be configured explicitly in production.');
  }
  return requireSecureUrl('SAAS_API_BASE_URL', readUrl('SAAS_API_BASE_URL', configured ?? 'http://127.0.0.1:5078/'), true)
    .toString().replace(/\/$/, '');
}

function sessionSecret(): string {
  const secret = process.env.SAAS_SESSION_SECRET;
  if (secret && secret.length >= 32) {
    return secret;
  }
  if (process.env.NODE_ENV === 'development') {
    return DEVELOPMENT_SECRET;
  }
  throw new Error('SAAS_SESSION_SECRET must be at least 32 characters.');
}

function cookieNames(production = process.env.NODE_ENV === 'production') {
  const prefix = production ? '__Host-' : '';
  return {
    access: `${prefix}saas-access`,
    idToken: `${prefix}saas-id-token`,
    development: `${prefix}saas-development`,
    login: `${prefix}saas-login`,
    assisted: `${prefix}saas-assisted`
  } as const;
}

function cookieName(kind: CookieKind): string {
  const names = cookieNames();
  if (kind === 'id-token') return names.idToken;
  return names[kind];
}

function aad(kind: CookieKind): Buffer {
  return Buffer.from(`saas-cookie:v1:${kind}:${cookieName(kind)}`, 'utf8');
}

function encryptionKey(): Buffer {
  return createHash('sha256').update(sessionSecret(), 'utf8').digest();
}

function encrypt(kind: CookieKind, payload: object): string {
  const iv = randomBytes(12);
  const cipher = createCipheriv('aes-256-gcm', encryptionKey(), iv);
  cipher.setAAD(aad(kind));
  const plaintext = deflateRawSync(Buffer.from(JSON.stringify(payload), 'utf8'));
  const ciphertext = Buffer.concat([cipher.update(plaintext), cipher.final()]);
  return Buffer.concat([iv, cipher.getAuthTag(), ciphertext]).toString('base64url');
}

function decrypt<T>(kind: CookieKind, encoded: string | undefined): T | null {
  if (!encoded || encoded.length > COOKIE_LIMIT) return null;
  try {
    const packed = Buffer.from(encoded, 'base64url');
    if (packed.length < 29) return null;
    const decipher = createDecipheriv('aes-256-gcm', encryptionKey(), packed.subarray(0, 12));
    decipher.setAAD(aad(kind));
    decipher.setAuthTag(packed.subarray(12, 28));
    const compressed = Buffer.concat([decipher.update(packed.subarray(28)), decipher.final()]);
    const plaintext = inflateRawSync(compressed, { maxOutputLength: 64 * 1024 }).toString('utf8');
    return JSON.parse(plaintext) as T;
  } catch {
    return null;
  }
}

function assertBoundedCookie(encoded: string): void {
  if (encoded.length > COOKIE_LIMIT) {
    throw new Error('Encrypted session cookie exceeds the supported size.');
  }
}

function cookieOptions(expiresAt?: number) {
  return {
    httpOnly: true,
    sameSite: 'lax' as const,
    secure: process.env.NODE_ENV === 'production',
    path: '/',
    ...(expiresAt ? { expires: new Date(expiresAt * 1000) } : {})
  };
}

function expiredCookieOptions(production = process.env.NODE_ENV === 'production') {
  return {
    httpOnly: true,
    sameSite: 'lax' as const,
    secure: production,
    path: '/',
    expires: new Date(0),
    maxAge: 0
  };
}

function isPlatformRole(value: unknown): value is PlatformRole {
  return value === 'User' || value === 'Support' || value === 'Admin';
}

function readPlatformRole(payload: JWTPayload): PlatformRole {
  const claim = payload.platform_role ?? payload.role;
  if (isPlatformRole(claim)) return claim;
  if (Array.isArray(claim)) {
    if (claim.includes('Admin')) return 'Admin';
    if (claim.includes('Support')) return 'Support';
  }
  return 'User';
}

function isAccessPayload(value: AccessCookiePayload | null): value is AccessCookiePayload {
  return Boolean(
    value &&
      value.v === 1 &&
      typeof value.binding === 'string' &&
      typeof value.accessToken === 'string' &&
      typeof value.expiresAt === 'number' &&
      (value.tenantId === undefined || typeof value.tenantId === 'string')
  );
}

function isIdPayload(value: IdTokenCookiePayload | null): value is IdTokenCookiePayload {
  return Boolean(
    value &&
      value.v === 1 &&
      value.verified === true &&
      typeof value.binding === 'string' &&
      typeof value.userId === 'string' &&
      isPlatformRole(value.platformRole) &&
      typeof value.expiresAt === 'number'
  );
}

function isDevelopmentPayload(value: DevelopmentCookiePayload | null): value is DevelopmentCookiePayload {
  return Boolean(
    value &&
      value.v === 1 &&
      typeof value.userId === 'string' &&
      (value.tenantId === undefined || typeof value.tenantId === 'string') &&
      isPlatformRole(value.platformRole)
  );
}

function isGuid(value: unknown): value is string {
  return typeof value === 'string' && GUID.test(value);
}

function isAssistedPayload(value: AssistedCookiePayload | null, actor: OidcSession): value is AssistedCookiePayload {
  const now = Math.floor(Date.now() / 1000);
  return Boolean(value && value.v === 1 && isGuid(value.sessionId) && isGuid(value.tenantId)
    && INTERNAL_ID.test(value.actorUserId) && (value.actorRole === 'Support' || value.actorRole === 'Admin')
    && typeof value.binding === 'string' && typeof value.expiresAt === 'number' && value.expiresAt > now
    && value.expiresAt <= actor.expiresAt && value.binding === actor.binding
    && value.actorUserId === actor.userId && value.actorRole === actor.platformRole);
}

export function sanitizeReturnTo(value: string | null | undefined, fallback = '/sell'): string {
  const candidate = value?.trim();
  if (!candidate || !candidate.startsWith('/') || candidate.startsWith('//') || candidate.includes('\\')) {
    return fallback;
  }
  try {
    const base = getAuthConfig().webBaseUrl;
    const resolved = new URL(candidate, base);
    if (resolved.origin !== base.origin) return fallback;
    return `${resolved.pathname}${resolved.search}${resolved.hash}`;
  } catch {
    return fallback;
  }
}

export function createLoginTransaction(returnTo?: string | null): LoginTransaction & { challenge: string } {
  const verifier = randomBytes(32).toString('base64url');
  return {
    verifier,
    challenge: createHash('sha256').update(verifier, 'ascii').digest('base64url'),
    state: randomBytes(32).toString('base64url'),
    nonce: randomBytes(32).toString('base64url'),
    returnTo: sanitizeReturnTo(returnTo),
    expiresAt: Math.floor(Date.now() / 1000) + LOGIN_TTL_SECONDS
  };
}

export async function saveLoginTransaction(transaction: LoginTransaction): Promise<void> {
  const encoded = encrypt('login', { v: 1, ...transaction });
  assertBoundedCookie(encoded);
  const store = await cookies();
  store.set(cookieName('login'), encoded, {
    ...cookieOptions(transaction.expiresAt),
    maxAge: LOGIN_TTL_SECONDS
  });
}

export async function loadLoginTransaction(): Promise<LoginTransaction | null> {
  const store = await cookies();
  const value = decrypt<LoginTransaction & { v?: number }>('login', store.get(cookieName('login'))?.value);
  if (
    !value ||
    value.v !== 1 ||
    typeof value.verifier !== 'string' ||
    typeof value.state !== 'string' ||
    typeof value.nonce !== 'string' ||
    typeof value.returnTo !== 'string' ||
    typeof value.expiresAt !== 'number' ||
    value.expiresAt <= Math.floor(Date.now() / 1000)
  ) {
    return null;
  }
  return value;
}

export async function clearLoginTransaction(): Promise<void> {
  const store = await cookies();
  store.set(cookieName('login'), '', expiredCookieOptions());
}

export function timingSafeEqualText(left: string, right: string): boolean {
  const leftBytes = Buffer.from(left, 'utf8');
  const rightBytes = Buffer.from(right, 'utf8');
  return leftBytes.length === rightBytes.length && timingSafeEqual(leftBytes, rightBytes);
}

async function readBoundedResponse(response: Response): Promise<string> {
  const contentLength = Number(response.headers.get('content-length'));
  if (Number.isFinite(contentLength) && contentLength > TOKEN_RESPONSE_LIMIT) {
    throw new Error('Token response was too large.');
  }
  if (!response.body) return '';

  const reader = response.body.getReader();
  const chunks: Uint8Array[] = [];
  let total = 0;
  while (true) {
    const { done, value } = await reader.read();
    if (done) break;
    total += value.byteLength;
    if (total > TOKEN_RESPONSE_LIMIT) {
      await reader.cancel();
      throw new Error('Token response was too large.');
    }
    chunks.push(value);
  }
  const joined = new Uint8Array(total);
  let offset = 0;
  for (const chunk of chunks) {
    joined.set(chunk, offset);
    offset += chunk.byteLength;
  }
  return new TextDecoder().decode(joined);
}

export async function exchangeAuthorizationCode(code: string, verifier: string): Promise<OidcTokenSet> {
  const config = getAuthConfig();
  const body = new URLSearchParams({
    grant_type: 'authorization_code',
    client_id: config.clientId,
    code,
    code_verifier: verifier,
    redirect_uri: new URL('/auth/callback', config.webBaseUrl).toString()
  });
  const response = await fetch(new URL('/connect/token', config.internalBaseUrl), {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body,
    cache: 'no-store',
    signal: AbortSignal.timeout(TOKEN_TIMEOUT_MS)
  });
  const text = await readBoundedResponse(response);
  if (!response.ok) throw new Error('Token exchange failed.');

  let value: unknown;
  try {
    value = JSON.parse(text);
  } catch {
    throw new Error('Token exchange returned an invalid response.');
  }
  if (!value || typeof value !== 'object') throw new Error('Token exchange returned an invalid response.');
  const token = value as Record<string, unknown>;
  const expiresIn = typeof token.expires_in === 'number' ? token.expires_in : Number(token.expires_in);
  if (
    typeof token.access_token !== 'string' ||
    !token.access_token ||
    typeof token.id_token !== 'string' ||
    !token.id_token ||
    !Number.isFinite(expiresIn) ||
    expiresIn <= 0
  ) {
    throw new Error('Token exchange returned an invalid response.');
  }
  return { accessToken: token.access_token, idToken: token.id_token, expiresIn };
}

const jwksByUrl = new Map<string, ReturnType<typeof createRemoteJWKSet>>();

export async function verifyIdToken(raw: string, expectedNonce: string): Promise<VerifiedIdToken> {
  const config = getAuthConfig();
  const jwksUrl = new URL('/.well-known/jwks', config.internalBaseUrl).toString();
  let jwks = jwksByUrl.get(jwksUrl);
  if (!jwks) {
    jwks = createRemoteJWKSet(new URL(jwksUrl), {
      timeoutDuration: TOKEN_TIMEOUT_MS,
      cooldownDuration: 30_000
    });
    jwksByUrl.set(jwksUrl, jwks);
  }
  const { payload } = await jwtVerify(raw, jwks, {
    issuer: config.issuer.toString(),
    audience: config.clientId,
    algorithms: ['RS256'],
    requiredClaims: ['sub', 'exp', 'nonce']
  });
  if (
    typeof payload.sub !== 'string' ||
    typeof payload.exp !== 'number' ||
    typeof payload.nonce !== 'string' ||
    !timingSafeEqualText(payload.nonce, expectedNonce)
  ) {
    throw new Error('ID token verification failed.');
  }
  return {
    raw,
    subject: payload.sub,
    expiresAt: payload.exp,
    platformRole: readPlatformRole(payload),
    payload,
    verified: true
  };
}

export async function saveOidcSession(tokens: OidcTokenSet, verified: VerifiedIdToken): Promise<OidcSession> {
  if (!verified.verified || verified.raw !== tokens.idToken) throw new Error('A verified ID token is required.');
  const now = Math.floor(Date.now() / 1000);
  const expiresAt = Math.min(now + Math.floor(tokens.expiresIn), verified.expiresAt);
  if (expiresAt <= now) throw new Error('The OIDC session is already expired.');

  const binding = randomBytes(32).toString('base64url');
  const access: AccessCookiePayload = {
    v: 1,
    binding,
    accessToken: tokens.accessToken,
    expiresAt
  };
  const id: IdTokenCookiePayload = {
    v: 1,
    binding,
    userId: verified.subject,
    platformRole: verified.platformRole,
    expiresAt,
    verified: true
  };
  const accessEncoded = encrypt('access', access);
  const idEncoded = encrypt('id-token', id);
  assertBoundedCookie(accessEncoded);
  assertBoundedCookie(idEncoded);

  const store = await cookies();
  store.set(cookieName('access'), accessEncoded, cookieOptions(expiresAt));
  store.set(cookieName('id-token'), idEncoded, cookieOptions(expiresAt));
  store.set(cookieName('development'), '', expiredCookieOptions());
  store.set(cookieName('assisted'), '', expiredCookieOptions());
  return {
    mode: 'oidc',
    userId: id.userId,
    platformRole: id.platformRole,
    accessToken: access.accessToken,
    binding,
    expiresAt,
    verifiedIdToken: true
  };
}

export async function saveDevelopmentSession(session: SessionState | DevelopmentSession): Promise<DevelopmentSession> {
  if (!isDevelopmentSessionAdapterEnabled()) {
    throw new Error('The Development Session Adapter is disabled.');
  }
  const result: DevelopmentSession = {
    mode: 'development',
    userId: session.userId,
    tenantId: session.tenantId,
    platformRole: session.platformRole
  };
  const encoded = encrypt('development', {
    v: 1,
    userId: result.userId,
    tenantId: result.tenantId,
    platformRole: result.platformRole
  } satisfies DevelopmentCookiePayload);
  assertBoundedCookie(encoded);
  const store = await cookies();
  store.set(cookieName('development'), encoded, cookieOptions());
  store.set(cookieName('assisted'), '', expiredCookieOptions());
  return result;
}

/** Compatibility alias for the development-only session route. */
export const saveSession = saveDevelopmentSession;

export function selectSessionCandidate(
  oidc: OidcSession | null,
  development: DevelopmentSession | null,
  developmentEnabled: boolean
): WebSession | null {
  if (developmentEnabled && development) return development;
  return oidc;
}

function decodeOidcSession(accessValue: string | undefined, idValue: string | undefined): OidcSession | null {
  const access = decrypt<AccessCookiePayload>('access', accessValue);
  const id = decrypt<IdTokenCookiePayload>('id-token', idValue);
  const now = Math.floor(Date.now() / 1000);
  return isAccessPayload(access) && isIdPayload(id) && access.binding === id.binding && access.expiresAt === id.expiresAt && access.expiresAt > now
    ? { mode: 'oidc', userId: id.userId, tenantId: access.tenantId, platformRole: id.platformRole, accessToken: access.accessToken, binding: access.binding, expiresAt: access.expiresAt, verifiedIdToken: true }
    : null;
}

export async function getOidcSession(): Promise<OidcSession | null> {
  const store = await cookies();
  return decodeOidcSession(store.get(cookieName('access'))?.value, store.get(cookieName('id-token'))?.value);
}

export async function getSessionLookup(): Promise<SessionLookup> {
  const store = await cookies();
  const accessValue = store.get(cookieName('access'))?.value;
  const idValue = store.get(cookieName('id-token'))?.value;
  const developmentValue = store.get(cookieName('development'))?.value;
  const assistedValue = store.get(cookieName('assisted'))?.value;
  const oidc = decodeOidcSession(accessValue, idValue);

  let development: DevelopmentSession | null = null;
  const developmentEnabled = isDevelopmentSessionAdapterEnabled();
  if (developmentEnabled) {
    const payload = decrypt<DevelopmentCookiePayload>(
      'development',
      developmentValue
    );
    if (isDevelopmentPayload(payload)) {
      development = {
          mode: 'development',
          userId: payload.userId,
          tenantId: payload.tenantId,
          platformRole: payload.platformRole
      };
    }
  }

  if (assistedValue) {
    const payload = oidc ? decrypt<AssistedCookiePayload>('assisted', assistedValue) : null;
    if (!oidc || !payload || !isAssistedPayload(payload, oidc) || developmentEnabled) {
      return { session: null, stale: true };
    }
    oidc.assisted = { sessionId: payload.sessionId, tenantId: payload.tenantId, actorUserId: payload.actorUserId, actorRole: payload.actorRole, binding: payload.binding, expiresAt: payload.expiresAt };
  }
  const session = selectSessionCandidate(oidc, development, developmentEnabled);
  return {
    session,
    stale: !session && Boolean(accessValue || idValue || developmentValue || assistedValue)
  };
}

export async function getSession(): Promise<WebSession | null> {
  return (await getSessionLookup()).session;
}

/** Bind temporary dashboard state to this authenticated workspace selection. */
export async function getWorkspaceScope(session: WebSession, actorId: string): Promise<string> {
  const store = await cookies();
  const value = store.get(cookieName(session.mode === 'oidc' ? 'access' : 'development'))?.value;
  if (!value) throw new Error('The workspace session is no longer available.');
  const assisted = session.mode === 'oidc' ? session.assisted : undefined;

  // A workspace switch replaces the encrypted cookie, including a switch back to the same shop.
  return createHash('sha256')
    .update(JSON.stringify([value, actorId, assisted?.tenantId ?? session.tenantId, assisted?.sessionId]))
    .digest('base64url');
}

export async function getSessionWorkspaceScope(session: WebSession | null): Promise<string> {
  return session ? getWorkspaceScope(session, session.userId) : 'signed-out';
}

export function withTenant<T extends WebSession>(session: T, tenantId: string): T {
  const normalized = tenantId.trim();
  if (!normalized) throw new Error('A tenant is required.');
  if (session.mode === 'oidc' && session.assisted && normalized !== session.assisted.tenantId) {
    throw new Error('Assisted access locks the current tenant.');
  }
  return { ...session, tenantId: normalized };
}

export async function saveSelectedTenant(session: WebSession, tenantId: string): Promise<WebSession> {
  if (session.mode === 'oidc' && session.assisted) throw new Error('Assisted access locks the current tenant.');
  const updated = withTenant(session, tenantId);
  if (updated.mode === 'development') return saveDevelopmentSession(updated);

  const access: AccessCookiePayload = {
    v: 1,
    binding: updated.binding,
    accessToken: updated.accessToken,
    expiresAt: updated.expiresAt,
    tenantId: updated.tenantId
  };
  const encoded = encrypt('access', access);
  assertBoundedCookie(encoded);
  const store = await cookies();
  store.set(cookieName('access'), encoded, cookieOptions(updated.expiresAt));
  return updated;
}

export function buildLogoutUrl(session: WebSession): string | null {
  if (session.mode !== 'oidc' || session.verifiedIdToken !== true || !session.binding) return null;
  const config = getAuthConfig();
  const url = new URL('/connect/logout', config.issuer);
  url.searchParams.set('client_id', config.clientId);
  url.searchParams.set('post_logout_redirect_uri', new URL('/', config.webBaseUrl).toString());
  return url.toString();
}

export async function clearDevelopmentSession(): Promise<void> {
  const store = await cookies();
  for (const production of [false, true]) {
    store.set(cookieNames(production).development, '', expiredCookieOptions(production));
  }
}

export async function saveAssistedSession(
  actor: OidcSession,
  state: Pick<AssistedSessionState, 'sessionId' | 'tenantId' | 'expiresAt'>
): Promise<OidcSession> {
  const expiresAt = Math.min(state.expiresAt, actor.expiresAt);
  if (actor.verifiedIdToken !== true || (actor.platformRole !== 'Support' && actor.platformRole !== 'Admin')
    || !isGuid(state.sessionId) || !isGuid(state.tenantId) || expiresAt <= Math.floor(Date.now() / 1000)) {
    throw new Error('Assisted access cannot be persisted.');
  }
  const payload: AssistedCookiePayload = { v: 1, ...state, expiresAt, actorUserId: actor.userId, actorRole: actor.platformRole, binding: actor.binding };
  const encoded = encrypt('assisted', payload);
  assertBoundedCookie(encoded);
  (await cookies()).set(cookieName('assisted'), encoded, cookieOptions(expiresAt));
  return { ...actor, tenantId: state.tenantId, assisted: { ...payload } };
}

export async function clearAssistedSession(): Promise<void> {
  const store = await cookies();
  for (const production of [false, true]) store.set(cookieNames(production).assisted, '', expiredCookieOptions(production));
}

/** Local harness-only encrypted OIDC fixture. It cannot run in production. */
export function createSyntheticOidcCookieFixture(input: { userId: string; platformRole: PlatformRole; accessToken: string; binding: string; expiresAt: number }) {
  if (process.env.NODE_ENV === 'production' || process.env.SAAS_TEST_SESSION_FIXTURES !== 'true' || !INTERNAL_ID.test(input.userId)) {
    throw new Error('Synthetic session fixtures are disabled.');
  }
  const access = encrypt('access', { v: 1, binding: input.binding, accessToken: input.accessToken, expiresAt: input.expiresAt } satisfies AccessCookiePayload);
  const id = encrypt('id-token', { v: 1, binding: input.binding, userId: input.userId, platformRole: input.platformRole, expiresAt: input.expiresAt, verified: true } satisfies IdTokenCookiePayload);
  assertBoundedCookie(access); assertBoundedCookie(id);
  return { access: { name: cookieName('access'), value: access }, idToken: { name: cookieName('id-token'), value: id } };
}

export async function clearSession(): Promise<void> {
  const store = await cookies();
  for (const production of [false, true]) {
    const names = cookieNames(production);
    store.set(names.access, '', expiredCookieOptions(production));
    store.set(names.idToken, '', expiredCookieOptions(production));
    store.set(names.development, '', expiredCookieOptions(production));
    store.set(names.login, '', expiredCookieOptions(production));
    store.set(names.assisted, '', expiredCookieOptions(production));
  }
}
