/**
 * C# MULTICAST delegates, which JavaScript does not have.
 *
 * `form.Changed += handler` is not addition. C# composes an invocation list, and `+=` emitted
 * literally became `null + function` — a STRING — so the next `changed?.()` threw
 * "this.changed is not a function", from inside a component, on the client only. The server was
 * running the same C# correctly the whole time.
 *
 * These two are what the emitter calls instead. The composed function keeps C# order (handlers run
 * in the order they were added) and `remove` takes the LAST occurrence, which is what
 * `Delegate.Remove` does when the same handler was added twice.
 *
 * .NET compares two delegates by what they run and over what, and this side compares functions by
 * identity, so whatever .NET finds equal is ONE function here: a method over a target, and handlers
 * combined in one order. `==`, `Equals`, a set, a dictionary's key and `-=` follow from that. The one
 * thing it gives away is `object.ReferenceEquals` of two such delegates, true here and false in .NET.
 */

/* eslint-disable @typescript-eslint/no-unsafe-function-type -- a delegate IS any function: these only
   store, combine and spread them, never call one with arguments of their own. */

/** The invocation list of a composed delegate, kept so `remove` can rebuild it. */
const lists = new WeakMap<Function, Function[]>();

const listOf = (delegate: Function | null | undefined): Function[] =>
  delegate ? (lists.get(delegate) ?? [delegate]) : [];

/** Delegates found again by a key, each held weakly: the table keeps none alive, and an entry goes with its delegate. */
class Found<K> {
  private readonly made = new Map<K, WeakRef<Function>[]>();
  private readonly gone = new FinalizationRegistry<K>((key) => {
    const left = this.made.get(key)?.filter((one) => one.deref() !== undefined);
    if (left?.length) this.made.set(key, left);
    else this.made.delete(key);
  });

  /** The delegate under `key` that `is` the one asked for, or else the one `make` answers. */
  find<T extends Function>(key: K, is: (made: Function) => boolean, make: () => T): T {
    const under = this.made.get(key) ?? [];
    for (const one of under) {
      const found = one.deref();
      if (found !== undefined && is(found)) return found as T;
    }
    const made = make();
    this.made.set(key, [...under, new WeakRef<Function>(made)]);
    this.gone.register(made, key);
    return made;
  }
}

/** Every delegate of several handlers, by a number made of its handlers'. An event makes one at each handler it
 * gains and loses and keeps the last, so what nothing holds has to go though its handlers live on. */
const combined = new Found<number>();

/** Each handler's own number, given when it is first combined. */
const numbers = new WeakMap<Function, number>();
let numbered = 0;

const compose = (handlers: Function[]): Function | null => {
  if (handlers.length < 2) return handlers[0] ?? null;
  let sum = 0;
  for (const handler of handlers) {
    let number = numbers.get(handler);
    if (number === undefined) numbers.set(handler, (number = ++numbered));
    sum = (Math.imul(sum, 31) + number) | 0;
  }
  const same = (made: Function) => {
    const list = listOf(made);
    return list.length === handlers.length && list.every((one, i) => one === handlers[i]);
  };
  return combined.find(sum, same, () => {
    const made = (...args: unknown[]) => {
      let result: unknown;
      // Every handler runs, and the LAST one's value is the delegate's — C#'s own rule for a
      // multicast delegate with a return type.
      for (const handler of handlers) result = handler(...args);
      return result;
    };
    lists.set(made, handlers);
    return made;
  });
};

/** The delegates made over an object, each by its method: a twin's own function, or the signature of a method
 * no twin carries. */
const madeOver = new WeakMap<object, Map<Function | string, Function>>();
const madeOfStatics = new Map<string, Function>();
const overs = new WeakMap<Function, Function>();

/** The target of an extension's delegate over null, which .NET finds equal to another over null. */
const nothing = {};

/** The delegates made over a text, by the signature and the text: a text is no key a `WeakMap` takes. */
const madeOverTexts = new Found<string>();

type Struct = { constructor?: { $zero?: unknown }; $clone?: () => unknown };

/** The box .NET makes of `target`, a struct, for each delegate made over it, or undefined where it is no struct: its twin
 * carries a zero (`$zero`), and one a method may write carries its copy (`$clone`). Asked where `open` says generic code
 * knows the target by a type parameter, which is where the build cannot say. */
function boxOf<T>(target: T, open: boolean): T | undefined {
  const value = target as Struct | null | undefined;
  if (!open || value?.constructor?.$zero === undefined) return undefined;
  return (value.$clone?.() ?? value) as T;
}

function madeOnce<T extends Function>(target: object, method: Function | string, make: () => T): T {
  let methods = madeOver.get(target);
  if (methods === undefined) madeOver.set(target, (methods = new Map()));
  let made = methods.get(method);
  if (made === undefined) methods.set(method, (made = make()));
  return made as T;
}

/**
 * The delegate of `method` over `target`: one for a target and a method, so `==`, `Equals` and `-=` find a
 * handler made from the group again (#959). The entry lives as long as its target does. A struct, which `open` says
 * the target may be, has a delegate of its own each time.
 */
export function boundDelegate<T extends Function>(target: object, method: T, open = false): T {
  // A value the browser holds as a primitive is no key, and carries no identity to compare by.
  if (typeof target !== 'object' && typeof target !== 'function') return method.bind(target) as T;
  const box = boxOf(target, open);
  if (box !== undefined) return method.bind(box) as T;
  return madeOnce(target, method, () => method.bind(target) as T);
}

/**
 * The delegate `written` makes over `target` of a method no function of a twin stands for, which `method`, its .NET
 * signature, names: `list.Clear`, an extension's group. One for a target and a signature, as {@link boundDelegate}
 * makes one for a target and a function (#3329). A number or a bool is a value, which .NET boxes each time the
 * delegate is made, so each of those is a delegate of its own, and so is a struct, as in {@link boundDelegate}. An
 * extension's over null is one too, where `written` refuses no null. `D` says nothing of being a function: under a
 * constraint, TypeScript types no parameter of a lambda `written` answers by where the delegate goes (#3361).
 */
export function delegateOf<T, D>(
  target: T,
  method: string,
  written: (target: T) => D,
  open = false,
): D {
  const make = written as (target: T) => D & Function;
  const box = boxOf(target, open);
  if (box !== undefined) return make(box);
  if (typeof target === 'string')
    return madeOverTexts.find(
      method + target,
      () => true,
      () => make(target),
    );
  const key = target ?? nothing;
  return typeof key === 'object' || typeof key === 'function'
    ? madeOnce(key, method, () => make(target))
    : make(target);
}

/** The delegate of a static method no function of a twin stands for, by its .NET signature: the first one made of
 * it, for every place that names it (`int.Parse`). */
export function delegateOfStatic<D>(method: string, made: D): D {
  const first = madeOfStatics.get(method);
  if (first === undefined) madeOfStatics.set(method, made as Function);
  return (first ?? made) as D;
}

/** A delegate built from `source`, which `make` writes over it: one for a source, and never the source itself,
 * so two built from one are equal and neither equals it, as .NET finds them. */
export function delegateOver<T extends Function>(source: T, make: (source: T) => T): T {
  let over = overs.get(source);
  if (over === undefined) overs.set(source, (over = make(source)));
  return over as T;
}

/**
 * `delegate += handler` — appends, preserving order. Typed by the delegate's own type, so an event
 * field declared as a function of its arguments takes the composed delegate back, and the handler
 * written in place is typed from it: an untyped answer was not assignable to the field it came from.
 */
export function combineDelegate<T extends Function>(
  delegate: T | null | undefined,
  handler: T | null | undefined,
): T | null {
  if (!handler) return delegate ?? null;
  return compose([...listOf(delegate), ...listOf(handler)]) as T | null;
}

/** `delegate -= handler` — drops the LAST occurrence, like `Delegate.Remove`: of one handler, or of the whole run
 * a delegate of several is, and nothing where that run is not there (#2984). */
export function removeDelegate<T extends Function>(
  delegate: T | null | undefined,
  handler: T | null | undefined,
): T | null {
  if (!delegate || !handler) return delegate ?? null;
  const handlers = listOf(delegate);
  const run = listOf(handler);
  for (let at = handlers.length - run.length; at >= 0; at--)
    if (run.every((one, i) => one === handlers[at + i]))
      return compose([...handlers.slice(0, at), ...handlers.slice(at + run.length)]) as T | null;
  return delegate;
}

/**
 * `target.Event += handler` where the emitter cannot tell how the event is implemented: an interface's,
 * an abstract or a virtual one (#746). C# compiles `+=` into a call of the event's `add` accessor, which a
 * field-like event's compiler writes and an event declared with accessors brings. So the add accessor the
 * twin wrote is called where there is one (`$add$` and the event's name, a name no C# member can take),
 * and the event's own invocation list is composed otherwise, as a field-like event's always was.
 */
export function addToEvent(target: object, name: string, handler: Function | null | undefined): void {
  const members = target as Record<string, unknown>;
  const accessor = members['$add$' + name];
  if (typeof accessor === 'function') accessor.call(target, handler);
  else members[name] = combineDelegate(members[name] as Function | null | undefined, handler);
}

/** `target.Event -= handler`, by the same rule as {@link addToEvent}: the remove accessor, or the list. */
export function removeFromEvent(target: object, name: string, handler: Function | null | undefined): void {
  const members = target as Record<string, unknown>;
  const accessor = members['$remove$' + name];
  if (typeof accessor === 'function') accessor.call(target, handler);
  else members[name] = removeDelegate(members[name] as Function | null | undefined, handler);
}
