# .NET Coverage Program — maximal C#→JS transpilation fidelity

> Goal: transpile as much of the .NET/C# surface as possible with behavior identical to .NET;
> where JS has no native equivalent, provide a faithful **.NET-compat runtime in TypeScript**; and
> where conversion is genuinely impossible, **fail the build with a clear C# diagnostic**.
> This program extends Phase 1 — transpiler correctness, retired into `docs/LEDGER.md` — and is driven
> by the conformance harness.

## The three mechanisms (every construct resolves to exactly one)

1. **Native strategy** — emit idiomatic JS when the runtime has an equivalent
   (`x.Where(...)` → `.filter(...)`, `"a".ToUpper()` → `.toUpperCase()`). Cheapest; preferred.
2. **.NET-compat runtime helper** — when JS lacks the semantics, emit a call into a TypeScript
   library that faithfully implements the .NET behavior. The transpiler writes each as a
   name of its own that starts with **`$eq$`**, by domain — `$eq$num$dec/long`, `$eq$math$round`, `$eq$text$format/
   stringBuilder`, `$eq$time$dateTime/timeSpan/dateTimeOffset`, `$eq$enums$parse`, `$eq$collections$…`,
   `$eq$nullable$arith/cmp` (lifted operators), `$eq$equals` (structural equality), `$eq$css$…`.
   A module imports the names it calls and no others (`import { $eq$equals } from "@equantic/runtime"`,
   resolved by the page import map), so a page downloads the semantics its own code uses (#3046), and no
   identifier of an app can shadow one.
3. **Fail-on-unsupported** — when no faithful conversion exists (unsafe code, P/Invoke, reflection
   emit, threading, filesystem on the client), the validator emits a build **error** with `file:line`
   and a remediation hint. Never silently miscompile.

## Methodology: the harness is the engine

The conformance harness (`tests/eQuantic.UI.Conformance.Tests`) runs C# both as transpiled JS and as
real .NET, and asserts identical results. We drive coverage by **flooding it with cases** across the
.NET surface; each failure is triaged into one of the three mechanisms:

```
add conformance cases  ──▶  run  ──▶  failures
                                        │
                 ┌──────────────────────┼───────────────────────┐
        native-fixable            needs .NET semantics      impossible
        → fix/strategy            → TS compat helper         → fail-on-unsupported
                 └──────────────────────┴───────────────────────┘
                                        ▼
                          green corpus = spec + regression net
```

The corpus simultaneously becomes the supported-subset spec (W1) and the permanent regression net.

**A case the build refuses runs nothing.** Where eqc refuses a construct (an `EQ` error: a fence, a
member with no translation), the converter still writes text, and the harness once ran that text as
if it had compiled: #761 read a query's `let` as answering 3 in the browser, where the build refuses
the query (EQ2008) and no browser ever meets it. A case whose C# the build refuses now fails before
either side runs, naming each refusal by its id and text, read where the build reads it: the
converter's errors over the case's own text, and the build's own verdict on the prelude's
declarations (#907). A case written FOR a fence says so, with
`ConformanceRunner.AssertStatementsRefusedByTheBuild(statements, "EQ2008")` (or
`AssertRefusedByTheBuild` for an expression): it asserts that the case's own C# is refused with that
id, its prelude's refusals allowed only with the same one, runs nothing, and fails the day the fence
lifts. That is the conformance side of the negative tests the definition of done below asks for.

**Faithful semantic model.** Type-gated strategies (e.g. record-keyed dictionaries) rely on Roslyn
resolving BCL generics like `Dictionary<RecordKey,V>`. The eqc build reconstructs the project's
compilation from its `.cs` files, which skip `obj/` — and that's where the SDK writes
`*.GlobalUsings.g.cs`. eqc therefore feeds that generated file into the compilation
(`ProjectCompilationHelper.GetGeneratedGlobalUsingsFiles`), so types used unqualified under
`<ImplicitUsings>` resolve exactly as in a real `dotnet build` (no hardcoded namespace list — the real
SDK artifact is consumed, honoring custom `<Using>` items too).

## The .NET-compat TypeScript runtime (`eq` namespace)

A first-party library of faithful .NET implementations. Candidates, by need:

| .NET concept | JS gap | Plan |
|---|---|---|
| `long` / `ulong` (Int64) | JS number is float64 → loses precision > 2^53 | map to **BigInt**; emit `BigInt` literals + `eq.long` ops |
| `decimal` | no base-10 exact type | a `Decimal` class (exact), `eq.decimal` arithmetic + banker's rounding |
| `int`/`short`/`byte` overflow | JS doesn't wrap | accept JS number for the common case; offer checked ops; **document** |
| `char` | no char type (UTF-16 code unit) | represent as number where used arithmetically; string where textual |
| `Math.Round` midpoint | JS rounds half-up | `eq.round` with MidpointRounding.ToEven (banker's) |
| `string.Format` / `ToString(fmt)` | partial | ✅ `$eq$text$stringFormat` (positional `{i}` / `{i:spec}` reusing the interpolation formatter, `{{`/`}}` unescape); `format` (`ToString(fmt)`) — remaining: extend specifiers (culture-aware C/P, custom numeric/date) |
| `Guid` | none | `eq.Guid` (parse/new/format/equality) |
| `DateTime` / `DateTimeOffset` / `TimeSpan` | `Date` only, no formatting/arith parity | ✅ `$eq$time$dateTime` / `timeSpan` / `dateTimeOffset` (tick-precise; formatting, add/subtract, components, instant comparison) |
| `Convert.ToX` / `int.Parse` / `TryParse` | loose / different errors | `eq.convert` / strict parse matching .NET (throw on invalid, radix, overflow) |
| structural equality (records/structs) | reference equality | `eq.equals` (deep/structural) used by `==`, `Distinct`, `Contains`, dict keys |
| `IEqualityComparer` / `GetHashCode` | none | `eq.hash` + comparer support where needed |
| culture / `CultureInfo` | runtime locale | invariant by default; explicit culture pass-through |

Design notes:
- Helpers live in the runtime bundle and are imported on demand (the compiler tracks `UsedHelpers`).
- The conformance harness imports the **real** helpers from the bundled runtime, so helper behavior
  is validated against .NET, not re-implemented in the test.
- Prefer the smallest faithful implementation; cite any deliberate divergence in the spec.

## Coverage matrix (areas → status; filled in as the corpus grows)

- **Operators / expressions**: arithmetic ✅, comparison ✅, logical ✅, ternary ✅, null-coalescing ✅,
  bitwise ✅, integer division ✅, shift ✅, `checked(expr)`/`unchecked(expr)` ✅ (32-bit: the default
  context and unchecked wrap via `| 0`/`>>> 0`/`Math.imul`, checked throws `OverflowException`;
  long/ulong are exact BigInt and wrap through `BigInt.asIntN`/`asUintN`, #1807).
- **Numeric types**: int ✅, double ✅, decimal ✅(exact `Decimal`, wire-as-string + hydration),
  long/ulong ✅(BigInt, wire-as-string), float ✅, parsing/Convert ✅; overflow ✅ in every context
  (the default one wraps as .NET does since #1807, which the differential fold now reaches).
- **Strings**: core methods ✅, format specifiers ✅(F/X/N), padding/split/join ✅, interpolation ✅,
  `Trim(char)` ✅, char ops ✅, StringBuilder ✅(compat type), `StringComparison`/IgnoreCase ✅
  (Equals/StartsWith/EndsWith/Contains/IndexOf under Ordinal + IgnoreCase fold both sides; culture-
  sensitive ordering via `CompareTo` is intentionally out of scope — diverges from JS code-unit order).
- **Boolean / conversions**: bool ✅, `bool.Parse` ✅, `Convert.ToBoolean/Int32/Double/String/...` ✅.
- **LINQ**: Where/Select/SelectMany/indexed Select·Where/OrderBy/Distinct(By)/GroupBy/ToDictionary/Zip/
  Chunk/Min·MaxBy/Take(While)/Skip(While)/Aggregate/Sum/Min/Max/Average/Count/Any/All/First/Last/Concat/
  Reverse ✅; Join (order-preserving hash join), GroupJoin (left/group join), ToLookup ✅ (primitive
  keys); OrderBy/ThenBy, Order and their descending forms, MinBy/MaxBy ✅ (stable, each key read once
  an element and compared as its type does or by the comparer handed); IGrouping ✅ (each group is the items array + a `key` prop — iterable, `g.Key`, `g.Sum()`,
  etc., first-occurrence order); **ILookup `[key]` indexer ✅** (returns the group for a key, or an empty
  sequence for an absent key — never throws).
- **Collections**: List ✅, Dictionary ✅ (every `Dictionary`/`IDictionary`/`IReadOnlyDictionary` →
  **`$eq$collections$dictionary`**, the runtime's dictionary class, which holds entries by slot as
  .NET's does, so it enumerates in insertion order and reuses a removed entry's slot first; each key
  keeps its type, found by identity or, where the key type's default comparer compares by value (a
  record, a struct, a tuple, a decimal, a date, a class that overrides `Equals`), by `$eq$equals` —
  construction and copy, `d[k]` get/set, `ContainsKey`/`Add`/`Remove`/`Clear`/`TryGetValue`/
  `GetValueOrDefault`/`TryAdd`/`ContainsValue`, `Keys`/`Values`/`Count`, `foreach` over destructuring
  pairs all routed, #435), HashSet ✅, Queue ✅, Stack ✅, **LinkedList ✅** (doubly-linked, `First`/`Last`
  nodes), **sorted collections ✅** (`SortedSet`, `SortedDictionary`, `SortedList` → key-sorted
  enumeration via `$eq$collections$sorted*`, in the element type's `Comparer<T>.Default` order: a
  string in the current culture, a decimal, a date or an `IComparable` type of the app's by its
  `CompareTo`, a double with its NaN first, `StringComparer.Ordinal` by code unit) — all compat types.
- **Types**: enum ✅, Guid ✅, DateTime ✅, TimeSpan ✅, DateOnly ✅, TimeOnly ✅, DateTimeOffset ✅
  (all tick-precise compat; DateTimeOffset = wall-clock + offset, compared by the instant),
  Nullable ✅ (HasValue/Value, GetValueOrDefault()/(fallback) with a type-aware default, lifted
  arithmetic/relational with null-propagation via `$eq$nullable$…`, a struct's own operators and
  conversions and a record struct's equality included (#948); Value and every unwrap a cast, a
  struct's conversion or a foreach applies throw InvalidOperationException for an empty one through
  `$eq$nullable$value` (#967); Equals, Nullable.Equals and EqualityComparer<T>.Default.Equals answer
  as the lift (#968); a struct's own Value, HasValue or Count read through `?.` is the struct's
  (#966); no-arg GetValueOrDefault on
  DateTime?/Guid?/struct? returns null rather than the type default — use the fallback form there),
  Tuple ✅ (arrays; element access by position `Item1` and by declared name `(int X, int Y).X` → index),
  record/struct/tuple value semantics ✅ (records & structs are plain objects, tuples are arrays;
  `==`/`!=`/`.Equals`/`Contains`/`Distinct` are structural via `$eq$equals`, `with` copies; positional
  positional `new Point(1,2)`; deconstruction `var (a,b) = …` (tuples via array destructuring with
  discard holes, records via object destructuring keyed by Deconstruct order). **Records now emit as
  named JS classes** (Tier 1) — constructor + structural `equals` (delegated to by `$eq$equals`) +
  prototype-preserving `with` + `toString` + **user instance methods**; `==`/`Contains`/`Distinct`/
  deconstruction keep working unchanged. Non-record structs / tuples stay plain objects/arrays.
  Tier 2 (real pipeline) ✅ — the parser discovers positional records by scanning, the compiler emits
  each as a standalone `export class` module (with the semantics it imports), and components that reference a
  record **reactively import it** (registry built by scanning — no hardcoded type list). Tier 3 (SSR) ✅
  — `hydrateValue` rebuilds a record instance from the plain SSR JSON on the field's prototype (witness
  = the field default), recursively, so nested records and compat-typed members are restored and the
  instance methods / `instanceof` survive hydration. Records (positional **and body**) and **plain
  structs** are all covered. The twin's constructor is the C# constructor (#413): a branch per C#
  constructor on how many arguments arrive, every initializer run in declaration order (a derived
  record's before its base's constructor), then the body, the arguments landing by parameter as the
  bound tree binds them; a construction calls it and then applies the object initializer to what it
  built. `ValueMembers` (the positional properties, the primary constructor's parameters a member
  reads, the instance fields, private ones included, and the auto-properties) is the state the
  constructor writes, equality compares and the hash combines; the text prints what `PrintMembers`
  prints, read from the symbol; `with` copies onto the prototype and runs nothing; a struct's zero is
  its `$zero()`, which runs nothing. Record inheritance (`record Dog(…) : Animal(Name)` → `class Dog
  extends Animal` with a `super(…)` call, only own members re-assigned) and generic records
  (`record Box<T>` — type args erased) are covered too. **Record-keyed dictionaries** ✅ (`Dictionary<RecordKey,V>` →
  `$eq$collections$dictionary(…, true)`, structural-equality keys) and **semantic (base-walk) component
  detection** ✅ are both landed.
- **Control flow**: expression-level ✅; statement-level ✅ — the harness now runs statement blocks
  (if/else, for, foreach, while, do-while, switch, break/continue, nested loops, try/catch/finally,
  local functions) in an IIFE and compares the returned value to .NET. (Found & fixed: local-function
  calls were emitted as `this.fn()`.)
- **Component class members**: a developer can author a page many ways and the transpiler covers them
  (hardened by an exhaustive authoring-coverage sweep — 10 categories, ~280 patterns via `AuthoringProbe`):
  - **Fields ✅** — `static`/`const`/instance, with transpiled initializers; statics referenced as
    `ClassName.field` (never `this.`); a type used only in a field initializer is reactively imported.
  - **Properties ✅** — auto (`{get;set;}`, with default applied in the ctor only when a prop wasn't
    supplied), computed get-only (`int X => expr`), get/set with accessor bodies, and `static` properties
    all emit as real TS getters/accessors/members. (Were previously dropped → `this.x` undefined.)
  - **Constructors ✅** — the C# ctor body runs (e.g. `C(int id){ _id = id; }` emits `this._id = id`), not
    just the positional param→prop auto-assign. **C# 12 primary constructors ✅** — `class C(int id, string
    label)` captures the params as instance state (`this.id = id`), referenced as `this.<name>` in members.
    (Constructor OVERLOADS and `:this`/`:base` delegation remain a backlog item — JS has a single
    constructor, so picking one + delegating is a deeper change.)
  - **Expression-bodied `Build`** (`=> new Box{…}`) ✅ — was emitting "Build method not implemented".
  - **Field initializers ✅** — bare collection-initializer braces (`= { a, b }` / `= new[]{…}`) emit a JS
    array `[...]`; target-typed `new(args)` on a named type emits `new Type(args)` (was dropping the type).
  - **Component inheritance ✅** — a class is detected as a component transitively (subclass of a subclass of
    `Stateful`/`StatelessComponent`, via a fixpoint pre-pass), and an `abstract` base emits as an abstract TS
    class (its bodyless members are skipped) so concrete subclasses extend a real module.
  - **Static helper classes ✅** — a `static class` of helpers is emitted as its own module (mirrors the
    record path) and reactively imported, so `Helpers.Format(x)` resolves instead of leaking an import.
  - **`string.Format` ✅** — routes to `$eq$text$stringFormat`, which substitutes positional `{i}` / `{i:spec}`
    placeholders (the specifier reuses the interpolation formatter, so `{0:F2}` works) and unescapes `{{`/`}}`.
  - **Enum numeric casts ✅** — enums stay member-name strings (so equality / `switch` / dict-keys behave like
    .NET), and `(int)enum` / `(EnumType)int` bridge the string↔value gap via the enum's compile-time
    name↔value table: constant-fold to a literal (`(int)Status.Pending` → `1`, `(Status)1` → `'pending'`) or
    inline a generated map indexed by the operand. Was silently `Math.trunc('pending')` → `NaN`.
  - **`[Flags]` enums ✅** — represented NUMERICALLY (members emit their underlying value) because a
    member-name string can't express `Read | Write`. Bitwise `|`/`&`/`^` work natively, `HasFlag(f)` →
    `(v & f) === f`, and `(int)`/`(EnumType)` casts are the numeric identity. Non-flags enums are unaffected
    (still strings). Caveat: a `[Flags]` value round-tripped through the server is numeric, not the
    `JsonStringEnumConverter` `"Read, Write"` name list — keep flags state client-side.
  - **Interpolated-string text ✅** — `{{`/`}}` collapse to `{`/`}`, verbatim/raw text is decoded, and the
    result is re-escaped for the JS template literal (backslash, backtick, `${`). Was emitting raw `{{…}}`.
  - **Import collector ✅** — only types we actually emit (records/components/enums the resolver scanned)
    are imported; primitives (`int`/`bool`), BCL-compat types (`DateTime`/`Math`/`Guid`/…) and
    static-field names read as `ClassName.X` no longer leak as bogus `import { X } from "./X"`. Helper-method
    and property-accessor BODIES are scanned too (a type constructed only inside a helper is now imported).
  - Methods ✅, server actions ✅.
  (Surfaced + fixed via the Phase 2 sample + authoring sweep — the client-router plan, M3, retired into `docs/LEDGER.md`;
  compiler tests `ComponentStaticFieldTests`, `AuthoringCoverageTests`, `StringStrategyTests`,
  `EnumCastStrategyTests`, `EnumFlagsStrategyTests`; conformance `EnumConformanceTests`, `StringConformanceTests`.
  Advanced **switch-expression patterns ✅** — nested `var` bindings in property (`{ X: var x }`) and
  positional (`(0, var y)`) subpatterns, list patterns (`[]` / `[a, b]` / `[var a, .. var rest, var z]`),
  and relational + `and` binding (`> 0 and var n`) — collect every binding with its access path and declare
  them in the arm. **Switch STATEMENTS with pattern labels ✅** — a switch using `case Type t:` / `case {…}:`
  / `case … when …:` is rewritten to an `if/else` chain (shared `PatternConverter`): value bound once to
  `_s`, bindings hoisted and assigned inside the arm condition (so `when` sees them and a failing `when`
  falls through), `default` → trailing `else`; a constant-only switch keeps the native JS `switch`.
  **Positional patterns over records ✅** — read by `Deconstruct` member (`.x`/`.y`), not index (a record is a
  plain object). **`is` patterns ✅** — share the same `PatternConverter`, so `if (p is { X: 0, Y: var y })`
  binds the nested `var y` (assigned inside the condition, to a slot `IfStatementStrategy` hoists). (Tests:
  `PatternConformanceTests`, `SwitchStatementPatternTests`, `ModernPatternsTests`, `NewExpressionStrategyTests`.)
  **Known limitation** — constructor OVERLOADS and `:this`/`:base` delegation: JS classes have a single
  constructor, so a component can declare ONE constructor (or a C# 12 primary ctor). Multiple overloads or
  `:this(…)`/`:base(args)` delegation aren't transpiled; idiomatically components are built with
  object-initializers (`new C { Prop = … }`) or optional parameters, which fully work.) **Generic components**
  — the `<T>` class declaration transpiles, but `new T()` (instantiating a
  type parameter) raises **EQ2003**: generic args are erased at runtime in JS, so the concrete ctor is
  unknown. Authors pass a factory/value instead of constructing `T` directly. Cross-ref:
  **Phase 2 client router** is complete; `RenderContext.Route` (params/query) is the routing-facing surface.
- **Unsupported (fail-on-unsupported)**: ✅ **landed** — typed-reference intrinsics, pointers, function
  pointers raise `EQ2001`; `goto`/`goto case`/`goto default` raise `EQ2002` (no JS equivalent); `new T()` on
  a generic type parameter raises `EQ2003` (generic args erased at runtime). `unsafe`/
  `fixed`/`lock` blocks unwrap to their body (lock is a no-op — JS is single-threaded — and pointer ops
  inside still raise `EQ2001`); a bare label drops to its inner statement. Client-side `System.IO`/
  `Net.Http`/EF·`System.Data`/OS threading/`Process`/
  P/Invoke/`Reflection.Emit` raise `EQ21xx` (boundary). Anything else with no strategy is a warning
  (`EQ1001`/`EQ1002`), not a silent passthrough. Diagnostics are MSBuild-canonical and fail the build.

## Prioritization (highest leverage first)
1. **Numeric + conversions** (this is where silent miscompiles hide: long precision, decimal, parsing).
2. **LINQ totality** (mostly native strategies; high everyday use).
3. **Strings completeness** (mostly native; char/StringBuilder/comparison gaps).
4. **Stand up the `eq` compat runtime** properly — Decimal ✅, Int64/BigInt ✅, Convert ✅, DateTime ✅,
   TimeSpan ✅, DateOnly ✅, TimeOnly ✅, DateTimeOffset ✅, Nullable ✅, structural equality ✅
   (records/structs/tuples via `$eq$equals`), Guid ✅.
5. **Statement-level harness mode** (W3) ✅ landed — control-flow blocks are validated end-to-end.
   **Fail-on-unsupported** ✅ landed.

## Definition of done (per area)
An area is "covered" when its conformance cases are green, every unsupported construct in it produces a
build error (negative tests), and its row in the matrix is ✅ with any divergences documented in the spec.
