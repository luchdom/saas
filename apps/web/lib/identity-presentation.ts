export const businessColorTokens = ['violet', 'cyan', 'rose', 'green', 'orange', 'blue'] as const;

export type BusinessColorToken = (typeof businessColorTokens)[number];

export function businessColorToken(identity: string): BusinessColorToken {
  let hash = 2166136261;
  for (const character of identity.trim().normalize('NFKC').toLowerCase()) {
    hash ^= character.codePointAt(0) ?? 0;
    hash = Math.imul(hash, 16777619);
  }
  return businessColorTokens[(hash >>> 0) % businessColorTokens.length];
}

export function businessMark(name: string): string {
  return Array.from(name.trim())[0]?.toUpperCase() ?? 'B';
}

export function personInitials(name: string): string {
  const words = name.trim().split(/\s+/).filter(Boolean);
  if (!words.length) return 'A';
  if (words.length === 1) return Array.from(words[0]).slice(0, 2).join('').toUpperCase();
  return `${Array.from(words[0])[0] ?? ''}${Array.from(words.at(-1) ?? '')[0] ?? ''}`.toUpperCase();
}
