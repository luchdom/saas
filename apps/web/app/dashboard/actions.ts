'use server';

import { revalidatePath } from 'next/cache';
import { redirect } from 'next/navigation';
import { completeTask, createTask, deleteTask, getMe, updateTask } from '../../lib/backend';
import { getSession, saveSelectedTenant, type WebSession } from '../../lib/session';

async function requireSession(): Promise<WebSession> {
  const session = await getSession();
  if (!session) {
    redirect('/auth/login?returnTo=/dashboard');
  }

  return session;
}

async function requireTenantSession(): Promise<WebSession & { tenantId: string }> {
  const session = await requireSession();
  if (session.tenantId) {
    return { ...session, tenantId: session.tenantId };
  }

  const profile = await getMe(session);
  const tenantId = profile.memberships[0]?.tenantId;
  if (!tenantId) {
    throw new Error('The signed-in account does not have an active tenant membership.');
  }

  return { ...session, tenantId };
}

export async function createTaskAction(formData: FormData) {
  const title = `${formData.get('title') ?? ''}`.trim();
  const description = `${formData.get('description') ?? ''}`.trim();

  if (!title) {
    return;
  }

  await createTask(await requireTenantSession(), title, description);

  revalidatePath('/dashboard');
}

export async function completeTaskAction(formData: FormData) {
  const taskId = `${formData.get('taskId') ?? ''}`.trim();
  if (!taskId) {
    return;
  }

  await completeTask(await requireTenantSession(), taskId);

  revalidatePath('/dashboard');
}

export async function updateTaskAction(formData: FormData) {
  const taskId = `${formData.get('taskId') ?? ''}`.trim();
  const title = `${formData.get('title') ?? ''}`.trim();
  const description = `${formData.get('description') ?? ''}`.trim();
  if (!taskId || !title) {
    return;
  }

  await updateTask(await requireTenantSession(), taskId, title, description);

  revalidatePath('/dashboard');
}

export async function deleteTaskAction(formData: FormData) {
  const taskId = `${formData.get('taskId') ?? ''}`.trim();
  if (!taskId) {
    return;
  }

  await deleteTask(await requireTenantSession(), taskId);

  revalidatePath('/dashboard');
}

export async function updateTenantAction(formData: FormData) {
  const tenantId = `${formData.get('tenantId') ?? ''}`.trim();
  if (!tenantId) return;

  const session = await requireSession();
  const profile = await getMe(session);
  if (!profile.memberships.some(membership => membership.tenantId === tenantId)) {
    throw new Error('The requested tenant is not available to this account.');
  }

  await saveSelectedTenant(session, tenantId);
  revalidatePath('/dashboard');
}
