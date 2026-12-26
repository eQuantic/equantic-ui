# Design

## Prior art

- **Flutter** has no such crossing: a widget's state never leaves the process that built it, and a `State` in a package is
  held as one in the app is. A package always ships its source, so nothing a compiler needs to read is missing.
- **Blazor** (`src/Components/Components/src/PersistentState/PersistentValueProviderComponentSubscription.cs`) finds a
  `[PersistentState]` property on the component's runtime type by reflection, which answers inherited members, so where the
  base is declared does not matter. It can do that because the same assembly runs on both sides. What it costs is that only
  a public property can be kept, each one is marked by hand, and nothing is refused before the page runs.
- **.NET MAUI** carries nothing between processes.
- **What we do.** The browser runs a twin, whose fields have the names eqc gave them, so what crosses is decided where the
  source is read. eqc reads the source of the app, of every project it references and of a package that ships its own, so it
  is the one part of the build that can say it of all of them. As in Blazor a base's members cross wherever it is declared,
  and unlike there nothing is marked, a private field crosses, and a use the browser cannot follow fails the build.

## Decisions

### D1. eqc writes what the generator cannot see, in a file beside the bundle

The generator runs in the app's compilation before eqc, and a referenced project is metadata to it. eqc runs after the C#
compiler, so it cannot add to the assembly. What it writes is a file of the bundle, as the module graph the server
preloads from is, and it is deployed with the modules whose names it speaks of.

Rejected:

- **Running the generator in the library.** A plain class library uses no SDK of ours, and shipping the generator inside
  `eQuantic.UI.Primitives` would run it in every project that names a type of it, in versions of its own.
- **Reflection on the server.** It tells which fields exist and not which ones a server value may leave through: the
  boundary's rule reads code. A field holding a service would have to be guessed at.
- **A step before the C# compiler**, or the generator run by eqc over every library. The first compiles the app twice, and
  the second describes types no page reaches.

### D2. Only what is missing is written

A component is listed when the assembly's manifest does not say it whole: it has a base of another project that holds
something, or its own project ran no generator. One with nothing to carry is listed with nothing, so the server tells "read,
and empty" from "never read". Listing every component would have made two descriptions of one member, and a stale one of
the two would win somewhere.

### D3. The rule moves, whole

The members, the projection of a server value, the hands of the host and the refusals move to `src/Shared` and are linked
into both. The generator reads through the model it is given and eqc through a model for each tree's own compilation,
which is the one thing a caller hands in. A second implementation in eqc would have agreed with the generator until the
first change to either.

### D4. The file follows the save

Under hot reload eqc keeps its compilations and a save compiles what changed. The file is written again from every
component of the last build, each described once for its source, and it is written empty when nothing stands on it any more,
so that a base moved into the app leaves no stale entry. The server reads it again when its time or its length changes, and
one caught halfway through a write keeps the last reading.

### D5. A type with no source as a base is refused

A base in a package that ships no source has no twin, so neither its members nor its methods exist in the browser. The build
already refuses a call to such a type (`EQ2004`), and `extends` was the one place that wrote its name with nothing said.
A base of the platform's, `Exception` or an attribute, keeps what it had.
