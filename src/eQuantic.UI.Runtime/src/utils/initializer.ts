/**
 * What a C# construction and a C# `with` do to a type whose init accessors decide what a member may hold (#2359).
 *
 * A twin's members are plain fields, so that a copy, a comparison and a hash read them as the record's own, and an
 * assignment to one runs nothing. A twin whose C# accessors refuse a value, or whose members take a number C# converts,
 * says so of itself in `$settle`: it turns each number into the value C#'s conversion makes and throws what the
 * accessors throw. No member of a C# type takes a name with a `$`.
 *
 * It is told what an initializer or a `with` sets, for an accessor that reads the members beside its own: C# runs it
 * only where its member is set, so a style by a table refuses another table and lets a size through.
 */
export interface Settled {
  $settle(set?: object): void;
}

/**
 * The end of such a twin's constructor. Its parameters pass the accessors first, as the C# constructor assigns them,
 * and what the object initializer sets passes them after: `new Text("a", headingLevel: 9) { HeadingLevel = 2 }` throws at
 * the 9, which the initializer would have replaced.
 */
export function initialize(twin: Settled, initializer?: object | null): void {
  twin.$settle();
  if (initializer == null) return;
  Object.assign(twin, initializer);
  twin.$settle(initializer);
}
