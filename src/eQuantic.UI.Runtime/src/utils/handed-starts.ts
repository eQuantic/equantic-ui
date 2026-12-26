/**
 * The first values of a derived type, written before its base's constructor reads them (#2772).
 *
 * C# runs a derived type's initializers before its base's constructor, so a constructor that reads a
 * property the derived type overrides meets the derived type's value. JavaScript gives a derived
 * constructor no `this` until `super()` returns. So the derived constructor evaluates its values,
 * hands over a function that writes them, and calls `super()`, and the base whose constructor can
 * read them takes them, before its own body runs.
 *
 * The functions wait on one stack: constructing runs from the most derived class up to the base, so
 * what an instance's classes handed lies on top, its base-most class's last. Another instance of the
 * same classes can be built meanwhile (an argument of the `super(…)` call, an initializer), and
 * its functions lie above and are taken by its own base. One that throws on the way is taken back by
 * the constructor that handed it (`back`, in a `finally`), so none is left for another instance.
 */
type Class = abstract new (...args: never[]) => object;

const handed: { readonly type: Class; readonly write: (this: unknown) => void }[] = [];

const derives = (type: Class, base: Class): boolean => type.prototype instanceof base;

/** Hands `write`, which writes `type`'s own first values on `this`; answers what `back` takes. */
export const hand = (type: Class, write: (this: unknown) => void): number =>
  handed.push({ type, write }) - 1;

/** Takes back what was handed since `mark`: nothing, where the base's constructor took it. */
export const back = (mark: number): void => {
  handed.length = Math.min(handed.length, mark);
};

/**
 * Writes on `instance`, of the class `target`, what its classes below `type` handed. Each one derives
 * from the one before it: what another instance under construction handed is never one of them.
 */
export const take = (instance: object, target: Class, type: Class): void => {
  let above = type;
  for (let last = handed.length - 1; last >= 0; last--) {
    const next = handed[last];
    if (!derives(next.type, above) || (next.type !== target && !derives(target, next.type))) return;
    handed.pop();
    above = next.type;
    next.write.call(instance);
  }
};
