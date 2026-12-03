import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const page = readFileSync(new URL('../app/page.tsx', import.meta.url), 'utf8');

assert.equal((page.match(/<h1[ >]/g) ?? []).length, 1);
assert.match(page, /href=\{signInUrl\}>Sign in/);
assert.match(page, /href=\{registerUrl\}>Create an account/);
assert.match(page, /\/auth\/login\?returnTo=\/dashboard/);
assert.match(page, /\/auth\/register\?returnTo=\/dashboard/);
assert.doesNotMatch(page, /\b(?:getSession|getOidcSession|getDevelopmentSession|cookies|fetch)\s*\(/);
