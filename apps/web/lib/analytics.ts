import type { CaptureResult, PostHogConfig } from 'posthog-js';
import type { PlatformRole } from './contracts';

const POSTHOG_US_HOST = 'https://us.i.posthog.com';
const SAFE_TAG = /^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$/;
const SAFE_ID = /^[A-Za-z0-9][A-Za-z0-9._:-]{0,127}$/;
const CONTEXT_KEYS = [
  'distinct_id', '$anon_distinct_id', '$device_id', '$session_id', '$window_id',
  '$lib', '$lib_version', 'environment', 'release', 'user_id', 'tenant_id', 'platform_role'
] as const;

export type AnalyticsConfig =
  | { enabled: false }
  | { enabled: true; projectToken: string; host: typeof POSTHOG_US_HOST; environment: string; release: string };

export interface AnalyticsSdk {
  init(projectToken: string, options: Partial<PostHogConfig>): unknown;
  register(properties: Record<string, string>): void;
  identify(distinctId: string): void;
  reset(): void;
  unregister(property: string): void;
  captureException(error: Error, properties?: Record<string, unknown>): void;
}

function safeTag(value: string | undefined, fallback: string) {
  const normalized = value?.trim();
  return normalized && SAFE_TAG.test(normalized) ? normalized : fallback;
}

function safeId(value: string | undefined) {
  const normalized = value?.trim();
  return normalized && SAFE_ID.test(normalized) ? normalized : undefined;
}

export function resolveAnalyticsConfig(values: {
  projectToken?: string;
  host?: string;
  environment?: string;
  release?: string;
}): AnalyticsConfig {
  const projectToken = values.projectToken?.trim();
  const host = values.host?.trim().replace(/\/$/, '');
  if (!projectToken || host !== POSTHOG_US_HOST) return { enabled: false };
  return {
    enabled: true,
    projectToken,
    host: POSTHOG_US_HOST,
    environment: safeTag(values.environment, 'unknown'),
    release: safeTag(values.release, 'unreleased')
  };
}

export function getPublicAnalyticsConfig() {
  return resolveAnalyticsConfig({
    projectToken: process.env.NEXT_PUBLIC_POSTHOG_PROJECT_TOKEN,
    host: process.env.NEXT_PUBLIC_POSTHOG_HOST,
    environment: process.env.NEXT_PUBLIC_POSTHOG_ENVIRONMENT,
    release: process.env.NEXT_PUBLIC_APP_RELEASE
  });
}

function isUrlKey(key: string) {
  return /(^|[_$])(url|href|src|action|referrer|pathname|search|hash|host)(_|$)/i.test(key);
}

function isSensitiveKey(key: string) {
  return /(password|authorization|cookie|token|header|body|form|email|slug|title|description|stack)/i.test(key);
}

function redactString(value: string) {
  if (/(bearer\s|password=|token=|authorization=|cookie=)/i.test(value)) return '[redacted]';
  return value
    .replace(/url\(\s*(['"]?)[^)'\"]+\1\s*\)/gi, 'url(about:blank)')
    .replace(/(?:https?:\/\/|blob:|data:)[^\s'"<>)]*/gi, 'about:blank')
    .replace(/(^|[\s('"=])(?:\/|\.\.?\/)[^\s'"<>)]*/g, '$1about:blank')
    .replace(/[^\s'"<>)]*\?[^\s'"<>)]*/g, 'about:blank');
}

function redactValue(value: unknown, key = ''): unknown {
  if (isUrlKey(key)) return 'about:blank';
  if (isSensitiveKey(key)) return '[redacted]';
  if (typeof value === 'string') return redactString(value);
  if (Array.isArray(value)) return value.map(item => redactValue(item));
  if (value && typeof value === 'object') {
    return Object.fromEntries(Object.entries(value).map(([childKey, child]) => [childKey, redactValue(child, childKey)]));
  }
  return value;
}

function safeContext(properties: Record<string, unknown>) {
  return Object.fromEntries(CONTEXT_KEYS.flatMap(key => {
    const value = properties[key];
    return typeof value === 'string' && value.length <= 128 ? [[key, value]] : [];
  }));
}

export function sanitizePostHogEvent(event: CaptureResult | null): CaptureResult | null {
  if (!event || !['$snapshot', '$identify', '$exception'].includes(event.event)) return null;
  if (event.event === '$snapshot') {
    return { ...event, properties: redactValue(event.properties) as CaptureResult['properties'] };
  }
  const context = safeContext(event.properties as Record<string, unknown>);
  if (event.event === '$identify') return { ...event, properties: context, $set: undefined, $set_once: undefined };
  return {
    ...event,
    properties: {
      ...context,
      error_boundary: 'root-client',
      $exception_list: [{ type: 'Error', value: 'Client application error', mechanism: { handled: true } }]
    },
    $set: undefined,
    $set_once: undefined
  };
}

export function buildPostHogOptions(config: Extract<AnalyticsConfig, { enabled: true }>): Partial<PostHogConfig> {
  return {
    api_host: config.host,
    defaults: '2026-05-30',
    persistence: 'memory',
    person_profiles: 'identified_only',
    autocapture: false,
    rageclick: false,
    capture_pageview: false,
    capture_pageleave: false,
    capture_dead_clicks: false,
    capture_exceptions: false,
    capture_heatmaps: false,
    capture_performance: false,
    enable_recording_console_log: false,
    tracing_headers: [],
    disable_surveys: true,
    disable_surveys_automatic_display: true,
    disable_product_tours: true,
    disable_conversations: true,
    disable_web_experiments: true,
    advanced_disable_feature_flags: true,
    disable_capture_url_hashes: true,
    save_referrer: false,
    save_campaign_params: false,
    mask_all_element_attributes: true,
    mask_all_text: true,
    mask_personal_data_properties: true,
    respect_dnt: true,
    get_current_url: () => 'about:blank',
    session_recording: {
      maskAllInputs: true,
      maskTextSelector: '*',
      collectFonts: false,
      recordCrossOriginIframes: false,
      recordHeaders: false,
      recordBody: false,
      captureCanvas: { recordCanvas: false },
      maskCapturedNetworkRequestFn: () => null
    },
    before_send: sanitizePostHogEvent
  };
}

export function createAnalyticsClient(sdk: AnalyticsSdk, config: AnalyticsConfig) {
  let initialized = false;
  const base: Record<string, string> = config.enabled
    ? { environment: config.environment, release: config.release }
    : {};
  const initialize = () => {
    if (!config.enabled || initialized) return false;
    sdk.init(config.projectToken, buildPostHogOptions(config));
    initialized = true;
    sdk.register(base);
    return true;
  };
  const clearIdentity = () => {
    if (!initialized) return;
    sdk.reset();
    sdk.register(base);
    sdk.unregister('tenant_id');
  };
  return {
    initialize,
    clearIdentity,
    setIdentity(userId: string, tenantId: string | undefined, platformRole: PlatformRole) {
      if (!initialized) return;
      clearIdentity();
      const user = safeId(userId);
      const tenant = safeId(tenantId);
      if (!user) return;
      sdk.identify(user);
      sdk.register({
        user_id: user,
        platform_role: platformRole,
        ...(tenant ? { tenant_id: tenant } : {})
      });
      if (!tenant) sdk.unregister('tenant_id');
    },
    captureError(_error: unknown) {
      if (!initialized) return;
      sdk.captureException(new Error('Client application error'), { error_boundary: 'root-client' });
    }
  };
}

const workspaceAnalyticsPaths = new Set(['/sell', '/clients', '/staff', '/catalog', '/members', '/profile']);

export function isProtectedAnalyticsPath(pathname: string) {
  return workspaceAnalyticsPaths.has(pathname);
}

let browserClientPromise: Promise<ReturnType<typeof createAnalyticsClient> | null> | undefined;

export function initializeBrowserAnalytics() {
  browserClientPromise ??= (async () => {
    const config = getPublicAnalyticsConfig();
    if (!config.enabled) return null;
    try {
      const { default: posthog } = await import('posthog-js');
      const client = createAnalyticsClient(posthog, config);
      client.initialize();
      return client;
    } catch {
      return null;
    }
  })();
  return browserClientPromise;
}

export async function setAnalyticsIdentity(userId: string, tenantId: string | undefined, platformRole: PlatformRole) {
  (await initializeBrowserAnalytics())?.setIdentity(userId, tenantId, platformRole);
}

export async function clearAnalyticsIdentity() {
  (await initializeBrowserAnalytics())?.clearIdentity();
}

export async function captureAnalyticsError(error: unknown) {
  (await initializeBrowserAnalytics())?.captureError(error);
}
