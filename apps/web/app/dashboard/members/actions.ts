'use server';

import { revalidatePath } from 'next/cache';
import {
  addMember,
  changeMemberRole,
  deactivateMember,
  isForbiddenMemberFailure,
  isTransientMemberFailure,
  isUnavailableAddFailure,
  loadMemberAdministrationPage,
  memberMutationFailure,
  reauthorizeMemberAdministration
} from '../../../lib/member-administration';
import {
  isMemberEmail,
  isMemberRole,
  isMemberStatus,
  type AddMemberResult,
  type LoadMembersResult,
  type MemberAdministrationQuery,
  type MemberRole,
  type MutateMemberResult
} from '../../../lib/member-administration-contracts';

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

function validQuery(input: MemberAdministrationQuery): boolean {
  const search = input.search.trim();
  return Number.isInteger(input.page) && input.page >= 1 && input.page <= 10_000 &&
    (search.length === 0 || search.length >= 2) && search.length <= 100 &&
    isMemberStatus(input.status);
}

function validMutationIdentity(membershipId: string, expectedVersion: number): boolean {
  return GUID.test(membershipId) && Number.isSafeInteger(expectedVersion) && expectedVersion >= 0;
}

export async function loadMembersAction(input: MemberAdministrationQuery): Promise<LoadMembersResult> {
  if (!validQuery(input)) return { outcome: 'retry' };
  try {
    const access = await reauthorizeMemberAdministration();
    if (!access) return { outcome: 'forbidden' };
    return { outcome: 'accepted', data: await loadMemberAdministrationPage(access, input) };
  } catch (error) {
    return { outcome: isForbiddenMemberFailure(error) ? 'forbidden' : 'retry' };
  }
}

export async function addMemberAction(email: string): Promise<AddMemberResult> {
  const normalized = email.trim();
  if (!isMemberEmail(normalized)) return { outcome: 'unavailable' };
  try {
    const access = await reauthorizeMemberAdministration();
    if (!access) return { outcome: 'forbidden' };
    await addMember(access, normalized);
    revalidatePath('/dashboard/members');
    return { outcome: 'accepted' };
  } catch (error) {
    if (isUnavailableAddFailure(error)) return { outcome: 'unavailable' };
    if (isForbiddenMemberFailure(error)) {
      try {
        return await reauthorizeMemberAdministration()
          ? { outcome: 'unavailable' }
          : { outcome: 'forbidden' };
      } catch {
        return { outcome: 'forbidden' };
      }
    }
    return { outcome: isTransientMemberFailure(error) ? 'retry' : 'unavailable' };
  }
}

export async function changeMemberRoleAction(input: {
  membershipId: string;
  expectedVersion: number;
  role: MemberRole;
}): Promise<MutateMemberResult> {
  if (!validMutationIdentity(input.membershipId, input.expectedVersion) || !isMemberRole(input.role)) {
    return { outcome: 'forbidden' };
  }
  try {
    const access = await reauthorizeMemberAdministration();
    if (!access || access.role !== 'Owner') return { outcome: 'forbidden' };
    await changeMemberRole(access, input);
    revalidatePath('/dashboard/members');
    return { outcome: 'accepted' };
  } catch (error) {
    const outcome = memberMutationFailure(error);
    if (outcome !== 'forbidden') return { outcome };
    try {
      return { outcome: await reauthorizeMemberAdministration() ? 'conflict' : 'forbidden' };
    } catch {
      return { outcome: 'forbidden' };
    }
  }
}

export async function deactivateMemberAction(input: {
  membershipId: string;
  expectedVersion: number;
}): Promise<MutateMemberResult> {
  if (!validMutationIdentity(input.membershipId, input.expectedVersion)) {
    return { outcome: 'forbidden' };
  }
  try {
    const access = await reauthorizeMemberAdministration();
    if (!access) return { outcome: 'forbidden' };
    await deactivateMember(access, input);
    revalidatePath('/dashboard/members');
    return { outcome: 'accepted' };
  } catch (error) {
    const outcome = memberMutationFailure(error);
    if (outcome !== 'forbidden') return { outcome };
    try {
      return { outcome: await reauthorizeMemberAdministration() ? 'conflict' : 'forbidden' };
    } catch {
      return { outcome: 'forbidden' };
    }
  }
}
