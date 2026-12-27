- **2026-12-26 · A value answers for itself**: the first slice of #2339
  ([#3044](https://github.com/eQuantic/equantic-ui/issues/3044)). The formatter, `ICollection<T>.Add`, the guards of an
  argument, a `Convert` of an `object`, an unboxing and the hydration of a field with no spec each tested what they were
  handed against every class of the runtime by name, so a page that wrote an `int` could not be served without the
  decimal, the dates, the calendar and the sorted collections. A class now carries what a helper asks of it, its text in a
  format, its sign, its .NET type, what adds to it and what restores it, under a symbol of `utils/protocols.ts`, which
  imports nothing, and a test on the set's metafile names the way from a helper to a type if one comes back. The
  formatter is four modules by what each writes. A suite pinned on both sides which answer wins, before the move, and
  found one that was wrong: an unboxing that refused a date named it by its class, which a published bundle shortens
  (`Unable to cast object of type 'me'`). The core frees next to nothing while `$eq` still holds every helper; the next
  slices are what free it (`openspec/specs/served-runtime`).
