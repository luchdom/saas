import { readFileSync } from 'node:fs';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { isPeopleQuery, parseClientChoice, parsePeoplePage, parsePersonProfile, parseStaffChoice, peopleRoutes } from '../lib/people-contracts.ts';

function check(value: unknown, message: string): asserts value {
  if (!value) throw new Error(message);
}

check(peopleRoutes.client === '/clients' && peopleRoutes.staff === '/staff',
  'The people directories must use their top-level URLs.');

const marker = { id: '11111111-1111-4111-8111-111111111121', fullName: 'Test Profile', avatarColor: '#2563eb' };
const client = { ...marker, tag: 'New', email: null, phone: '+55 11 90000-0000', version: 1 };
const staff = { ...marker, title: 'Service provider', email: 'staff@example.test', phone: '+55 11 90000-0000', version: 1 };
const clientChoice = parseClientChoice(client);
check(clientChoice?.tag === 'New' && !Object.hasOwn(clientChoice, 'phone') && !Object.hasOwn(clientChoice, 'version'),
  'Client picker must retain the label and exclude directory fields.');
const staffChoice = parseStaffChoice(staff);
check(staffChoice?.title === 'Service provider' && !Object.hasOwn(staffChoice, 'email') && !Object.hasOwn(staffChoice, 'phone'),
  'Provider picker must exclude staff contact details.');
check(parsePersonProfile(staff, 'staff')?.email === 'staff@example.test', 'The authorized Staff directory must show saved contacts.');
check(!parsePersonProfile({ ...client, version: 0 }, 'client') && !parseClientChoice({ ...client, tag: 'Owner' }),
  'Invalid versions and authorization roles must never appear as client tags.');
const others = { ...client, id: '11111111-1111-4111-8111-111111111122' };
const duplicateNames = parsePeoplePage({ items: [client, others], pagination: { page: 1, pageSize: 24, totalCount: 2 } }, parseClientChoice);
check(duplicateNames?.items.length === 2 && duplicateNames.items[0]?.id !== duplicateNames.items[1]?.id, 'Matching client names must remain separate.');
check(!isPeopleQuery({ search: 'a'.repeat(161), page: 1 }) && !isPeopleQuery({ search: '', page: 0 }), 'Picker queries must stay bounded.');

const salePicker = readFileSync(new URL('../components/sell-person-picker.tsx', import.meta.url), 'utf8');
const catalogue = readFileSync(new URL('../app/design-system/people-examples.tsx', import.meta.url), 'utf8');
check(salePicker.includes('<WalkInSaleChoice disabled={pending || saving} onSelect={onRemove}') &&
  catalogue.includes('<WalkInSaleChoice') && !salePicker.includes('Remove current customer'),
  'Use the shared walk-in choice in Sell and in the selected-customer catalogue example.');
