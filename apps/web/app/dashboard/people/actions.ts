'use server';

import { revalidatePath } from 'next/cache';
import {
  isPeopleQuery, isPeopleRecord, isPeopleVersion, isPersonId, type PeoplePage, type PeopleQuery,
  type PeopleResult, type PeopleWrite, type PersonInput, type PersonKind, type PersonProfile
} from '../../../lib/people-contracts';
import {
  archivePersonProfile, loadPeopleDirectory, peopleFailure, peopleRoutes, requirePeopleWorkspace, savePersonProfile
} from '../../../lib/people-directory';

type ViewScope = { tenantId: string; scope: string };

function isKind(kind: unknown): kind is PersonKind {
  return kind === 'client' || kind === 'staff';
}

export async function loadPeopleDirectoryAction(context: ViewScope, kind: PersonKind, query: PeopleQuery): Promise<PeopleResult<PeoplePage<PersonProfile>>> {
  if (!isPeopleRecord(context) || !isKind(kind) || !isPeopleQuery(query)) return { outcome: 'invalid', fields: {} };
  try {
    const workspace = await requirePeopleWorkspace(context.tenantId, context.scope);
    return { outcome: 'accepted', value: await loadPeopleDirectory(workspace, kind, query) };
  } catch (error) {
    return peopleFailure(error);
  }
}

export async function savePersonProfileAction(context: ViewScope, kind: PersonKind, input: PersonInput, write: PeopleWrite): Promise<PeopleResult<PersonProfile>> {
  if (!isPeopleRecord(context) || !isKind(kind)) return { outcome: 'invalid', fields: {} };
  try {
    const workspace = await requirePeopleWorkspace(context.tenantId, context.scope);
    if (!isPeopleRecord(input) || !isPeopleRecord(write) ||
      ('requestId' in write ? !isPersonId(write.requestId) : !isPersonId(write.id) || !isPeopleVersion(write.expectedVersion))) {
      return { outcome: 'invalid', fields: {} };
    }
    const { fullName, email, phone, avatarColor } = input;
    const details = { fullName, email, phone, avatarColor };
    const entry = kind === 'client'
      ? 'tag' in input ? { ...details, tag: input.tag } : null
      : 'title' in input ? { ...details, title: input.title } : null;
    if (!entry) return { outcome: 'invalid', fields: {} };
    const person = await savePersonProfile(workspace, kind, entry, write);
    revalidatePath(peopleRoutes[kind]);
    revalidatePath('/dashboard');
    return { outcome: 'accepted', value: person };
  } catch (error) {
    return peopleFailure(error);
  }
}

export async function archivePersonProfileAction(context: ViewScope, kind: PersonKind, id: string, expectedVersion: number): Promise<PeopleResult<null>> {
  if (!isPeopleRecord(context) || !isKind(kind) || !isPersonId(id) || !isPeopleVersion(expectedVersion)) return { outcome: 'invalid', fields: {} };
  try {
    const workspace = await requirePeopleWorkspace(context.tenantId, context.scope);
    await archivePersonProfile(workspace, kind, id, expectedVersion);
    revalidatePath(peopleRoutes[kind]);
    revalidatePath('/dashboard');
    return { outcome: 'accepted', value: null };
  } catch (error) {
    return peopleFailure(error);
  }
}
