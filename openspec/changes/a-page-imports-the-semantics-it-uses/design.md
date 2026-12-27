# Design

## Prior art

- **Flutter** compiles the whole program at once. `dart compile js` drops every method no reachable code calls, so an app that
  formats no date carries no date code, and nobody declares it. What a type does with itself is a method of the type
  (`toString`, `compareTo`, `hashCode`), called through the value, so a generic caller names no type and keeps none alive.
  Data that a tree shaker cannot see as unused is loaded by the app that wants it: `intl` asks for
  `initializeDateFormatting('de_DE')` before a date of that locale is formatted. A `deferred as` import splits a library out,
  and the developer writes the split and the `loadLibrary()`.
- **Blazor** ships .NET itself and trims it at publish (`PublishTrimmed`, granularity `partial` by default, so the framework's
  assemblies are trimmed and an app's are not). What survives is one download for every page. An assembly of the app's own can
  be loaded late, by name, with a `BlazorWebAssemblyLazyLoad` item in the csproj and a `LazyAssemblyLoader` call in the router.
  Culture data comes in four files the developer picks between (`BlazorIcuDataFileName`).
- **.NET MAUI** trims and compiles ahead of time, for one download of one app. It has no page to split by.

What we take is Flutter's second rule: a generic caller asks the value. What we do better: the split is per page and nobody
writes it, neither a `deferred as` nor a csproj item, because eqc knows each call a module makes and each type its state holds.
What we cannot take is the whole-program shake: the runtime's set is built once, in the SDK, and an app's bundler sees it as
external. So the granularity is a module of the set, not a method.

## What the measurement says

The import graph of the core (`runtime.meta.json` after #2341, module bytes as bundled, a module counted whole when anything
that stays reaches it) says what each step is worth. The steps are cumulative:

| Step | The semantics left in the core |
|---|---:|
| Today | 237,417 |
| 1. Each call imports its helper | 199,850 |
| 2. A generic helper names no type | 177,906 |
| 3. Hydration names its restorer, the calendar's twins leave the aggregator, `round` leaves `dotnet-math` | 125,056 |
| 4. The plain text of a value needs no formatter | 81,013 |

**The first step alone is not worth its cost.** It is the one the issue describes, and it frees 16% of the semantics, because
the core's own twins call `$eq.text.format`, and `format.ts` imports the dates, the decimal, the enums and the calendar to
recognise them. The steps after it are what frees the rest, so this change is all four, and each has its own number to hold.

What stays is what the boot uses: the dictionary the reconciler keeps, the lists, sets, equality and hashes the element engine
works with, the exceptions they throw, and the culture `str` reads.

## Decisions

### 1. A helper is a name of its own

`Eq.Dec` is `"$eq.num.dec"` today, a path into an object, so importing one is importing all. It becomes `"$eq$num$dec"`, a
name a module of the set exports, as `UI$button` is. eqc's emitter already reads which names a body holds and imports those
(`referenced`, in `TypeScriptEmitter`), and `RuntimeImports` already asks the manifest which module exports a name. So the
constants in `Eq.cs` change, and the 276 places that register `$eq` by hand go: the body is the authority.

*Rejected: a `$eq` object per page, built from the paths it uses.* It keeps the emitted text as it is, and costs each module an
object that exists to be read once. *Rejected: `import * as $eq` and the app's bundler.* The set is external to that bundle, so
nothing is dropped.

### 2. The entries are domains, not files

Bun writes a chunk for each distinct set of entries that reaches a module, so one entry per file (56 of them) would leave a page
fetching dozens of chunks of a kilobyte. The entries are the domains a page takes together: `time`, `decimal`, `format`, `text`,
`linq`, `collections`, `convert`, `async`. A file of `utils/` belongs to one, declared beside `STANDALONE_MODULES`, and a test
fails on a file that belongs to none or that the core holds without a reason in the list. The partition is settled by
measuring the benchmark's `/`, its requests as well as its bytes: a domain that is always fetched with another joins it.

### 3. A generic helper asks the value

Delivered by the first slice (#3044), whose own change, `a-value-answers-for-itself`, says how. `format(value, …)`,
`add(collection, item)`, the guards, a `Convert` of an `object`, an unboxing and `hydrateValue(current, incoming)` tested the value
against each class by name. A class carries each answer under a symbol of a leaf module (`utils/protocols.ts`), so a value brings
its own. `count` needs none: it reads the member a collection counts by. What restores a value is a function the class hands over,
not a method that restores, so a spec of point 4 can hold it.

### 4. A hydration spec holds restorers

`{ at: 'dateTime', price: 'decimal' }` becomes `{ at: $eq$hydrate$dateTime, price: $eq$hydrate$decimal }`, so the page's module
imports what its state holds, and `hydrate.ts` walks the shape and imports no type. The capture of a hot reload, which goes the
other way (a value to its spec), asks the value by the same symbol.

### 5. The plain text of a value

`text.format(value, null, …, 'int32')` is what an interpolation of an `int` compiles to, and it reaches the .NET number formatter
to write digits and the culture's minus sign. eqc knows there is no format string. It emits `$eq$text$plain`, which writes a
number, a string and a bool, asks any other value for its text, and lives in the core. `format` is imported by a module that
gives a format string, or a float or a decimal its own notation.

### What a hot reload and the tests need

A page that gains a call in an edit imports one more module of the same set, at the same address: the import map's prefix
answers it, and nothing is rebuilt but the page. The conformance suite runs emitted text with every semantic in reach, through
one module of the tests' own that exports them all, generated from the same list the entries are.

## Order

Four pull requests, each leaving `main` whole. The first two free nothing by themselves, because `$eq` still holds every
helper, and they are what makes the third worth its cost: with them in, the names free most of the 156 KB of the table at once. The
rename is third and alone, because it touches every emitted pin and every other change that writes one.

1. The protocols: a helper that takes any value asks it (#3044, delivered).
2. `$eq$text$plain`, `round` in a module of its own (#3045).
3. The names, the entries, `eq.ts` gone, and the hydration's restorers, which are names of the same kind (#3046).
4. The calendar's twins and what else the metafile still shows the core holding for no reason (#3047). It archives this change.

## Risks

- **Requests.** A first load preloads its whole graph in one round (#2196), so more modules cost headers and compression, not
  round trips. The benchmark's `/` decides the partition.
- **The pins.** The third pull request changes the text of every emitted module. The pins are written again there, with nothing
  else in it, and the conformance suite, which executes both sides, is what says the meaning did not move.
- **A name the manifest lacks** is EQ0003 at build, as it is for a component.
