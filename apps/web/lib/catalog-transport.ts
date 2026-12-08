/** Above the maximum legal 24-item UTF-8/escaped catalog response, while still fail-closed. */
export const CATALOG_RESPONSE_LIMIT = 768 * 1024;

export async function cancelCatalogResponse(response: Pick<Response, 'body'>): Promise<void> {
  await response.body?.cancel();
}

export async function readBoundedCatalogJson(response: Pick<Response, 'headers' | 'body'>, limit = CATALOG_RESPONSE_LIMIT): Promise<unknown> {
  const length = Number(response.headers.get('content-length'));
  if (Number.isFinite(length) && length > limit) {
    await cancelCatalogResponse(response);
    throw new Error('Response exceeded the bounded transport limit.');
  }
  if (!response.body) throw new Error('Response body is missing.');
  const reader = response.body.getReader();
  const chunks: Uint8Array[] = [];
  let total = 0;
  while (true) {
    const { done, value } = await reader.read();
    if (done) break;
    total += value.byteLength;
    if (total > limit) {
      await reader.cancel();
      throw new Error('Response exceeded the bounded transport limit.');
    }
    chunks.push(value);
  }
  const result = new Uint8Array(total);
  let offset = 0;
  for (const chunk of chunks) {
    result.set(chunk, offset);
    offset += chunk.byteLength;
  }
  try {
    return JSON.parse(new TextDecoder().decode(result)) as unknown;
  } catch {
    throw new Error('Response was not JSON.');
  }
}
