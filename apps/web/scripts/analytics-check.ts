import assert from 'node:assert/strict';
import {
  buildPostHogOptions,
  createAnalyticsClient,
  isProtectedAnalyticsPath,
  resolveAnalyticsConfig,
  sanitizePostHogEvent,
  type AnalyticsSdk
// @ts-ignore Node's type-stripping runtime requires the explicit TypeScript extension.
} from '../lib/analytics.ts';

assert.deepEqual(resolveAnalyticsConfig({}), { enabled: false });
assert.deepEqual(resolveAnalyticsConfig({ projectToken: 'test' }), { enabled: false });
assert.deepEqual(resolveAnalyticsConfig({ host: 'https://us.i.posthog.com' }), { enabled: false });
assert.deepEqual(resolveAnalyticsConfig({ projectToken: 'test', host: 'https://attacker.example' }), { enabled: false });

const config = resolveAnalyticsConfig({
  projectToken: ['phc', 'contract'].join('_'),
  host: 'https://us.i.posthog.com/',
  environment: 'contract-test',
  release: 'sha.123'
});
assert.equal(config.enabled, true);
if (!config.enabled) process.exit(10);
const options = buildPostHogOptions(config);
assert.deepEqual({
  persistence: options.persistence,
  autocapture: options.autocapture,
  rageclick: options.rageclick,
  pageview: options.capture_pageview,
  pageleave: options.capture_pageleave,
  deadClicks: options.capture_dead_clicks,
  exceptions: options.capture_exceptions,
  heatmaps: options.capture_heatmaps,
  performance: options.capture_performance,
  console: options.enable_recording_console_log,
  tracing: options.tracing_headers,
  surveys: options.disable_surveys,
  conversations: options.disable_conversations,
  flags: options.advanced_disable_feature_flags
}, {
  persistence: 'memory', autocapture: false, rageclick: false, pageview: false, pageleave: false,
  deadClicks: false, exceptions: false, heatmaps: false, performance: false, console: false,
  tracing: [], surveys: true, conversations: true, flags: true
});
assert.equal(options.session_recording?.maskAllInputs, true);
assert.equal(options.session_recording?.maskTextSelector, '*');
assert.equal(options.session_recording?.maskCapturedNetworkRequestFn?.({} as never), null);

const snapshot = sanitizePostHogEvent({
  uuid: 'test',
  event: '$snapshot',
  properties: {
    href: 'https://example.test/?token=secret',
    nested: {
      name: 'div',
      password: 'secret',
      safe: 'ok',
      css: 'background:url(https://tenant.example/file?sig=secret); mask:url(/relative/private.png); blob:blob:private; data:data:text/plain,private'
    }
  }
});
const snapshotText = JSON.stringify(snapshot?.properties);
assert.equal(snapshotText.includes('tenant.example'), false);
assert.equal(snapshotText.includes('secret'), false);
assert.equal(snapshotText.includes('/relative/'), false);
assert.equal(snapshotText.includes('blob:private'), false);
assert.equal(snapshotText.includes('data:text'), false);
assert.equal(snapshotText.includes('"name":"div"'), true);
assert.equal(sanitizePostHogEvent({ uuid: 'test', event: 'journey_event', properties: {} }), null);
for (const path of ['/sell', '/clients', '/staff', '/catalog', '/members', '/profile']) {
  assert.equal(isProtectedAnalyticsPath(path), true, `${path} is a workspace page.`);
}
for (const path of ['/', '/clients-old', '/dashboard', '/dashboard/tasks', '/_not-found']) {
  assert.equal(isProtectedAnalyticsPath(path), false, `${path} is outside the workspace pages.`);
}

const calls: Array<{ name: string; args: unknown[] }> = [];
const sdk: AnalyticsSdk = {
  init: (...args) => calls.push({ name: 'init', args }),
  register: (...args) => calls.push({ name: 'register', args }),
  identify: (...args) => calls.push({ name: 'identify', args }),
  reset: (...args) => calls.push({ name: 'reset', args }),
  unregister: (...args) => calls.push({ name: 'unregister', args }),
  captureException: (...args) => calls.push({ name: 'captureException', args })
};
const client = createAnalyticsClient(sdk, config);
assert.equal(client.initialize(), true);
assert.equal(client.initialize(), false);
assert.equal(calls.filter(call => call.name === 'init').length, 1);
client.setIdentity('user-001', 'tenant-001', 'User');
client.setIdentity('user-002', undefined, 'Support');
assert.deepEqual(calls.filter(call => call.name === 'identify').map(call => call.args[0]), ['user-001', 'user-002']);
assert.ok(calls.some(call => call.name === 'unregister' && call.args[0] === 'tenant_id'));
assert.ok(calls.some(call => call.name === 'register' && JSON.stringify(call.args[0]) === JSON.stringify({ user_id: 'user-001', platform_role: 'User', tenant_id: 'tenant-001' })));
const identifyCount = calls.filter(call => call.name === 'identify').length;
client.setIdentity('unsafe user', 'tenant-003', 'Admin');
assert.equal(calls.filter(call => call.name === 'identify').length, identifyCount);
client.captureError(new Error('password=never-send-this'));
const captured = [...calls].reverse().find(call => call.name === 'captureException');
assert.equal((captured?.args[0] as Error).message, 'Client application error');
assert.deepEqual(captured?.args[1], { error_boundary: 'root-client' });
assert.equal(JSON.stringify(captured).includes('never-send-this'), false);
client.clearIdentity();
const disabledStart = calls.length;
const disabledClient = createAnalyticsClient(sdk, { enabled: false });
assert.equal(disabledClient.initialize(), false);
disabledClient.setIdentity('user-003', 'tenant-003', 'Admin');
disabledClient.captureError(new Error('never'));
disabledClient.clearIdentity();
assert.equal(calls.length, disabledStart);
