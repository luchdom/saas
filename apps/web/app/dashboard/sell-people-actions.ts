'use server';

import { isPeopleQuery, isPersonId, type ClientChoice, type PeoplePage, type PeopleQuery, type PeopleResult, type StaffChoice } from '../../lib/people-contracts';
import {
  getClientChoice, getStaffChoice, loadClientChoices, loadStaffChoices, peopleFailure, requirePeopleWorkspace
} from '../../lib/people-directory';

type SellWorkspace = { tenantId: string; scope: string };
type PickerKind = 'client' | 'staff';
type PickerPage =
  | { kind: 'client'; page: PeoplePage<ClientChoice> }
  | { kind: 'staff'; page: PeoplePage<StaffChoice> };
export type SellPersonChoice =
  | { kind: 'client'; person: ClientChoice }
  | { kind: 'staff'; person: StaffChoice };

export async function loadSellPeopleChoices(
  context: SellWorkspace, kind: PickerKind, query: PeopleQuery
): Promise<PeopleResult<PickerPage>> {
  if ((kind !== 'client' && kind !== 'staff') || !isPeopleQuery(query)) return { outcome: 'invalid', fields: {} };
  try {
    const workspace = await requirePeopleWorkspace(context.tenantId, context.scope);
    return kind === 'client'
      ? { outcome: 'accepted', value: { kind, page: await loadClientChoices(workspace, query) } }
      : { outcome: 'accepted', value: { kind, page: await loadStaffChoices(workspace, query) } };
  } catch (error) {
    return peopleFailure(error);
  }
}

export async function selectSellPerson(
  context: SellWorkspace, kind: PickerKind, id: string
): Promise<PeopleResult<SellPersonChoice>> {
  if ((kind !== 'client' && kind !== 'staff') || !isPersonId(id)) return { outcome: 'missing' };
  try {
    const workspace = await requirePeopleWorkspace(context.tenantId, context.scope);
    return kind === 'client'
      ? { outcome: 'accepted', value: { kind, person: await getClientChoice(workspace, id) } }
      : { outcome: 'accepted', value: { kind, person: await getStaffChoice(workspace, id) } };
  } catch (error) {
    return peopleFailure(error);
  }
}

async function ifStillActive<T>(read: () => Promise<T>): Promise<T | null> {
  try {
    return await read();
  } catch (error) {
    if (peopleFailure(error).outcome === 'missing') return null;
    throw error;
  }
}

export async function revalidateSellPeople(
  context: SellWorkspace, clientId: string | null, providerId: string | null
): Promise<PeopleResult<{ client: ClientChoice | null; provider: StaffChoice | null }>> {
  if ((clientId !== null && !isPersonId(clientId)) || (providerId !== null && !isPersonId(providerId))) {
    return { outcome: 'invalid', fields: {} };
  }
  try {
    const workspace = await requirePeopleWorkspace(context.tenantId, context.scope);
    const [client, provider] = await Promise.all([
      clientId ? ifStillActive(() => getClientChoice(workspace, clientId)) : null,
      providerId ? ifStillActive(() => getStaffChoice(workspace, providerId)) : null
    ]);
    return { outcome: 'accepted', value: { client, provider } };
  } catch (error) {
    return peopleFailure(error);
  }
}
