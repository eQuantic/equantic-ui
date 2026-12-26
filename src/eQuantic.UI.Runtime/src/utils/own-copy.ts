/** `value`, which JSON carried, with every list and object in it made anew. */
export function ownCopy(value: unknown): unknown {
  if (Array.isArray(value)) return value.map(ownCopy);
  if (typeof value !== 'object' || value === null) return value;
  // Entries, not an assignment: a payload may name a member `__proto__`.
  return Object.fromEntries(Object.entries(value).map(([key, member]) => [key, ownCopy(member)]));
}
