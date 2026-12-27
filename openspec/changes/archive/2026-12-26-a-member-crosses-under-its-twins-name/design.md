# Design

## What was measured

With the server's options and the runtime of `main`, a value the server wrote rebuilt by the runtime:

| Member | The server wrote | The browser read |
|---|---|---|
| `ID` | `id` | `iD`, `undefined` |
| `SKU` | `sku` | `sKU`, `undefined` |
| `URLPrice` | `urlPrice` | `uRLPrice`, `undefined` |
| `Sku`, named `sku_code` in JSON | `sku_code` | `sku`, `undefined` |

## Prior art

**Flutter** has no wire of its own: `jsonDecode` answers a map, and what an app writes in its `fromJson` names each member.

**Blazor** writes and reads its persisted state with one serializer on both sides, `System.Text.Json` with its web defaults
(`src/Components/Components/src/PersistentState`), so a name can be anything: what wrote it reads it. A
`[JsonPropertyName]` is honoured there because .NET is at both ends.

**MAUI** renders nowhere else, so nothing crosses.

Ours is the case none of them has: one end is C# and the other a twin whose members eqc named. A name is right when the twin
reads it, and nothing else about it matters.

## Decisions

### 1. The wire names a member as the twin does

`TwinName.Of` lowers a name's first letter. It is the one source eqc, the generator of the hydration manifest and the
server compile, and it names every member of every twin already, so the wire asks it too: `MemberNames` is the options'
naming policy, and its modifier names each member of an object from its C# name, over what an attribute says. A public field
that a twin keeps in a slot of another name, out of a method's way, crosses under its name too, and the twin's list of what it
writes says which slot to read (`count` from `count$`), where it answered with the method.

*Alternatives.* Lowering names as `JsonNamingPolicy.CamelCase` does in eqc would rename members across every twin, those of
the hand-written runtime among them, and make two of one, `ID` and `Id`, where today they are two. Writing in each twin's
map what JSON calls each member would keep the wire's names and pay for a table in every module, for names nobody but the
runtime reads. An app's JSON is where `[JsonPropertyName]` has a reader, and there it still holds.

The rule is the wire's alone (`EqJson.Options`), not the converters' (`EqJson.Configure`), which an app may add to the options
of an API of its own.

One rule over the C# name has three consequences:

- *What a twin computes is left out whatever JSON calls it.* The wire that leaves those members out (`TwinWire`, #2357) asked
  whether a member crossed under the name its twin has, and sent a renamed one, and all of a value with extension data, whole.
  Every member has its twin's name now, so it asks that no more, only whether the twin's map describes the member.
- *An override and what it overrides are one member.* .NET writes both where an attribute gives them two names, `name` and
  `display_name`. The twin has one, and so has the wire: the value's own. A member that hides one goes the same way, and where a
  `[JsonIgnore]` leaves out the member that hides, nothing crosses under its name. .NET writes the base's there, which the twin
  would take for the member the app keeps off the wire. eqc asks the same question of the symbols (`OwnState.Written`), for what a
  twin sends and what a page's data is described by.
- *Two members only a case apart are two.* `Id` and `ID` are `id` and `iD`, so the wire's options tell names apart by case. An
  action's arguments are still read in whatever case they come, since a client written by hand may send .NET's own, but for a type
  with such a pair, which is read letter for letter with what it holds, and one whose `[JsonDerivedType]` leads to such a type
  (`CaseApartArgumentConverter`).

### 2. Extension data is a member of its own here

`[JsonExtensionData]` says that the entries of a dictionary are to be written as members of the object that holds it, for a
reader that knows no more. This wire's reader is the twin, which has the dictionary. Written as members, an entry of the
name of another member (`qty` beside `Qty`) would take its place, since the last of two is what a browser reads, and an empty
dictionary could not be told from none. So the wire writes the dictionary as it writes any other, under the member's name,
and it comes back with its order, its keys and its emptiness.

In options of the app's own the entries of a dictionary are members, as .NET says. They went out as an array there too, since a
converter for dictionaries takes the member, and `ExtensionData` gives it one that writes the entries. A `JsonObject` is written
there by .NET alone, which on .NET 10 writes the object among the members, with or without the SDK's converters.

## What is refused

`System.Text.Json` refuses a type it cannot name the members of, and says which: two that JSON calls by one name before any of
this is asked (`[JsonPropertyName("iD")]` beside a member `ID`), two that have one name in the twin (a public `value` a
`[JsonInclude]` marks beside `Value`), and one that has the name of the type's own discriminator. It binds a constructor's
parameters to members in whatever case, so a `record Pair(int Id, int ID)`, two of one type, is refused in any options. An
attribute that told two members of one twin's name apart did so in the app's JSON, and does there still.
