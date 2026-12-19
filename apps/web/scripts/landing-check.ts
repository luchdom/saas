import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const page = readFileSync(new URL('../app/page.tsx', import.meta.url), 'utf8');
const dashboard = readFileSync(new URL('../app/(workspace)/sell/page.tsx', import.meta.url), 'utf8');
const authRoute = readFileSync(new URL('../app/auth/[action]/route.ts', import.meta.url), 'utf8');

assert.equal((page.match(/<h1[ >]/g) ?? []).length, 1);
assert.match(page, /<main data-landing-page>/);
assert.match(page, /The point of sale your team.*actually likes using\./);
assert.match(page, /href=\{signInUrl\}[^>]*>Sign in/);
assert.match(page, /href=\{registerUrl\}[^>]*>Create an account/);
assert.match(page, /\/auth\/login\?returnTo=\/sell/);
assert.match(page, /\/auth\/register\?returnTo=\/sell/);
assert.doesNotMatch(page, /Open your retail workspace|Enter your workspace|\b(?:getSession|getSessionLookup|getOidcSession|getDevelopmentSession|cookies|fetch)\s*\(/);
assert.match(dashboard, /if \(!lookup\.session\) \{\s*if \(lookup\.stale\) redirect\('\/auth\/recover'\);[\s\S]*?redirect\([^\n]* : '\/'\);\s*}/);
assert.match(authRoute, /new URL\('\/\?auth=session_ended'/);
assert.match(authRoute, /new URL\('\/\?auth=signin_failed'/);
