export interface BackendHeaderOptions {
  includeContentType?: boolean;
  accept?: 'application/json';
}

/** Applies transport-only options without changing any server-derived authority headers. */
export function applyBackendHeaderOptions(
  authorityHeaders: Readonly<Record<string, string>>,
  options: BackendHeaderOptions = {}
): Record<string, string> {
  const headers = { ...authorityHeaders };
  if (options.includeContentType === false) delete headers['Content-Type'];
  else headers['Content-Type'] = 'application/json';
  if (options.accept) headers.Accept = options.accept;
  return headers;
}
