/** The member of a collection that has work to do where .NET reads its `Count`: a sorted set's, whose view counts again. */
export const READ_AS_A_COLLECTION = Symbol('readAsACollection');

/**
 * What .NET reads of a collection before it copies or counts it: its `Count`, as an `ICollection<T>`,
 * which is where a view counts again (#865). LINQ, `new List<T>(…)`, `new SortedSet<T>(…)` and a sorted
 * set's own operations ask it where .NET's do. Every LINQ operator reads its source through here, where
 * .NET's `First` or `Where` only walk it, and `AddRange` does not, where .NET's counts: a view's
 * `ExceptWith` after one of those may remove what .NET's would not, or keep what it would remove.
 *
 * It asks the collection and names no type, so a page that sorts nothing carries no sorted set (#3046).
 */
export function readAsACollection(source: unknown): void {
  (source as { [READ_AS_A_COLLECTION]?(): void } | null | undefined)?.[READ_AS_A_COLLECTION]?.();
}
