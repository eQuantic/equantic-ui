# Design

## Prior art

- **Flutter** has no server that renders: a value crosses only through the `toJson` its author writes, which names the
  fields and leaves a getter out because nobody writes it there. The rule is the author's, one class at a time.
- **Blazor** persists a component's state with `JsonSerializer` and its web defaults
  (`PersistentComponentState.PersistAsJson`): a get-only property is written and, on the other side, ignored by the
  .NET type that reads it. It pays for the same bytes and has no rule for them.
- **System.Text.Json** has `IgnoreReadOnlyProperties`, which leaves out every property with no setter. That rule is
  wrong here: `Stops => _stops`, a get-only property the constructor was handed, holds data nothing can compute, and
  the option also takes out of a plain class, or a package's type, what no twin computes.
- **.NET MAUI** renders in one process: nothing crosses.

What is better here: the compiler that writes the getter is the one that says it did, so the list holds exactly what
the browser computes, and the app's author writes nothing.

## The list is of twins, never of properties

A member is on the list when the twin eqc wrote for the type **answers it from a getter and has no setter for it**, and
the value was not given it (`IsStored`, the rule `HydrationSpec` describes a twin's data with). Each half rejects what
the other lets through:

- with "no setter in the C#" alone, a member handed to the constructor would leave the wire;
- with "the twin has a getter" alone, a `field`-backed property would, whose value the getter only shapes.

A member that names a positional parameter stays too, since `$primary` rebuilds the record through it, whatever the
body the record declares for it.

The list is what each type ANSWERS, the inherited members resolved: a derived record that stores what its base
computes has the member on its base's entry and not on its own.

Every twin is on the list, one that computes nothing with no member: the list is also how the server knows that the
browser rebuilds a type at all, which is what lets it look inside one for the values it holds.

What is left out is exactly what the browser ignores on arrival: `adoptMember` skips a member the twin answers and has
no setter for. So the list can leave a value poorer only where the browser would have thrown the member away.

## The rule is of the position, and the serializer's is of the type

System.Text.Json builds one contract for each type, and a modifier changes it wherever the type appears. The browser
revives by position: the same `Row` is rebuilt on its twin inside a `List<Row>` field, and read as plain JSON inside a
plain class or under `object`. Taking `Total` out of the contract would lose it in the second place, with no error on
either side.

So the server has two contracts, and the position chooses:

- **the wire as it is** (`EqJson.Options`), which nothing here changes;
- **the lean one**, entered only where the browser rebuilds the value, and left at the first type it does not.

A declared type is REVIVED when it is a type on the list, a nullable, an array or a sequence of one, one of the
collections or the dictionaries the browser holds as a class of its own whose element, key or value is one, or a
constructed generic of the list. Under the lean contract, a listed type's own member is written lean when its type is
revived, and through the wire as it is when it is not. Nothing else is ever written under the lean contract, so a shape
nobody thought of keeps all it has.

Four positions look revived and are not:

- **a value whose own type is not the declared one**, a `Circle` in a field declared `Shape`: the page's state is written
  by the value's own type, and the browser rebuilds it on `Shape`, which computes nothing of `Circle`'s;
- **a type that writes its derived types** (`[JsonDerivedType]`), for the same reason;
- **a generic type that holds itself with a longer argument**, which the spec stops describing at a depth;
- **a member a generic component declares by its own parameter**, the `List<T>` of a `Feed<T>`. The server holds a
  `Feed<Row>`, and the browser has one class for every closing, whose map cannot say what a `T` is. The component's
  definition is asked, not the closed type: a page over `RowsOf<Row>` says what its base's `T` is, and its map does too.

The lean contract is built over the resolver the wire has, so a member an app keeps from the wire with a modifier of its own
is kept from this one too.

## The map a derived twin carries names its base's members

A twin tells the browser how its members are read back in a static of its class, `$hydration`, and a derived class's own
hides its base's. Written with the members the type declares alone, a `Priced(decimal Discount)` over an
`Entry(long Id)` came back with its id as the text the wire carries a long in (#2980). It is the same question as the
list's, what a twin ANSWERS with its bases resolved, so it is answered here: the map names every member the value
holds, with the arguments a derived type gave a generic base, and a derived twin whose members are its base's inherits
the one map and writes none.

The alternative was to merge the two maps in the browser, walking the prototype chain on each value. It costs every
page of every app the code and the walk, and cannot answer the generic base, whose own map is written once for every
argument.

## Who says it to the server

The source generator cannot: a referenced project reaches it as a reference assembly, with no bodies. eqc writes the
twins, from every project's source, and already hands the server `modules.graph.json` the same way. The file is
`_equantic/derived-members.json`, by assembly and by the type's metadata name, which is what reflection answers.

A served build that reuses a file's compile keeps what the compile said, so the file is whole after a save.

## What a page open across a deploy meets

A page loaded from the old build calls an action of the new one. A member that was stored and is now computed does not
arrive, and the old twin holds nothing for it. The wire has no version today, and every change of a type a page reads
has the same exposure: a member renamed, or removed. It is not made worse in kind, and it is not solved here.

## Non-goals

- The vocabulary's own values (a `Rect`'s `left`, `center`). Some of their twins are written by hand, and the list says
  what eqc wrote. They cross whole.
- What a pair, a tuple, a rectangular array or a package's type holds. The browser has no twin of the holder, so the
  server does not look inside it, and the values in it cross whole.
- A type whose JSON is not its members one by one: one with extension data, one that writes its derived types, one that
  reads its numbers from text. It crosses whole.
- What the browser sends back. A twin already writes its contract (`JsonContract`), and the server's type ignores what
  it computes.
- The projection of a service, which already carries only what the page reads.
