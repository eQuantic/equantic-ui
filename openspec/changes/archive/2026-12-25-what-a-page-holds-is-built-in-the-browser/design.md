# Design

## What was measured

Each holder on a served page, with the compiler, the runtime and the server of `main`, the page keeping it in a field
beside what its prefetch loads:

| What the page keeps | What the browser had |
|---|---|
| a `FormController` | `Add`, `Valid` and `Validate()` throw a null reference |
| a `FocusNode` | throws as the first is attached, in `FocusManager.show` |
| a `CodeEditorController` | throws as the page draws |
| a class of the app's with a private list, a basket | its section draws "This section could not be displayed" |
| a drawing beside the same drawing written again | `same False`, where .NET answers True (#2891) |
| a record that overrides a property its base stores | `circle False`, where .NET answers True (#2902) |

`main` moved while this was made: an object of the SDK's stopped crossing with #2771, and a value of the vocabulary comes back
as its own type with #2864, so a form, an editor and a drawing work there already. Over the `main` this lands on, with its
compiler, its runtime and its server, 141 of the 182 rows this change adds or touches in the compiler's suite fail, and 10 of
the 43 of the conformance suite: a class of the app's in each way a page keeps one, a collection of the app's own, the
overrides. A focus node has no DOM to be attached to in the conformance suite, so the pages that keep one of the SDK's
objects are started whole in a browser too (`tests/HydrationSite`).

## Prior art

**Flutter** makes the controller in the `State` and never restores it. A `RestorableTextEditingController`
(`packages/flutter/lib/src/widgets/restoration_properties.dart`) is built by `createDefaultValue`, and what goes to
the restoration bucket is `toPrimitives`, the text alone; `fromPrimitives` makes a new controller from that text. A
`FocusNode`, a `ScrollController` and a form's `GlobalKey<FormState>` have no restorable form at all: they are the
state's own, made in `initState` and disposed with it. A page that loads data makes its controllers from the data once
it is there.

**Blazor** persists data and rebuilds the rest. `[PersistentState]`
(`src/Components/Components/src/PersistentState/PersistentValueProviderComponentSubscription.cs`) writes a component's
property with System.Text.Json and reads it back the same way, constructor first and setters after, and an
`EditContext` is not persisted: `EditForm` makes it from the model on each side. A type JSON cannot carry needs a
`PersistentComponentStateSerializer<T>` of its own, and a value that does not serialize throws while the page renders.

**MAUI** has no server render, so nothing crosses.

All three agree: data crosses, and the object that works with it is made again by the code that made it the first
time. What we add is that the build says so. Flutter loses what is not restorable without a word, and Blazor finds out
when the page renders.

## Decisions

### 1. The SDK's objects are #2771's, and this is about the app's

What the SDK declares and nobody can make again from what it answers, a controller, a focus node, the navigator, is a hand
of the host: `HostHandRule` tells one by its public shape, the manifest leaves it out, and a prefetch that fills one in is
EQ2117 (#2771). An earlier draft of this change marked those classes with an attribute and refused them with EQ2021. Two
rules for one question would answer differently one day, so the mark is gone. The served pages it was proved with stay:
each one holds a controller beside what it loads, in the conformance suite and on a page the whole boot starts.

An app's class cannot be told by what it shows. Its author knows nothing of the wire, and a class with a private field is
as often an entity with its repository's version number as an object that works. eqc has its source, so it reads it.

*What it keeps.* A field is shown when it is a public auto-property's store, or when a public property answers with it as it
is. A cast between two values (`Score => (int)_score`), a text that stands in for null (`_name ?? "none"`), a view that is
no list's, and a type that shows less than the field's (`IReadOnlyList<ILine> Lines => _lines`, which System.Text.Json writes
as `ILine`s) say less than the field holds, so the field is the class's own. A private auto-property is a field by another
name. So are a captured parameter, a delegate, an event,
and the store a base keeps for a property the class answers alone.

### 2. The object the browser made stays

The component's constructor and initializers run on both sides, so where a field starts with an object the browser has one of
its own, of the very class, with its private state as its constructor left it. The server's was the same object until the
prefetch worked on it. So it stays, and is given what arrived: `hydrate` takes what the field holds beside the value. Where
no code of the server's puts another object in the member, the very object is given it (`{ same: … }` in the page's map),
since the component's constructor may have handed it on: `_shelf = new Shelf(_cart)`, a callback, a line that keeps the cart
it is of. Where some code may put another there, the object is copied before it is written, since the server's may be another
by then, and a static may hold this one. An untouched object crosses too: a key its constructor draws (`Guid.NewGuid()`) is
the server's in the browser. The objects of a list stay where the server's code leaves the list's makeup as it was, and so does
one an object that stays holds in its turn. A record and a struct are values, and are made anew.

A class makes one field over another in its constructor (`_totals = new Totals(_items)`), so a list, a set or a dictionary an
object that stays holds is emptied and filled, never replaced by the array that arrived. And the object is not asked its getters
on the way: one that fills a cache (`_index ??= new(Lines)`) did so from the empty lists, and kept it. What it holds is read from
its own slot, or from the field the map names.

An object only code both sides run makes (`_cart ??= CartOf(_lines)` in `Build`, EQ2021's own way out) is left out of the map. The
payload is read off the page that drew, so the member was there, and what crossed kept `??=` from ever running.

Where the field starts null there is no object to give anything to, and one is made by the class's constructor, as
System.Text.Json makes it: the one without parameters, or the one whose parameters are members of the class. A class no such
constructor exists for keeps the bare prototype.

Every member that arrived is then given through its setter, those the constructor took among them: a constructor that works
on its argument (`Percent = percent / 100`) would otherwise work on the server's answer a second time. A property that
answers with a field leaves the field with what arrived, which System.Text.Json does not do
(`JsonObjectCreationHandling.Populate` fills it in place): an aggregate exposing `Items => _items` is the ordinary shape of a
domain class, and its methods read the field. An override that only answers, over a base with a setter, is given nothing: the
value sent under its name is the override's answer, and the setter would write it over the base's store (#2902). A setter may
mark another member the wire carries (`IsDirty = true`), so once one ran the members that keep their own value are given it
again, and the fields last.

A member that is not in what arrived says nothing, so what the constructor gave it stays. `[JsonIgnore]` with a condition
left one out where the server's held a null or a default, and `EqJson` now writes it: the condition asks for a smaller
payload, and its price was a value nobody set.

*Alternatives.* Making a new object from the wire every time was the first draft of this change. It lost what the
constructor's object keeps, and refused or dropped the member wherever eqc had not seen the work that changed it, which was
worse than what `main` did: `main` adopted what arrived onto the object. Sending private fields was refused: a class keeps
private what its author did not mean to publish, and the page's source is public.

A class whose code the browser never runs crosses as data, and its module is not loaded. Where the component made one and no code
of the server's puts another in its place, the object it made is the one given the data, each member as a property of the
object's own over the class's getter, since the getter may work from what the browser has not got. A collection class of the app's
that the browser runs the code of is left as the object that holds it made it, and the rest of the object crosses. A getter that works its answer out
(`Total => Quantity * Price`) is data only while nothing the browser runs changes what it is worked out from, and one that
reads a static the app sets, the time or the culture is run from the start. A class that
holds its own kind, a comment and its replies, names itself inside its own spec, so every level is of the class.

Records and structs keep what #590 gave them: they are values, their twin is named wherever they cross, and a private field
of one never refuses it. A record is given what System.Text.Json gives one, so a member that answers alone over a base that
sets it is given to nothing, where a class's object is given what the server's held: a field such a member answers with is
given it.

### 3. A prefetch that puts in one what the browser needs is refused

`PrefetchAsync`, and what it calls, is the one part of a component the browser does not run before its first build. EQ2021 is
reported where that code leaves a field the class keeps other than the browser's own object has it, by assigning the member,
setting one of its members or calling a method that changes it, and only when code the browser runs reads that field. An
aggregate that shows its lists and keeps a version number for its repository is data to a page that draws the lists.

Three readings answer it, each over the source of the app and of the projects it references:

- **What the work changes** (`HeldChanges`): the fields a method called on the object changes, through the setters and the
  methods it calls and the overrides of the object's class. Work is found wherever the prefetch's code goes, a tuple, a
  pattern, a loop, a helper, a service, a method handed over by its name.
- **What construction gives back** (`Construction`): a field that holds the same in every object of the class, or that starts
  from a parameter the wire gives back, is the server's in an object made in the browser too. One that starts from the time
  or a new identifier is not. An object made in the very expression that gives it (`MadeInPlace`) had none of its methods run
  but what its constructor calls and its initializer's setters, so a counter only a press adds to does not refuse the page.
  One that comes from a local, a repository or a method of the app's may have had any.
- **What a setter does beside its value.** The browser gives a member through its setter, where what arrived is not what the
  object holds. What the setter works out from the value is then the server's too, and so is what it sets back to its start.
  A mark (`_dirty = true`) is not: `Rename` may write the field past the setter on the server, and the setter given the value
  there already runs on the server alone. So the mark is refused where the browser reads it, and the way out is the
  message's.
  A parameter is given back where the property that shows it holds what the constructor took, so not once anything worked on
  the object after it was made.
- **What the component's constructor did**, where the prefetch puts another object in: the browser's object is given what
  arrived on a copy, so it keeps what that constructor's calls left in it.
- **What the browser reads** (`BrowserCode`): the members of the component, and what they call, less what only the prefetch
  calls: a private helper no other code names is the server's, by the rule EQ2117 reads it. A call of a virtual or an interface
  member reaches each answer the source has to it, and an object .NET is handed is asked its text, its equality and its order.

A component handed whole to code the build has no source of (`loader.Fill(this)` of a package's loader) may have had anything
done to it. Refusing would fail a build over what may not have happened, and silence is what the issue asks against, so it is
a warning where the member is declared, and what the object shows crosses. A private member is warned of only where a public
method of the component works on it, since no other code reaches it.

The wire names no class either. A value held as an interface or an abstract class is refused where the browser calls it. What
the prefetch does to the class it may be of is read as if the member were declared of it, so `if (_held is Circle circle)
circle.Grow()` is refused for what `Circle` keeps. One held as a class others derive from is refused where the browser's code depends on which it is, a test, a cast, a typed loop,
an `OfType` or a `GetType()`, or a member one of them overrides, and the prefetch does not make it of the declared class
itself. `GetType()` of an `object` is not one: an `Equals(object other)` asks it of whatever it is handed. A collection of
the app's own crosses as the list of its items, and is refused where the browser calls what the class declares.

A Server Action answers by the same rule, and is refused at the type it declares: there is no object in the browser to keep,
so all the class keeps to itself has to come from its construction.

The message names the member, the field it keeps and the member that reads it, and the way out: keep what was loaded in a
field, and make the object from it where both sides run, `_cart ??= CartOf(_lines)` in `Build`, once `_lines` is there, since
the server builds a page before its prefetch to find what loads, and again after it.

EQ2117 is the generator's and reads what a call says of itself, since a compilation sees no body in a referenced assembly
and the editor wants its answer as one types. EQ2021 is eqc's and reads the bodies, the class's own and those of the
projects the app references, because its question is what the browser's code reads.

*What it does not say.* A `ServerTopic<T>`'s payload is described with no question to a component, so a class of the
app's in one arrives as data, each member as C# types it. An object no code of the server's works on is not asked what it keeps
to itself, so a private key its constructor draws is one in the browser and another on the server. Two members that share a list, or an object, hold one each once hydrated, since the wire
carries two values and no reference. A value that holds itself through its public members does not serialize: the server's
log names the member it leaves out. A setter that works a field out from its value, given on the server the value the field behind it holds already, ran
there and not in the browser: `Label = "n" + value` for a name set to the empty text it starts with keeps no label.

### 4. A vocabulary value sends what it was built with

`EqJson` writes no member of a vocabulary type that has no setter and no store, where the type shows all it holds. The
twin derives it, and a test holds each one to a getter of the twin. Two stay: the member that says which kind of a closed
hierarchy the value is, which nothing else on the wire does, and what answers for a field no other property shows, a
gradient's stops. An app's own types keep every public member, since a page may read one eqc wrote as data.
