export const PEOPLE_PAGE_SIZE = 24;
export const PEOPLE_SEARCH_LIMIT = 160;
export const PEOPLE_EMAIL_LIMIT = 254;
export const clientTags = ['New', 'Regular', 'Member', 'VIP'] as const;
export type ClientTag = (typeof clientTags)[number];
export type PersonKind = 'client' | 'staff';
export const peopleRoutes = { client: '/clients', staff: '/staff' } as const;

export const personColors = {
  '#db2777': 'Pink',
  '#2563eb': 'Blue',
  '#7c3aed': 'Violet',
  '#16a34a': 'Green',
  '#d97706': 'Amber',
  '#0891b2': 'Cyan',
  '#e11d48': 'Rose',
  '#4f46e5': 'Indigo'
} as const;

export type PersonColor = keyof typeof personColors;

export function isPersonColor(value: unknown): value is PersonColor {
  return typeof value === 'string' && Object.hasOwn(personColors, value);
}

export function isClientTag(value: unknown): value is ClientTag {
  return clientTags.some(tag => tag === value);
}

type FullContact = { fullName: string; email: string | null; phone: string | null; avatarColor: PersonColor };
export type ClientInput = FullContact & { tag: ClientTag };
export type StaffInput = FullContact & { title: string | null };
export type PersonInput = ClientInput | StaffInput;
type RecordIdentity = { id: string; version: number };
export type ClientProfile = ClientInput & RecordIdentity;
export type StaffProfile = StaffInput & RecordIdentity;
export type PersonProfile = ClientProfile | StaffProfile;
export type ClientChoice = Pick<ClientProfile, 'id' | 'fullName' | 'email' | 'tag' | 'avatarColor'>;
export type StaffChoice = Pick<StaffProfile, 'id' | 'fullName' | 'title' | 'avatarColor'>;

export type PeopleQuery = { search: string; page: number };
export type PeoplePage<T> = { items: T[]; pagination: { page: number; pageSize: number; totalCount: number } };
export type PeopleWrite = { requestId: string } | { id: string; expectedVersion: number };
export type PeopleFailure =
  | { outcome: 'invalid'; fields: Record<string, string> }
  | { outcome: 'forbidden' | 'missing' | 'conflict' | 'retry' };

export type PeopleResult<T> = { outcome: 'accepted'; value: T } | PeopleFailure;

export function isPeopleRecord(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value);
}

export function isPersonId(value: unknown): value is string {
  return typeof value === 'string' && /^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/i.test(value) &&
    value !== '00000000-0000-0000-0000-000000000000';
}

export function isPeopleVersion(value: unknown): value is number {
  return typeof value === 'number' && Number.isSafeInteger(value) && value > 0;
}

export function isPeopleQuery(value: unknown): value is PeopleQuery {
  return isPeopleRecord(value) && typeof value.search === 'string' && value.search.length <= PEOPLE_SEARCH_LIMIT &&
    isPeopleVersion(value.page) && value.page <= 10_000;
}

function parseCore(value: unknown) {
  if (!isPeopleRecord(value) || !isPersonId(value.id) || typeof value.fullName !== 'string' ||
    !value.fullName.trim() || value.fullName.length > 160 || !isPersonColor(value.avatarColor)) return null;
  return { id: value.id, fullName: value.fullName, avatarColor: value.avatarColor };
}

function validOptional(value: unknown, length: number): value is string | null | undefined {
  return value == null || (typeof value === 'string' && value.length <= length);
}

export function parseClientChoice(value: unknown): ClientChoice | null {
  const person = parseCore(value);
  if (!person || !isPeopleRecord(value) || !isClientTag(value.tag) || !validOptional(value.email, PEOPLE_EMAIL_LIMIT)) return null;
  return { ...person, email: value.email || null, tag: value.tag };
}

export function parseStaffChoice(value: unknown): StaffChoice | null {
  const person = parseCore(value);
  if (!person || !isPeopleRecord(value) || !validOptional(value.title, 160)) return null;
  return { ...person, title: value.title || null };
}

export function parsePersonProfile(value: unknown, kind: PersonKind): PersonProfile | null {
  const choice = kind === 'client' ? parseClientChoice(value) : parseStaffChoice(value);
  if (!choice || !isPeopleRecord(value) || !isPeopleVersion(value.version) ||
    !validOptional(value.email, PEOPLE_EMAIL_LIMIT) || !validOptional(value.phone, 64)) return null;
  return { ...choice, email: value.email || null, phone: value.phone || null, version: value.version };
}

export function parsePeoplePage<T>(value: unknown, parse: (value: unknown) => T | null): PeoplePage<T> | null {
  if (!isPeopleRecord(value) || !Array.isArray(value.items) || value.items.length > PEOPLE_PAGE_SIZE ||
    !isPeopleRecord(value.pagination)) return null;
  const { page, pageSize, totalCount } = value.pagination;
  if (!isPeopleVersion(page) || page > 10_000 || pageSize !== PEOPLE_PAGE_SIZE || typeof totalCount !== 'number' ||
    !Number.isSafeInteger(totalCount) || totalCount < 0 || value.items.length > totalCount) return null;
  const items: T[] = [];
  for (const entry of value.items) {
    const item = parse(entry);
    if (item === null) return null;
    items.push(item);
  }
  return { items, pagination: { page, pageSize, totalCount } };
}
