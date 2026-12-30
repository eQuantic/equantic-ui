# hydration-contract Specification

## Purpose
What a component rendered on the server carries to the browser so that its first build there draws
what the server drew: which of its values cross, under which name and in which shape, and what the
build refuses because it cannot cross.

## Requirements

### Requirement: A value crosses under the name the browser reads it by

Every value a component carries to the browser SHALL cross under the name its browser-side code reads
it by, whether the C# declares it as a field, an auto-property or a captured primary-constructor
parameter, for a server render and a client navigation alike. So SHALL each member of a value it carries, at any depth, in a
page's state, in what a Server Action answers and in a topic's payload: the name is the twin's, whatever capitals the C# name
starts with, and whatever name `[JsonPropertyName]` gives the member in JSON of the app's own, which SHALL keep it. A member
and the one it overrides or hides SHALL cross as one, the value's own, or not at all where `[JsonIgnore]` keeps the value's own
off the wire, and two only a case apart SHALL cross as two, in an action's argument too, which is otherwise read in whatever
case a client writes a name. What `[JsonExtensionData]` marks SHALL
cross under its member's name like any other dictionary.

#### Scenario: An auto-property a prefetch fills

- **WHEN** a page declares `public long Downloads { get; private set; }`, its `PrefetchAsync` sets it to
  `42`, and its `Build` writes `Downloads`
- **THEN** the served HTML shows `42`, and the browser's first build after hydration shows `42` too,
  where it showed the property's default before

#### Scenario: A captured primary-constructor parameter a prefetch rewrites

- **WHEN** a component `Quote(string symbol)` is built with `"acme"`, its `PrefetchAsync` sets
  `symbol = "ACME"`, and its `Build` writes `symbol`
- **THEN** the browser's first build writes `ACME`, as the server did

#### Scenario: The same names on a client navigation

- **WHEN** the browser navigates, without a reload, to the page with the auto-property above
- **THEN** the state the router receives carries `42` under the name the page reads, and the page draws
  `42`

#### Scenario: A member that starts with two capitals

- **WHEN** a page's prefetch, or a Server Action, answers `record Product(long ID, string SKU, decimal URLPrice)`
- **THEN** the browser's `ID`, `SKU` and `URLPrice` answer what the server's did, the `long` past 2^53 and the `decimal` exact

#### Scenario: A member named for the app's own JSON

- **WHEN** a class that crosses has `[JsonPropertyName("sku_code")] public string Sku { get; set; }`
- **THEN** `Sku` answers in the browser what it does on the server, and the app's own `JsonSerializer.Serialize` writes `sku_code`

#### Scenario: A computed member named for the app's own JSON

- **WHEN** a Server Action answers a record with `[JsonPropertyName("sum")] public int Total => Qty * Price`
- **THEN** its response holds neither `sum` nor `total`, and the page's `Total` answers what the server's does

#### Scenario: An override of a member named for the app's own JSON

- **WHEN** a base has `[JsonPropertyName("display_name")] public virtual string Name`, and the value that crosses overrides it
- **THEN** the value crosses with one `name`, and the browser's `Name` answers what the override did on the server

#### Scenario: An argument with two members only a case apart

- **WHEN** an action takes a class with `long ID` and `int Id`, and the browser calls it with `{"iD":"5","id":6}`
- **THEN** the action's `ID` is 5 and its `Id` is 6, where the call was refused

#### Scenario: Extension data with an entry named as another member

- **WHEN** a record with a `Qty` of 2 and a `[JsonExtensionData]` dictionary that holds `qty` and `x` is in a page's state
- **THEN** the browser's `Qty` is 2, and its dictionary holds both entries

### Requirement: A server service crosses only as what the browser reads of it

A value a page receives from the server's container SHALL NOT be written into the page whole. What
crosses SHALL be its projection: null when it is null, and otherwise only the members the page's
browser-side code reads, each in the same shape. This holds when the page reads the service directly,
through a member the page assigned it to, and through a child component it passes the service to. A
read SHALL end at a value that crosses whole: a scalar, or a list, a dictionary, a set, a sorted set,
a queue, a stack or a linked list of scalars, which the browser rebuilds as its own collection. Any
other value, a struct or a pair included, SHALL be read member by member.

#### Scenario: Only whether it is null

- **WHEN** a page takes `SiteIdentity? identity` from the container, where `SiteIdentity` has an
  `Authority` property, and its `Build` reads only `identity is null`
- **THEN** the served HTML contains no value of any `SiteIdentity` member, and the browser's first build
  takes the same branch the server took

#### Scenario: A null service

- **WHEN** the same page is served with no `SiteIdentity` registered
- **THEN** the browser's first build takes the null branch, as the server did

#### Scenario: One member read through a field

- **WHEN** a page's constructor assigns `_options = options` from a container-provided `SiteOptions`
  with `Title` and `ApiKey`, and its `Build` writes `_options.Title`
- **THEN** the served HTML carries the title and not the API key, and the browser's first build writes
  the title

#### Scenario: A dictionary of longs

- **WHEN** a page writes `report.Prices["a"] * 2`, where the container-provided `report` holds a
  `Dictionary<string, long>` as `Prices`
- **THEN** the dictionary crosses whole, and the browser's first build writes the number the server
  wrote

#### Scenario: A set of roles

- **WHEN** a page writes `report.Roles.Contains("admin") ? "admin" : "member"` and `report.Roles.Count`,
  where the container-provided `report` holds a `HashSet<string>` as `Roles`
- **THEN** the build succeeds, the set crosses whole, and the browser's first build writes what the
  server wrote

#### Scenario: Read by a child component

- **WHEN** a page passes `identity` to a child component whose `Build` writes `identity.DisplayName`
- **THEN** the served HTML carries `DisplayName` and no other member of `SiteIdentity`, and the child
  draws it in the browser

### Requirement: A dependency the browser resolves itself never crosses

A constructor parameter whose type is an interface from outside `System` SHALL NOT cross: the browser resolves
its own implementation of a service, and of an interface marked `[NotAService]` where the container builds the page.

#### Scenario: A clock

- **WHEN** a page takes `IClock clock` and starts `clock.Every(TimeSpan.FromSeconds(1), Tick)` in the
  browser-side code
- **THEN** the served HTML carries nothing for `clock`, and the browser's twin resolves its own `IClock`

### Requirement: A service the build cannot project fails the build

The build SHALL refuse with EQ2114, an error, a page whose browser-side code uses a value from the
server's container in a way the projection cannot follow: a method of it called with an argument that changes in
the browser, the value passed where the analysis cannot see what is read of it, or a member a .NET type
declares read on a value that does not cross whole (the `Count` of a list or a set of objects, a
pair's `Value`), which the browser answers from its own form of that type. The message SHALL
name the page, the value, the expression where the analysis stopped, and the way out: deciding on the
server in `PrefetchAsync` or a `[ServerOnly]` member and keeping the result in a field, or a
`[ServerAction]` when the browser's state is an input.

#### Scenario: A call with an argument from the browser

- **WHEN** a page takes `ProductRepository repository` from the container and a handler calls
  `repository.Find(_selectedId)`
- **THEN** the build fails with EQ2114 naming the page, `repository` and `repository.Find(_selectedId)`

#### Scenario: The count of a list of objects

- **WHEN** a page writes `report.Items.Count`, where the container-provided `report` holds a
  `List<Product>` as `Items`
- **THEN** the build fails with EQ2114 naming `report.Items.Count`

#### Scenario: A value the analysis cannot follow

- **WHEN** a page's `Build` passes a container-provided `SiteIdentity` to a method of a referenced
  assembly the build has no source for
- **THEN** the build fails with EQ2114 naming the call

#### Scenario: Used only on the server

- **WHEN** the same repository is read only inside a `[ServerOnly]` `PrefetchAsync`
- **THEN** the build succeeds, and nothing of the repository crosses

### Requirement: The payload carries only what the build described

The server SHALL write a component's state only as the build described it, in the assembly's hydration manifest
and in the file eqc writes beside the bundle ("What a base of another project loads crosses"). A component whose
type neither describes SHALL carry no state, and a value the server's container hands out as a service,
registered as its own type or as an interface or a base type it derives from outside `System`, SHALL never
be written whole, whatever the description says.

#### Scenario: A service behind a field typed object

- **WHEN** a component's field is declared `object`, so the build describes it as data, and at run time
  it holds an instance of a type the container registers as a service
- **THEN** the served HTML carries nothing for that field, and the server logs which field it left out
  and why

#### Scenario: A service registered under an interface it implements

- **WHEN** that field holds an instance the container hands out only under an interface its type
  implements, as `AddSingleton<IAccountView, AccountSecrets>()` registers it
- **THEN** the served HTML carries nothing for that field, and the server's log names the interface

### Requirement: A collection crosses as the class the browser's code reads

A component's value of a collection type the browser holds as one of its own classes SHALL reach the
browser's code as that class, whatever the server's serializer wrote: a `HashSet`, an `ISet` or an
`IReadOnlySet` as a set, and a `SortedSet`, a `Queue`, a `Stack` and a `LinkedList` as the
runtime's. Each element SHALL be hydrated by its own type, and the collection SHALL enumerate and
take its elements in the order it does on the server, a sorted one in its element type's order. A set
or a dictionary SHALL NOT cross when the browser's copy would answer differently: one holding a
comparer other than its element type's default equality (or the ordinal one, for a string), a sorted
one holding a comparer other than its element type's default order, read through a wrapper as well,
and, in a member the browser rebuilds as a set or a dictionary, one of a class whose equality cannot
be read. The server SHALL leave it out and log it; in a projected value, only the read that ends at it
SHALL be left out.

#### Scenario: A set a prefetch loaded

- **WHEN** a page's `PrefetchAsync` sets a `HashSet<string>` field to `admin` and `editor`, and its
  `Build` writes `_roles.Contains("admin")` and `_roles.Count`
- **THEN** the browser's first build after hydration, and after a client navigation, writes `True` and
  `2`, as the server did

#### Scenario: A stack keeps its top

- **WHEN** a prefetch pushes 1, 2 and 3 onto a `Stack<int>` field, and the page writes `_stack.Peek()`
- **THEN** the browser writes `3`, as the server did

#### Scenario: A sorted set keeps its order

- **WHEN** a prefetch adds `b`, `B` and `a` to a `SortedSet<string>` field and `10m`, `9m`, `1.0m` and
  `1.00m` to a `SortedSet<decimal>` field, and the page writes each one out in a loop
- **THEN** the browser writes `a`, `b`, `B` and three decimals in the order `1`, `9`, `10`, as the
  server did

#### Scenario: A set with its own comparer

- **WHEN** a prefetch sets a `HashSet<string>` field to one made with `StringComparer.OrdinalIgnoreCase`,
  an `IReadOnlySet<string>` field to a case-insensitive `ImmutableHashSet` or to a set of the app's own,
  or a `SortedSet<string>` field to one ordered by `StringComparer.Ordinal`
- **THEN** the served payload carries nothing of that field, and the server's log names it

#### Scenario: A projected value keeps the rest

- **WHEN** a container-provided value the page reads holds a name and a case-insensitive set
- **THEN** the served payload carries its name and nothing of the set, and the server's log names the
  read

#### Scenario: A queue of longs

- **WHEN** a prefetch enqueues `9007199254740993` and `2` on a `Queue<long>` field, and the page writes
  `_queue.Peek() + 1`
- **THEN** the browser writes `9007199254740994`, as the server did

### Requirement: The manifest describes in a workspace the app a build describes

The hydration manifest SHALL read only the declarations the app's compilation holds, so that a
referenced project yields the same manifest and the same diagnostics whether it arrives as metadata,
as a command-line build hands it over, or as another compilation, as the workspace of `dotnet watch`
or of an IDE hands it over. What such a project declares is eqc's to describe ("What a base of another
project loads crosses").

#### Scenario: A page on another project's base

- **WHEN** a page taking a server value derives from a class declared in a referenced project, and the
  project is passed once as metadata and once as a compilation reference
- **THEN** both runs write the same manifest, which projects the value's `Title`, and neither reports
  CS8785

#### Scenario: A server value handed to another project's method

- **WHEN** a page hands a server value whole to a method declared in a referenced project, passed both
  ways
- **THEN** both runs report the same EQ2114, that the build does not have the method's source

### Requirement: A record crosses as its twin

An in-source record or struct that crosses into the browser, as a Server Action's result, a page's
state, a topic's payload or a member of any of them, SHALL be rebuilt on its twin whether or not any of
its members needs coercion, so its methods, its equality and `with` work on it there.

#### Scenario: A record none of whose members needs coercion

- **WHEN** a Server Action returns a `record Notice(string Text)` that declares a method
- **THEN** the browser receives a `Notice`, and the method answers on it as in C#

#### Scenario: A record held by a record

- **WHEN** a record that crosses holds another record among its members
- **THEN** the one it holds is rebuilt on its own twin too

#### Scenario: A generic record

- **WHEN** a `Box<long>` crosses, where `record Box<T>(T Value)`
- **THEN** its `Value` arrives as a long: the constructed type's members describe it, since the twin's
  own map cannot know `T`

### Requirement: A served page is built at the browser's density and hydrates at it

The server SHALL build a page at the density the browser's pointer asks for, as the browser reported
it, and SHALL say in the page's configuration which density it used. Hydration SHALL lower at that
density, and when the browser's own differs SHALL switch the whole page to it at once. A client
navigation's server data SHALL be found in the tree built at the same density.

#### Scenario: The first request of a session under a mouse

- **WHEN** a page is requested with no density cookie and hydrated under a fine pointer
- **THEN** it is served Comfortable, hydration adopts it as served, the whole page then switches to
  Compact together, and the session cookie says compact

#### Scenario: Every later request

- **WHEN** the same session requests a page again
- **THEN** the server builds it Compact, the configuration says so, and nothing switches

#### Scenario: A client navigation into a page that composes by its density

- **WHEN** a compact session navigates to a page whose components differ by density
- **THEN** the navigation carries the server data of the components the compact tree holds

### Requirement: A bridge's subtree reads one theme

A `VisualNodeComponent` given a theme SHALL lower its whole subtree in that theme and that type scale
in the browser, a stateless component included, as the server does, and SHALL leave the ambient ones as
it found them.

#### Scenario: A stateless component under a themed bridge

- **WHEN** `new VisualNodeComponent(new Checkbox(false), custom)` renders in the browser, `custom.borderStrong` being green
- **THEN** the checkbox's box is drawn with that green, and the ambient theme is the same after the render

### Requirement: A value no enum member names crosses as the browser holds it

A value of an enum that is not a flags one SHALL cross from the server to the browser as the browser holds it: a member's name as that name, and a value no member names as the number, or the BigInt for an enum over a long, as a field, as a collection's element and as a dictionary's key.

#### Scenario: An unnamed value in a field

- **WHEN** a page's prefetch sets a field to `(CrossingRank)7` and the browser compares it with `(CrossingRank)7`
- **THEN** the comparison answers true, as on the server; the browser could not draw the page

#### Scenario: An unnamed value over a long

- **WHEN** the field holds `(CrossingTier)4611686018427387905` of an enum over a long
- **THEN** the browser holds the BigInt with every digit

### Requirement: Hydration adopts the server's element with the client's attributes and text

When hydration finds the server's markup with the structure of the client's tree, it SHALL keep each
element the server wrote and SHALL make it carry the client's attributes: an attribute the client's
tree names SHALL have the client's value, and one the client's tree does not name SHALL be removed,
except a framework marker (`data-eq-*`), which SHALL stay, and except a field's `value` or
`checked` the person already changed before the runtime loaded, which SHALL stay as the person left
it. A text node SHALL carry the client's text, and one the server wrote in an element the client draws with no words SHALL leave the
document, but for one in a custom element, which its script wrote, and one in an editable element, which a person typed. Words an element built in C# says itself (`HtmlNode.TextContent`) are words the client draws, before the element's children,
as the server writes them. The first render after hydration SHALL then find nothing the DOM does not already say.

#### Scenario: A button the server drew disabled for a capability it does not have

- **WHEN** the server renders a button disabled because the capability it gates on is unavailable
  there, and the browser's tree, built with the real capability, says it is enabled
- **THEN** after hydration the same button element is enabled, and its listeners are attached

#### Scenario: An attribute only the client knows

- **WHEN** the client's tree names an attribute the server did not write, a link's `href` or an
  `aria-current`
- **THEN** after hydration the element carries it with the client's value

#### Scenario: A text the client writes otherwise

- **WHEN** a text node the server wrote holds other text than the client's tree
- **THEN** after hydration it holds the client's

#### Scenario: A line the client draws with no words yet

- **WHEN** the server wrote "Last saved 10:42" in a line the client draws empty, and the client then writes "Saved" in it
- **THEN** the line reads "Saved", and is empty when the client empties it

#### Scenario: What a person typed before the runtime loaded

- **WHEN** an app draws an editable `div` with no words, and a person types "Dear Ana" in it before the runtime loads
- **THEN** it still reads "Dear Ana" after hydration, and after the next render

#### Scenario: An element of the escape hatch that says its words itself

- **WHEN** a page's `Render` returns a heading whose `TextContent` is "About us" and no children
- **THEN** the heading reads "About us" after hydration and when the browser draws the page by itself, and the page's next words
  replace it

#### Scenario: A framework marker the client does not repeat

- **WHEN** the server wrote a `data-eq-*` marker on an element and the client's tree does not name it
- **THEN** the marker is still on the element after hydration

#### Scenario: A field the person used before the runtime loaded

- **WHEN** a person types in a served field, or ticks a served box, before hydration, and the
  client's tree gives that field another value
- **THEN** after hydration the field holds what the person typed or ticked, while a field nobody
  used takes the client's value

### Requirement: Every component a page composes is named where it builds

The browser SHALL name every component a page composes, with or without state, where the lowering
builds it, by its type and its ordinal among the components of that type in depth-first order, as the
server's realizer names it. The first tree the browser builds, on the first load and on a client
navigation alike, SHALL adopt for each component only the entry that names it.

#### Scenario: A page that mixes components with and without state

- **WHEN** a page composes components without state and with state, one inside the other and side by
  side, and the server sent an entry for each
- **THEN** each component adopts its own entry

#### Scenario: A navigation lands

- **WHEN** a client navigation mounts a page whose nested component without state holds a component
  with state, over a page that composed the same types
- **THEN** each component of the new page adopts the entry the new payload names it by, and none shows
  the previous page's

### Requirement: Hydration records what the browser drew differently

Hydration SHALL record, in its result, each text and attribute of the server's markup it wrote the client's
over, and each element or text the server wrote past the client's children, with the element's path, what the
server wrote and what the client's tree says. The classes of an element SHALL be compared as a set, and a
`data-eq-*` marker SHALL be no difference. The first load SHALL write what it did on `window.__EQ_HYDRATION__`:
the page the server drew, the page the router chose, whether the markup was adopted, why it was drawn over,
and the differences.

#### Scenario: A label the client draws empty

- **WHEN** the server wrote `<p>Our cakes</p>` and the client's tree holds that paragraph with an empty text
- **THEN** the result records a text difference at the paragraph, 'Our cakes' on the server and '' in the client

#### Scenario: Classes in another order

- **WHEN** the server wrote `class="b a"` and the client's tree says `class="a b"`
- **THEN** the result records no difference

#### Scenario: Every page of the dashboard sample

- **WHEN** each page of `samples/DefaultUIDashboard` is hydrated at 1280 and at 400 pixels
- **THEN** none records a difference or an error

### Requirement: A vocabulary value crosses with what it was built with, as an app's build reads it

A get-only member of a value that crosses SHALL be data when the value stores it or when the widest constructor of
the type the value is built as, or of the type that declares it, is handed it by name and type, counting only the
constructors every build sees: all of a type in source, the public ones of a type read from metadata. The answer SHALL
be the same whether the build reads the vocabulary from its reference assembly, as an app's build does, or from its
implementation.

#### Scenario: A mask held in a page's state

- **WHEN** a page's state holds a `RadialOpacityGradient` built with a stop at 0.35, and the page is served and
  hydrated, read from the reference assembly as an app's build reads it
- **THEN** the stop's offset in the browser is the single 0.35f, and `Stops[0].Offset == 0.35f` answers true there
  as on the server

#### Scenario: The vocabulary from both assemblies

- **WHEN** every concrete public type of the vocabulary is described for hydration from its reference assembly and
  from its implementation
- **THEN** the two descriptions are the same

#### Scenario: A closed hierarchy's base read from metadata

- **WHEN** a field is declared as `OpacityGradient`, whose only constructor is `private protected`, and holds a
  radial mask
- **THEN** the base's own entry holds only what the base stores, and the radial kind's entry carries its stops

#### Scenario: An abstract record in source

- **WHEN** an app's abstract record stores a float handed to its protected constructor behind a computed get-only
  member, and a value of a record deriving from it crosses
- **THEN** the member is data, and crosses as a single

### Requirement: A served page hydrates with motion as the server wrote it, then settles

The server SHALL build a page with no request for less motion, since it cannot know the browser's.
Hydration SHALL build with the same answer, for every component's context and for everything of the
runtime that rests under the setting, so it adopts the served markup as it is. When the browser
reports that the person prefers reduced motion, the whole page SHALL then render once at that answer,
before its next painted frame. The SDK SHALL set no cookie for it.

#### Scenario: A page that composes by the setting, under a browser that asks for less motion

- **WHEN** a served page whose component shows one node under less motion and another without is
  hydrated in a browser that reports `prefers-reduced-motion: reduce`
- **THEN** hydration reports no difference from the served markup, and the page then shows the
  resting node

#### Scenario: An animated value on a served page, under the same browser

- **WHEN** a served page holding an `AnimatedBuilder` with `from: 0` and `value: 1` is hydrated in a
  browser that reports `prefers-reduced-motion: reduce`
- **THEN** hydration reports no difference from the served markup, and the builder is then handed 1

#### Scenario: A browser with no preference

- **WHEN** the same page is hydrated in a browser that reports no preference
- **THEN** the page renders once, and no cookie was set

### Requirement: A rectangular array crosses with its lengths

A component's value of a rectangular array type SHALL cross as the length of each dimension beside its elements, in the
order .NET enumerates them, and SHALL reach the browser's code as the class that holds one, each element hydrated by its
own type. An array with no element SHALL keep the length of every dimension.

#### Scenario: A grid a prefetch loaded

- **WHEN** a page's `PrefetchAsync` sets a rectangular field, and its `Build` reads an element, `Length` and `GetLength`
- **THEN** the browser's first build writes what the server wrote, where the document carried nothing of the field

#### Scenario: An array with no row

- **WHEN** a `new int[0, 3]` crosses
- **THEN** its `GetLength(1)` is 3 in the browser

### Requirement: A served page hydrates in the mode the server answered, then settles

Hydration SHALL build with the mode the server built the page with: the one the page's `color-scheme` states, or light
when the page follows the system. When the page has hydrated, the components that read `context.AppMode` SHALL build once
at the browser's answer if it is another, before the page's next painted frame, and no other component SHALL build for
it. The page's colors SHALL be right from its first byte, since the browser resolves them.

#### Scenario: A first visit under a dark system

- **WHEN** a page that shows a switch built from `context.AppMode`, whose app declared no mode, is served to a browser in dark mode with no cookie
- **THEN** hydration reports no difference from the served markup, the switch then marks dark, and nothing else builds

#### Scenario: A visitor who chose

- **WHEN** the same page is served to a visitor whose cookie says dark, under a system in light mode
- **THEN** the served switch marks dark, and no component builds after hydration

### Requirement: A value declared as a closed set crosses as the kind it holds

A value that crosses under a declared type that is a closed hierarchy of the vocabulary (an abstract record whose
kinds are all in its own assembly and which names its kind as data) SHALL be written with the members of the kind
it holds, and a list of such values element by element, by one writer that finds the hierarchies in the assembly.
The browser SHALL revive each as its kind's twin. A solid brush SHALL cross as the token it holds.

A Server Action's argument SHALL read a brush back as the kind its `brushKind` names, a bare token as a solid, with
every member it was written with, and SHALL answer what a kind refuses as it answers any malformed argument. The
browser SHALL write a brush as the server reads it.

#### Scenario: Every kind of brush

- **WHEN** a page's state holds one brush of each kind, and the page is served and hydrated
- **THEN** each is, in the browser, the twin of its kind with every member it was built with

#### Scenario: A layered brush

- **WHEN** a page's state holds `Brush.Layered(colour, new GridPattern(56, line), Brush.Linear(GradientDirection.ToRight,
  a, b))`
- **THEN** the browser's layers are a solid, a grid with its cell of 56 and a linear gradient with its two stops, in
  that order, and lowering it there writes the bytes the server wrote

#### Scenario: A fill that is a colour

- **WHEN** a box's style with `Background = theme.Surface` crosses
- **THEN** its background on the wire is the token's own form, byte for byte what it was before

#### Scenario: A colour that stops elsewhere

- **WHEN** a box's style with `Background = new SolidBrush(theme.Surface) { ClipTo = BoxArea.Padding }` crosses
- **THEN** its background carries its kind, its colour and both areas, and the browser rebuilds a solid that stops
  at the padding edge

#### Scenario: A brush a Server Action is handed

- **WHEN** a style of each kind of brush, a clipped colour and a layered brush clipped as a whole is written and read
  back with the options the Server Action endpoint reads arguments with
- **THEN** writing what was read gives the bytes that were written

### Requirement: What the server loaded stays with its component

In a tree the page keeps, the element a component's server data landed on SHALL keep it: every fresh instance built there
SHALL take it, wherever the element's key moves it, while the component is handed what it was handed when the data
landed. A fresh instance handed anything else SHALL take the data loaded for a component of its type handed the same key
and arguments, where the page carries one, and otherwise SHALL keep what its element holds. A component with state keeps
its instance in its place, and so what it loaded. A member its parent hands another value than it did when the data
landed SHALL hold the parent's value.

A member its parent hands an object SHALL stay that very object where what was loaded says what the object said when it
was handed, so that what the page or the component does to it the other sees, as in .NET. Where what was loaded says
something else, leaves out a member the object holds, or cannot be told from one that does, the member SHALL hold what
was loaded until its parent hands it another value. An object of a class of the app's that the server's code worked on and
gave no other in place of SHALL be given what was loaded itself, so the page shows it too, and only once the member is to
hold it: asking what it says SHALL change nothing in it. The object SHALL be read by the members the page carries of it,
against the page's own text, and against what the browser rebuilds from it by its C# type: a float, a record with a
member no page carries, and one kept behind its base's type, are the parent's too. An object SHALL be the argument it
was, whatever the page and the component have done to it since, for an element that stays, for one a navigation reaches
and for a component that left and comes back, though it says what another component was loaded with, or what the one
before it in its place was handed. What lands SHALL be the instance's own: a list, a dictionary, a set, a record and one
inside another. What an instance does to it SHALL change neither what the page carries nor what another instance takes.

The build SHALL say which members a parent hands a component: a captured parameter, a member other code can set, and one
construction makes from an argument, but for a delegate and a dependency a constructor takes. Construction is an
initializer, a constructor of the component or of its bases, and a setter other code can reach, followed through the
calls that hand an argument to a member and through a member made from another one. Any other member SHALL hold the
server's value on every build, and so SHALL one that starts from a value made on each build and that the prefetch
assigns, whoever can set it, unless an argument alone settles that start or a method a constructor calls may. An argument that never crosses SHALL be told by its instance. The build SHALL say too which of the
members a parent hands the component's code on the server writes: its prefetch, a server-only method, or a method of the
component one of them calls, as the component overrides it. Where that code hands the component itself on, any of them SHALL count as written.

A component with state that found no data on its first build SHALL keep its own state when its arguments change.

A client navigation that keeps an element SHALL hand it the new payload's entry loaded for what it is handed, wherever
the page had moved it, or else the one loaded for what it was handed when its data landed, beside which an argument its
parent changed since SHALL stay. An element the payload has neither for SHALL keep its own. An entry SHALL go to no
other component while it still answers for the one its name was last loaded for, since it carries neither a key nor an
argument that never crosses, and a component of the page SHALL take the entry of the place the server drew it at. The
name an element's own data came by SHALL be asked first, for an object as it said when the data landed and as it says
now. A member the server's code writes carries what was loaded, so it SHALL NOT refuse an entry by itself: among the
entries that may answer, the one that says the most arguments as they were handed, or as the server last wrote them,
SHALL be taken.

A component that comes to the page with a navigation SHALL take what the server loaded for it then, whatever the page had
done to its objects before, but for an object the payload says as it said when its data last landed, which SHALL stay the
page's.

#### Scenario: A keyed list reorders

- **WHEN** a page serves `acme=10` and `beta=20`, each row a stateless component that loaded its price and carries its
  symbol as its `Key`, and a press reverses the list
- **THEN** the page shows `beta=20` and then `acme=10`, where it went on showing `acme=10` first

#### Scenario: The first row leaves

- **WHEN** a press removes `acme` from the same list
- **THEN** the page shows `beta=20`, where it showed `acme=10`

#### Scenario: The rows carry no key

- **WHEN** a press removes `acme`, or reverses the list, and the rows carry no `Key`
- **THEN** every row left shows the price loaded for its own symbol

#### Scenario: A row the server never drew

- **WHEN** a press inserts `new` before them
- **THEN** the page shows `new=0`, `acme=10` and `beta=20`, where the new row showed `acme=10`

#### Scenario: A known limit, a new row with no key where a place holds data

- **WHEN** a press inserts `new` before them and the rows carry no `Key`
- **THEN** `new` shows the 10 loaded for `acme`, since nothing tells it from a row whose argument changed, and `acme`
  and `beta` show their own

#### Scenario: An argument changes

- **WHEN** a press marks another row as chosen, an argument of the same component
- **THEN** both rows show the mark their page hands them, and each keeps the price it loaded

#### Scenario: A row returns

- **WHEN** a press removes `acme` and the next one adds it back after `beta`
- **THEN** the page shows `beta=20` and then `acme=10`

#### Scenario: A row returns past every place the server drew

- **WHEN** a press replaces `acme` with `new` at the end of the list and the next one adds `acme` after it
- **THEN** the page shows `beta=20`, `new=0` and `acme=10`

#### Scenario: A section closes and opens again

- **WHEN** a component without a key leaves the page and the same one returns to its place
- **THEN** it shows what the server loaded for it

#### Scenario: A member starts from the time of the build

- **WHEN** a component's field starts from `DateTime.UtcNow`, its prefetch sets it, and its page builds again
- **THEN** it shows the time that was loaded

#### Scenario: A property starts from the time of the build, beside a constructor that is not followed

- **WHEN** a component's prefetch sets a public property that starts from `DateTime.UtcNow`, and its constructor hands
  its argument to a method of the component
- **THEN** the property shows the time that was loaded on every build

#### Scenario: An argument fills a member through a call

- **WHEN** a constructor writes `_tags.AddRange(tags)`, and the page hands the component other tags
- **THEN** it shows the tags its page hands it

#### Scenario: A component with state is handed another one's arguments

- **WHEN** a component with state that the server never drew holds what the reader typed, and its page hands it the
  arguments of one the server loaded
- **THEN** it keeps what was typed

#### Scenario: A navigation under a layout that reordered its list

- **WHEN** a layout's list of loaders was reversed, and a link brings `acme=11` and `beta=21`
- **THEN** the page shows `beta=21` and then `acme=11`, with a key on the rows or without one

#### Scenario: A navigation draws another row at the place of one the layout keeps

- **WHEN** a layout keeps `acme`, and a link brings `zeta=5` at the place `acme` was drawn at and nothing for `acme`
- **THEN** the page shows `acme=10`, where it showed `zeta=5` in the row of `acme`

#### Scenario: A navigation under a layout that had marked a row

- **WHEN** a layout marked `acme` as chosen, and a link brings `acme=11`, loaded for a row that is not
- **THEN** the page shows `acme=11` with the mark, where the navigation took the mark off

#### Scenario: A navigation under a layout that added a row like another

- **WHEN** a layout added, before `acme`, a row the entry of `acme` does not tell from it, by its key or by an argument
  that never crosses, and a link brings `acme=11` and `beta=21`
- **THEN** the new row shows nothing loaded, `acme` shows 11 and `beta` shows 21, where the place alone handed the new
  row the 11 and `acme` the 21 of `beta`

#### Scenario: The page could set what the server loads

- **WHEN** a layout's row loads its price into a property other code can set, and a link brings another price
- **THEN** the row shows the price the link brought, from 0 to 11 as from 10 to 11

#### Scenario: The server spells an argument its own way

- **WHEN** a row's prefetch writes `Symbol = Symbol.ToUpperInvariant()`, and a link draws another row at its place and
  moves its own to the next one
- **THEN** the row shows what was loaded for it at its new place

#### Scenario: A row is away while a navigation loads it again

- **WHEN** a layout removed `acme`, a link brings `acme=11`, and the layout adds `acme` back after `beta`
- **THEN** it shows 11

#### Scenario: A layout builds while a navigation is on its way

- **WHEN** a layout draws a component that loads on the server over an item, keyed by the item, and builds again with
  the next item while a navigation to its page is on its way and before that page's data arrives
- **THEN** the component shows the next item with its own defaults, never what was loaded for the page before, and shows
  what was loaded for the next item once the navigation brings it

#### Scenario: A known limit, a layout's stateless component with no key

- **WHEN** the same component is stateless and carries no `Key`
- **THEN** it shows the next item beside what was loaded for the last one, as an argument the page changed does, until
  the navigation brings its own

#### Scenario: A component adds to the list its page handed it

- **WHEN** a component that loads on the server takes its page's list as an argument, its prefetch leaves the list
  alone, and a press in the component adds to it
- **THEN** the page and the component both show what was added, where the page showed the list as it had been

#### Scenario: The prefetch adds to the list its page handed it

- **WHEN** a component's prefetch writes `symbols.Add("beta")` over the list it was handed
- **THEN** the component shows `beta` on every build, and the page's own list stays as the page made it

#### Scenario: A known limit, a component with state that takes its page's configuration

- **WHEN** a component with state overrides `AdoptConfig` to take the list of the next instance, its prefetch wrote
  `symbols.Add("beta")` over the first one, and its page builds again
- **THEN** it shows the page's own list, which the browser never ran a prefetch over

#### Scenario: A component that packed into its page's list comes back

- **WHEN** a component that loaded `Lisbon` adds to the list its page handed it, and the page removes the component and
  draws it again with the same list
- **THEN** it shows `Lisbon` beside the list as it is now

#### Scenario: The prefetch works on a basket its page handed it

- **WHEN** a component's prefetch calls `basket.Add("found")` on the `Basket` its page handed it, and the page adds `salt` to
  that basket and builds again
- **THEN** the page and the component both show `found` and `salt`, on the one basket

#### Scenario: A page that makes the basket on each build

- **WHEN** the same component is handed a `new Basket("tea")` on every build of its page
- **THEN** every build shows `found`

#### Scenario: The prefetch rounds a number

- **WHEN** a page hands a component a list with the double `0.1 + 0.2`, and its prefetch rounds it to `0.3`
- **THEN** the component shows `0.3` on every build

#### Scenario: A component packs into its list what another one was loaded with

- **WHEN** a component loaded `Lisbon` for `Bolts` and another `Porto` for `Bolts` and `Nuts`, and the first adds `Nuts`
  to its page's list
- **THEN** each shows its own destination, after a build of the page and after a navigation

#### Scenario: The lists of two rows say the same, and the first row leaves

- **WHEN** `Lisbon` was loaded for a list with `Bolts` and `Nuts` and `Porto` for one with `Bolts`, the rows carry no
  `Key`, and the page adds `Nuts` to the second list and removes the first row, or has the two change places
- **THEN** the row handed the second list shows `Porto`, where it showed `Lisbon`

#### Scenario: A navigation says one of two lists as it is now

- **WHEN** a layout keeps two rows, each handed an empty list of its own, one list gains `tea`, and a link brings each
  row's data loaded for its list as it is now
- **THEN** each row shows its own, where one showed the other's

#### Scenario: A page is opened again over a list that outlives it

- **WHEN** a page hands a component a list a service keeps, the component's prefetch adds `promo` to it, the reader adds
  `tea`, and leaves the page and comes back
- **THEN** the component shows what the server loaded this time, `promo` included, and the service's list says `tea`

#### Scenario: A known limit, a member cleared behind its base's type

- **WHEN** a page hands a component a list of a base record that holds a derived one, and the prefetch sets to null a
  member of the base that is left out of the page when it is null
- **THEN** the component shows the member as the page's object has it

#### Scenario: A member of the page's object throws in the browser

- **WHEN** a page hands a component an object with a member that throws when the browser reads it
- **THEN** the component shows what was loaded, and the rest of the page is there

#### Scenario: A loaded list is changed and its component comes back

- **WHEN** the server loads `Bolts`, `Nuts` and `Washers` into a component's list, the reader crosses off the first, and
  the page removes the component and draws it again
- **THEN** it shows the three, where it showed the two the one before it left

#### Scenario: Two components take one entry

- **WHEN** two instances take the same loaded list, dictionary or set, or one inside another, and the first adds to its own
- **THEN** the second shows what the server loaded

### Requirement: The manifest names what a component's parent hands it

For each component whose members the hydration manifest carries, the manifest SHALL name every member its parent hands it,
by the rule eqc writes the component's twin with ("What the server loaded stays with its component"). Each SHALL be named
by the component, the type that declares the member and the member as C# declares it. A member that never crosses SHALL be
named too, since its instance tells it, and the server SHALL send nothing for it. A member a base of another project
declares SHALL be left out, however that project reaches the build, since the generator that writes the manifest reads
the app's own source.

An assembly with a component that prefetches SHALL say that its manifest was written, even where it names nothing, so that
a component it names nothing of is told from one that no build described. A component that loads over a base of another project SHALL have what it is handed
named as well, where nothing of its own crosses, since that base may keep what it loaded.

#### Scenario: A title kept in a field of the component's own

- **WHEN** a component that loads takes `Title` through a property whose setter trims it into `_title`, and its
  constructor takes nothing
- **THEN** the manifest names `_title` as handed, as the twin does, and names no member the prefetch alone writes

#### Scenario: A row on another project's base

- **WHEN** a component that loads derives from a class of a referenced project, which declares a `Symbol` a parent sets,
  and the project is passed once as metadata and once as a compilation reference
- **THEN** both runs write the same manifest, which names the component's own `market` and not `Symbol`

#### Scenario: A member the component starts by itself

- **WHEN** the constructor of a component that loads takes `symbol`, and a field of it starts from `Guid.NewGuid()`
- **THEN** the manifest names the symbol's field alone

#### Scenario: A component with nothing of its own

- **WHEN** a component that loads declares no member, over a base of another project that holds what it loads
- **THEN** the assembly says its manifest was written, and names no member of the component

### Requirement: What is no data stays with the side that made it

A member of a component that holds a hand of the host SHALL NOT cross, and the browser SHALL start with
the one its own code makes. A hand is a class the SDK declares that cannot be made again from what it
answers in public (the navigator, a context, a controller, a focus node, a key, a node of the tree), a
class of the app's that derives from one, a collection, an array or a tuple of them, a type parameter
held to one, and a class or a record with a member the wire writes that is never null, holds what the
value was given and is one. A member computed from the others SHALL say nothing of its type. Any other
record, tuple, struct or class of the app's, and a class of the SDK's that is filled in through its public
properties or built from what it answers, and whose methods in the browser only read it, are data and
SHALL cross. A service the container hands a page SHALL be read as the boundary's rule for a server's
value says, whatever its class.

#### Scenario: A navigator in a field

- **WHEN** a page that prefetches sets `_navigator = Navigator.Of(context)` in `Build` and calls
  `_navigator.Go("/")` from a button
- **THEN** the page starts in the browser, the data it sends holds nothing for `_navigator`, and the
  button navigates

#### Scenario: A controller made by the field

- **WHEN** a page that prefetches declares `CodeEditorController _editor = new("one\ntwo")` and its
  `Build` writes `_editor.Document.LineCount`
- **THEN** the browser's first build writes `2`, as the server did

#### Scenario: A record that holds a node

- **WHEN** a page that prefetches declares `List<Entry> _entries` where `Entry` is
  `record Entry(string Title, VisualNode Icon)`
- **THEN** the data it sends holds nothing for `_entries`, and one whose icon is `VisualNode?` crosses

#### Scenario: A record that computes a node

- **WHEN** a page that prefetches declares `Product? _product` where `Product` is `record Product(string Name)`
  with `public VisualNode Badge => new Text(Name);`
- **THEN** the product crosses, and the browser draws the badge it computes from the name

#### Scenario: Parsed data

- **WHEN** a page's `PrefetchAsync` fills a `List<MarkdownBlock>`
- **THEN** the list crosses, and the browser's first build draws it

### Requirement: A value crosses without what its twin computes

Where the browser rebuilds a value on the twin eqc wrote for its type, the server SHALL leave out of what it writes the
members that twin answers from a getter of its own and has no setter for, in a page's state, in a Server Action's
result and in a topic's payload alike. A member the value was given SHALL cross, whatever its accessors: one with a
setter, one handed to a constructor, one that shapes a `field` of its own, and one a record's positional parameter
names.

#### Scenario: A total each row computes

- **WHEN** a page holds a `List<GridRow>` in a field, where `GridRow` stores `Qty` and `Price` and declares
  `public int Total => Qty * Price`
- **THEN** the served page's state holds no `total`, and the browser's rows answer `Total` as the server's do

#### Scenario: A member handed to the constructor

- **WHEN** a record's get-only member answers a field its constructor was handed by the member's name
- **THEN** the member crosses, and the browser's value answers it

#### Scenario: An action's result

- **WHEN** a Server Action answers a `GridRow`
- **THEN** its response holds no `total`, and the page reads the total from the row it received

#### Scenario: A server with no list

- **WHEN** the web root holds no `_equantic/derived-members.json`
- **THEN** every public member crosses

### Requirement: A value held in any of these positions crosses whole

Whatever the browser makes of it, the server SHALL write every public member of a value, and of what the value holds, in
each of these positions: under a declared `object` or an interface, inside a class or a package's type, in a shape the
browser holds as no class of its own, where the value's own type is not the one declared, and in a member a generic
component declares by a type parameter of its own. A member the app keeps from the wire SHALL stay out of it whichever way the value is written.

#### Scenario: The same record in a plain class

- **WHEN** a page holds a `List<GridRow>` in one field and a class whose member is a `GridRow` in another
- **THEN** the list's rows cross without `total`, the class's row crosses with it, and the page reads the same total from
  both

#### Scenario: Held as object

- **WHEN** a page's field declared `object` holds a `GridRow`
- **THEN** the row crosses with its `total`

#### Scenario: A derived record in a field of its base

- **WHEN** a page's field declared `Shape` holds a `Circle`, a record derived from it that computes `Area`
- **THEN** `area` crosses

#### Scenario: A row held by a generic component

- **WHEN** a page composes a `Feed<GridRow>`, whose loaded field is declared `T`
- **THEN** the row crosses with its `total`, which the component reads in the browser

#### Scenario: A member the app hides

- **WHEN** a modifier on the wire's options leaves a record's `Notes` out, and a Server Action answers that record
- **THEN** its response holds no `notes`

### Requirement: A derived twin reads its base's members back as their types

Where the browser rebuilds a value of a derived type, every member the value holds SHALL be read back as the type C#
declares it with, whichever type of the hierarchy declares it, and with the arguments the derived type gives a generic
base.

#### Scenario: A long and a decimal on the base

- **WHEN** `Priced(decimal Discount)` derives from `Entry(long Id, decimal Price)`, and a Server Action answers a `Priced`
- **THEN** the page adds one to its `Id` as a number, as the server does

#### Scenario: A generic base

- **WHEN** `LongBox` derives from `Boxed<long>`, whose member is declared `T`
- **THEN** a `LongBox`'s member is read back as a `long`

#### Scenario: A derived record that adds nothing to read back

- **WHEN** a derived record declares only members the wire carries as they are
- **THEN** its base's members are still read back as their types

### Requirement: Filling in a hand on the server fails the build

The build SHALL refuse with EQ2117, an error, a component whose server-only code, its `PrefetchAsync`
(one that overrides a base's included) or a `[ServerOnly]` member, writes to a member that holds a hand
of the host, calls a method on it that may change it, writes one of its members or elements, subscribes to
one of its events or hands it to a method that may change it. It SHALL follow the hand by the names the
code gives it alone, a pattern's, a loop's, an `out` argument's and a lambda's parameter included, out of
the list, the dictionary or the query's answer that holds it, into an object the hand keeps, and into the
private methods that server-only code alone calls. A name written on several lines SHALL be followed where
each of them gives it a hand. The message SHALL name the component, the member and the place, and say to keep
what was loaded in a field of its own and use it in `Build`. A read of what a hand answers SHALL be accepted:
one given by a query, by a method that takes nothing and whose answer is used, and by a method of the app's
own data whose name's first word is no verb of change. So SHALL a write to a list or a struct of the code's
own that holds the hand, the making of a record or an object of the SDK's that is given it, any use of a
service the container hands a page, and a private method the browser's code calls too, from wherever the
component is written: another method, an interface's member, a constructor, an initializer or a type inside it.

#### Scenario: An editor filled by the prefetch

- **WHEN** a page's `PrefetchAsync` runs `_editor = new CodeEditorController(await LoadAsync())`
- **THEN** the build fails with EQ2117 naming the page, `_editor` and the assignment

#### Scenario: Where the page stands

- **WHEN** a page's `PrefetchAsync` reads `_navigator?.Location`
- **THEN** the build succeeds

#### Scenario: An editor filled under another name

- **WHEN** a page's `PrefetchAsync` runs `if (_editor is { } editor) editor.Insert(text)`, or calls a private
  method of the page that runs `_editor.Insert(text)` and that nothing else calls
- **THEN** the build fails with EQ2117 naming the page, `_editor` and the call

#### Scenario: Editors in a dictionary

- **WHEN** a page's `PrefetchAsync` runs `foreach (var pair in _editors) pair.Value.Insert(text)` over a
  `Dictionary<string, CodeEditorController>`
- **THEN** the build fails with EQ2117 naming the page, `_editors` and the call

#### Scenario: A list a hand keeps

- **WHEN** a page's `PrefetchAsync` runs `_editor.KeyBindings.Add(binding)`, or `_chapter.Lines.Add(line)` where
  `_chapter` is an object of the app's that always holds a node
- **THEN** the build fails with EQ2117 naming the page, the member and the call

#### Scenario: One of two editors

- **WHEN** a page's `PrefetchAsync` declares `CodeEditorController editor;`, gives it `_first` in one branch and
  `_second` in the other, and runs `editor.Insert(text)`
- **THEN** the build fails with EQ2117 naming the call

#### Scenario: A list the other way round

- **WHEN** a page's `PrefetchAsync` counts the nodes of `_nodes.Reverse()`, a query of a read-only list
- **THEN** the build succeeds

#### Scenario: A list of the code's own

- **WHEN** a page's `PrefetchAsync` runs `var open = _editors.Where(IsOpen).ToList(); open.Clear();`
- **THEN** the build succeeds

#### Scenario: A method a component inside the page calls

- **WHEN** a page's `PrefetchAsync` calls its private `Fill()`, and so does a button of a component declared
  inside the page
- **THEN** the build succeeds

#### Scenario: A type with no end of types in it

- **WHEN** a page keeps a `Tree<int>`, where `Tree<T>` is a class or a record with a member of type `Tree<List<T>>`
- **THEN** the build ends, and the member crosses

#### Scenario: Many of one generic type side by side

- **WHEN** a page keeps a record of nine cells of data, `Cell<int>` to `Cell<decimal>`, and a `Cell<VisualNode>`
- **THEN** the data it sends holds nothing for it

### Requirement: What a base of another project loads crosses

What a component holds SHALL cross to the browser wherever its type or a base of it is declared: in the app, in a project
the app references, directly or through another, or in a package that ships its sources. The developer SHALL write nothing
for it. What the assembly's own manifest cannot say, because the source generator reads the source of its project alone,
eqc SHALL say in `_equantic/hydration.json`, beside the modules whose names it speaks of: for each component a module of
the bundle holds that its assembly does not say whole, the type that declares each member, the member as C# declares it,
its kind and its projection. The component's twin SHALL adopt the same members, under the names it declares them by.

A component with nothing to carry SHALL be listed with nothing, and one its assembly says whole SHALL NOT be listed. A build
with no component to list SHALL write no file, and SHALL leave none that lists one. The same rule SHALL describe a component
for the manifest and for the file, so what is a hand of the host stays, a server's value crosses as its projection, and what
the build refuses with EQ2114 or EQ2117 in the app it SHALL refuse in the library, naming the library's file, once for each
mistake however many components stand on it. A value the app's own code loses behind a member of the library's that answers
it SHALL be refused at the app's file.

The server SHALL read the file with the assembly's manifest, and again after it changes. A file caught halfway through a
write SHALL leave the last reading in place. For a component the file is needed for and does not list, the server SHALL log
once the component, the base whose members do not cross and the file's path.

#### Scenario: A price a library's base loads

- **WHEN** an app's row derives from a class of a referenced project whose `PrefetchAsync` sets the private `_rate` it
  declares, and the page is served and hydrated
- **THEN** the file lists `_rate` for the row under the library's type, the payload carries it, and the browser draws the
  rate the server drew

#### Scenario: A component of the library

- **WHEN** a page places a component that a plain class library declares, which loads what it shows
- **THEN** the browser draws what the server loaded for it

#### Scenario: A client navigation

- **WHEN** a link opens that page from another one
- **THEN** the navigation's payload carries the same members as the document's

#### Scenario: A page of the library that lets a service go

- **WHEN** a page a plain class library declares takes a server value and hands it whole to `string.Concat` as it builds
- **THEN** the build fails with EQ2114 at that line of the library's file

#### Scenario: A server value behind a property of the library

- **WHEN** a library's base answers a server value from its property `Current`, and a page of the app calls
  `Current.Describe()` as it builds
- **THEN** the build fails with EQ2114 at that line of the page

#### Scenario: A base of the library that fills in a controller

- **WHEN** the library's base validates its `FormController` in its `PrefetchAsync`, and two rows of the app stand on it
- **THEN** the build fails with EQ2117 at the library's file, once

#### Scenario: An app with no such component

- **WHEN** every component of an app and every base of one is declared in the app
- **THEN** the build writes no `hydration.json`

#### Scenario: A save of the library's base

- **WHEN** under hot reload a save adds a member the base's prefetch sets
- **THEN** the file lists it, and the next document the server sends carries it

#### Scenario: A deployment without the file

- **WHEN** the app is served from a web root that lacks `_equantic/hydration.json`
- **THEN** what the app's own types declare crosses, and the log names the row, the library's base and the path, once

### Requirement: A prefetch that puts in an app's object what cannot cross is refused

A class of the app's own, in its project or in one it references, SHALL be known by its source to keep state it does not
show: a field that no public property answers with as it is, one shown as a type that says less than the field's does, a
parameter its constructor captured, a delegate, an event, the store a base keeps for a property the class answers alone, and
any of these in a class it derives from, or in one the object may be of below the class it is held as. A prefetch that
leaves such state other than the browser's own object has it, by assigning the member that holds the object, setting one of
the object's members or calling a method that changes it, SHALL fail the build with EQ2021, where it does so, when code the
browser runs reads that state. What the object's construction gives a field in the browser too SHALL NOT count, and of
an object made where the prefetch gives it (`new Counter { Title = "a" }`) nothing else has given it anything, whatever the
class's methods would do. Nor SHALL what a setter works out from the value it takes count, or what it sets to what the field
starts with. What the component's own constructor did to the object the prefetch puts another in place of SHALL count, since
the browser's object has it. Any other value a setter gives beside its own SHALL, a value it gives under a condition among them, since the browser runs a setter where the value that arrived
is not the one the object holds, and the server ran it where the prefetch did. The message SHALL name the member, what the class keeps, the
member that reads it, and where to make the object instead.

The work SHALL be read wherever the prefetch's code goes: through a local, a tuple, a pattern, a loop, a method of the
component, a method, a constructor or a service that takes the object, a method handed over by its name, an extension, a
property or a method of the component that answers with it, a query, and a call of .NET's that hands the object on
(`_carts.ForEach(cart => cart.See())`, `_carts.Where(…)`). A call that only asks the object something SHALL NOT refuse it, nor
SHALL work on a list .NET copied the objects into. What the browser reads SHALL be read through each override and each
implementation a call may reach, and through what .NET asks of an object it is handed: its text, its equality, its order.
Where the component is handed whole to code the build has no source of, EQ2021 SHALL be a warning where the member is
declared, a private one a public method of the component works on among them.

What the wire says nothing of SHALL be refused by the same rule: a value held as an interface or an abstract class the
browser calls, one held as a class others derive from where the browser's code depends on which it is (a test, a cast, a loop
or an `OfType` that names one, `GetType()`, or a member one of them overrides) and the work does not say, and a collection class of the app's own the browser calls what it declares of, which crosses as the list of its items. A
Server Action whose answer the browser cannot make again SHALL be refused where it declares what it answers with. A member
of an interface's type never crosses, and one the prefetch gives a value SHALL be refused where the browser reads the member;
a service the component was handed SHALL NOT be refused for being called. What a prefetch does to a hand of the host SHALL be
EQ2117 alone.

#### Scenario: A cart the browser goes on counting

- **WHEN** a page's `PrefetchAsync` runs `_cart = new Cart(); _cart.See();`, `See` adds to a private `_seen`, and `Build`
  calls `_cart.Said()`, which reads it
- **THEN** the build fails with EQ2021, which names `_cart`, `_seen` and `Said`

#### Scenario: A counter a press changes

- **WHEN** a page's `PrefetchAsync` runs `_counter = new Counter { Title = "t" }`, and only a press calls `Click`, which adds to
  a private `_clicks` that `Said` reads
- **THEN** it builds, and the browser's counter starts at the zero the server's did

#### Scenario: A setter that marks the object

- **WHEN** `Owner`'s setter sets a private `_dirty` to true, `Rename` writes the field `Owner` answers with past it, `Said` reads
  `_dirty` in the browser, and a prefetch calls `Rename`
- **THEN** the build fails with EQ2021, since the browser gives the name through the setter

#### Scenario: A list shown as less than it holds

- **WHEN** an `Order` keeps a `List<Line>`, shows it as `IReadOnlyList<ILine>`, whose `ILine` has no quantity, and sums the
  quantities in a method the browser calls, and a prefetch adds a line
- **THEN** the build fails with EQ2021, since the wire says of each line what `ILine` shows

#### Scenario: An object made from what was loaded

- **WHEN** the prefetch sets `_email` and the page's `Build` runs `_form ??= FormOf(_email)` once `_email` is not null
- **THEN** it builds, and the form holds the email the server loaded in the served page and in the browser

#### Scenario: An object only Build makes

- **WHEN** `Build` runs `_cart ??= CartOf(_lines)` once the prefetch has filled `_lines`, no code of the server's gives `_cart` a
  value, and a `Cart` counts to itself
- **THEN** the page's data says nothing of `_cart`, and the browser makes it from `_lines` as the server did, on a first load
  and on a navigation

#### Scenario: What a class below keeps

- **WHEN** a page holds `Shape _held = new Circle()`, its prefetch runs `if (_held is Circle circle) circle.Grow()`, which adds to a
  private `_round`, and the browser calls `_held.Area()`, which `Circle` answers from it
- **THEN** the build fails with EQ2021, which names `_round`

#### Scenario: What the browser never reads

- **WHEN** a page's prefetch loads an `Order` that keeps a private version number for its repository, and the page draws
  the order's lines
- **THEN** it builds, and the browser draws the lines

#### Scenario: A helper only the prefetch calls

- **WHEN** a private method of the page that only its `PrefetchAsync` calls reads what the class keeps
- **THEN** it builds, since the browser never runs that method

#### Scenario: An interface the browser calls

- **WHEN** a page keeps `private IPrice? _price`, its prefetch assigns one, and its `Build` calls `_price.Text()`
- **THEN** the build fails with EQ2021, since nothing sent says which class it is

#### Scenario: A page handed to a package's code

- **WHEN** a page's prefetch runs `await loader.Fill(this)`, where the loader is a package's, and the page shows a public
  `Cart` whose browser code reads a private `_seen`
- **THEN** the build warns with EQ2021 at `Cart`, and the cart crosses as what it shows

### Requirement: A class's value is an object of its class in the browser

A value of a class of the app's whose code the browser runs SHALL be an object of that class in the browser. The object the
component's own construction put in the member SHALL stay, with what it keeps to itself, and SHALL be given each member that
arrived: the very object, so what the component handed it to still points at it, and a copy only where the server's code puts
another in the member. So SHALL the objects of a list, where the server's code leaves which ones it holds as it was, and one an
object that stays holds in its turn. A list, a set or a dictionary an object that stays holds SHALL be the one it was made with,
holding what arrived, since the class may have made another field over it. An object SHALL NOT be asked its getters before it
was given what arrived. Where the member holds none, one SHALL be made by the class's own constructor, as System.Text.Json makes it, the one
without parameters or the one whose parameters are its members, and given each member too; a class with no such constructor
SHALL be rebuilt on its prototype. A member SHALL be given through its setter, and the field it answers with SHALL be left
holding what arrived, which is what the server's held, and so SHALL a member another's setter marked; one that answers alone over a base that sets it SHALL be given to
nothing. A value of the same class it holds SHALL be one too, at any depth, in a record, a struct and an array as in a list,
and so SHALL what a Server Action answers with. A member an attribute leaves out by its value, a null or a default, SHALL
cross all the same, since one that is not there would leave the object with what its constructor gave it. A class whose code
the browser never runs SHALL cross as the data it shows, and its module SHALL NOT be reached; where the member holds an object of
the component's own making and no code of the server's puts another there, that object SHALL be the one given the data. A class
whose getter reads what is outside the object (a static the app's code sets, the time, the culture) is run where the browser
reads it. A collection class of the app's own, whose code the browser runs, SHALL be left as the object that holds it made it, and
the rest of that object SHALL cross. A plain class of the app's SHALL be described by its members where no component holds it
too, in a record and in a topic's payload, so a value of the vocabulary in one is on its twin.

#### Scenario: A list behind a read-only property

- **WHEN** a prefetch loads a `Basket` that adds to a private list and shows it as `Lines => _lines`, and the browser
  calls `Add("milk")` on it
- **THEN** `Lines` answers what the server loaded and `milk`

#### Scenario: A total that follows what the page writes

- **WHEN** a page keeps an `Order` whose `Total` is `Quantity * Price`, its prefetch sets `Price` to 10, and a press adds 1
  to `Quantity`
- **THEN** the page draws 10 and then 20, as .NET answers

#### Scenario: A constructor that works on what it takes

- **WHEN** `Discount(double percent)` keeps `percent / 100` in `Percent`, and a prefetch assigns `new Discount(20)`
- **THEN** `Percent` answers 0.2 in the browser, as on the server, and not what the constructor makes of 0.2

#### Scenario: A key the constructor draws

- **WHEN** a page keeps `new Ticket()`, whose `Id` starts as `Guid.NewGuid()`
- **THEN** the browser's `Id` is the one the server drew

#### Scenario: An object another was made over

- **WHEN** a page's constructor makes `_shelf = new Shelf(_cart)`, which keeps the cart to itself, and the prefetch sets a member
  of `_cart`
- **THEN** what `_shelf` says of the cart in the browser is what it said on the server

#### Scenario: An object that is data, another was made over

- **WHEN** `Shelf(Cart cart)` says `cart.Owner`, `Cart` has no code but its properties, a page's constructor makes
  `_shelf = new Shelf(_cart)`, and the prefetch sets `_cart.Owner`
- **THEN** `_shelf` says in the browser the owner the server loaded

#### Scenario: A field made over a list the class keeps

- **WHEN** a class keeps `_items` and a `Totals` made over it, shows `Items => _items`, and a prefetch adds to it
- **THEN** what the totals sum in the browser is what they sum on the server

#### Scenario: A rectangle in a class of the app's

- **WHEN** a record holds a `Panel`, a plain class with a `Rect Area`, and a page draws `Panel.Area.Right`
- **THEN** the browser draws what the server drew, as it does of a topic's payload that is a `Panel`

#### Scenario: A null an attribute leaves out

- **WHEN** a member with `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` starts as `"none"` and the prefetch sets
  it to null
- **THEN** it is null in the browser

#### Scenario: A thread of comments

- **WHEN** a `Comment` holds a list of `Comment`, a prefetch loads three levels of them, and `Build` calls `Count()`, which
  each one calls on its replies
- **THEN** it answers in the browser what it answers on the server

#### Scenario: A base's store under an override

- **WHEN** `class Shape { public virtual string Name { get; set; } = "shape"; }` has a `Loud` that answers
  `base.Name.ToUpperInvariant()`, and a page's state holds one
- **THEN** the store the base keeps starts as the constructor leaves it, in a class, a record and a record class alike,
  where it was undefined

### Requirement: A value of the vocabulary sends nothing it works out

`EqJson` SHALL leave out a member of a vocabulary type that it works out from the others: one with no setter and nothing
of its own to keep, on a type that shows all it holds. The member that says which kind of a closed hierarchy a value is
SHALL stay. The twin SHALL answer what is left out from what crossed, under the same name and in the same shape as the
C#.

#### Scenario: A drawing in a component's state

- **WHEN** a page's state, or a Server Action, holds a `VectorDrawing` with a circle, a path and a gradient
- **THEN** each shape comes back on its own twin and equal to the one sent, `IsGradient` answers whether the paint is
  one, and the wire carries neither `isGradient` nor `isNone`

### Requirement: A value of the SDK's shows all it keeps

A public struct or record of an assembly an app compiles against SHALL keep nothing that the wire's names do not fill in the
browser: each store SHALL be that of a public property held as it is, or of one whose setter takes what it answered. One that
keeps more SHALL be brought back another way, or be one no page loads, and the test that reads every such type SHALL name
it with which. A value the server loaded SHALL equal the same value made in the browser, whether it is held in a field, in a list or inside another
value, or is what a Server Action answered.

#### Scenario: A cell's text

- **WHEN** a page prefetches `SheetValue.FromText("kept")` into a field, and its first build in the browser reads its `Text`
  and compares it with `SheetValue.FromText("kept")`
- **THEN** the text is `kept` and the two are equal, as on the server

#### Scenario: A value with no text

- **WHEN** a page's field holds a `SheetValue` never set, and a list holds `SheetValue.FromNumber(5)`
- **THEN** in the browser the first equals `SheetValue.Empty` and `default`, and the second equals `SheetValue.FromNumber(5)`

#### Scenario: What an action answers

- **WHEN** a Server Action answers a list with a value of each kind
- **THEN** each equals the one the browser makes

#### Scenario: A struct that keeps something of its own

- **WHEN** a public struct of the contract computes a property from a private field, or from its own store with no setter
- **THEN** the suite fails and names the type and what it keeps

### Requirement: A tuple and a pair cross as the array of their items

A value tuple SHALL cross the wire, both ways, as the array of its items in their order, each written and read as a value of its own type,
the ones past the seventh in the same array. A `KeyValuePair` SHALL cross as the array of its key and its value, and SHALL reach the browser's
code as the pair a dictionary yields, which answers to `Key` and `Value` and takes apart in two. A member an item's twin computes SHALL stay
out of the item where the browser rebuilds every item, as it does in a list.
A value held as `object` says no type, so the browser SHALL read a tuple or a pair in it as the array it crossed as, as it reads any other
value held so as its JSON.

#### Scenario: What a prefetch filled

- **WHEN** a page's prefetch fills a `(long, Article?)`, a tuple of nine items, a list of tuples, a `KeyValuePair<string, long>`, a dictionary
  keyed by a tuple and a record that holds one of each, and its `Build` reads and computes with their items
- **THEN** the browser's first build draws what the server drew, where the tuples arrived with no item and the pairs with no key

#### Scenario: A tuple with an item the browser reads as JSON

- **WHEN** a `(Row, object)` crosses, where `Row` computes a total
- **THEN** both items cross whole, the total included

### Requirement: A record held as the one it derives from is refused where the browser asks which it is

A member declared as a record of the app's own that others derive from, or a value that holds one, SHALL be read by the rule of
a class others derive from: a prefetch that gives it a value whose record the work does not say, and a Server Action that
answers with one, SHALL fail the build with EQ2021 where what the browser runs depends on which record it is. That is a member
one below overrides, a test, a cast, a loop or an `OfType` that names one, `GetType()`, and what C# writes for each record: its
text, and its equality, through `==`, `!=`, `Equals` or a call that compares the items, those of a record or a tuple that holds
it among them. A test for null, a call that compares a
key of the items or is handed the comparison itself, and a member no record below overrides SHALL NOT refuse it.

#### Scenario: A circle held as a shape

- **WHEN** a prefetch adds a `Circle` to a `List<Shape>`, both records, and `Build` shows `shape.Area()`, which `Circle` overrides
- **THEN** the build fails with EQ2021, since nothing sent says which `Shape` it is

#### Scenario: What the base answers alone

- **WHEN** the same page shows `shape.Name` and orders the list by it
- **THEN** it builds

#### Scenario: Two records compared

- **WHEN** the same page compares two of the shapes with `==`
- **THEN** the build fails with EQ2021, since C# writes the equality of each record

#### Scenario: A record no other derives from

- **WHEN** a prefetch fills a `List<Note>` and no record derives from `Note`
- **THEN** it builds, whatever the page asks of a note

### Requirement: What a person did before the page was live is told to the page

Once a page it hydrated is mounted, the runtime SHALL tell it of each field a person used before that, in the order of the document, with the
events the browser sends for the same change: `input`, and `change` for a field the person is done with. A field that is typed in and still has
the focus SHALL be told by `input` alone, as a browser says nothing else of it until the focus leaves. A range, a date and a colour SHALL say both
with the focus too, as the browser did at each step. Of a group of radios only the picked one SHALL be told. The
handlers SHALL run after the page's `OnMount` and before its next render, which SHALL then draw what the person did.

A field was used when what it holds, its tick or its picks are not what its markup alone makes. A field whose value the browser writes by
itself, and one nobody touched, SHALL tell nothing.

Where the client draws a part of the page in the server's place, a field of it SHALL take what a person did with the one it replaces, and the
focus with its caret and selection. A field SHALL be taken for another's successor by its tag, its type and what names it, the value of a box
or a radio included, and one that is not told apart SHALL take nothing. An option SHALL be picked by its value, and a list without an option
that was picked SHALL take nothing.

#### Scenario: A form filled in on a slow connection

- **WHEN** a person types "Ada Lovelace" in a served field, the page's module arrives, and a press on another control renders the page
- **THEN** the field's `onChanged` was called once with "Ada Lovelace", and the field still shows it

#### Scenario: A box and a list of the browser's own

- **WHEN** a person ticks a served `input` of type `checkbox` and picks an option of a served `select` before the page is live
- **THEN** each says `input` and `change` once the page is mounted, and holds what the person chose

#### Scenario: A page that fills the field as it mounts

- **WHEN** a person typed "Ada" in a field and the page's `OnMount` writes "Grace" in the state behind it
- **THEN** the page holds "Ada"

#### Scenario: A range nobody moved

- **WHEN** the server wrote a range from 0 to 10 with no value, which the browser draws at 5
- **THEN** the page is told nothing of it

#### Scenario: A range that was moved and still has the focus

- **WHEN** a person moved a served range to 8 and did nothing after it before the page was live
- **THEN** it says `input` and `change` once the page is mounted

#### Scenario: A field in a part the server could not measure

- **WHEN** a person is typing "Ring" in a field of a part built on the width of its words, and the client draws that part again
- **THEN** the field drawn there holds "Ring" and the focus, what is typed next follows it, and `onChanged` was called with "Ring"

#### Scenario: A list whose options moved

- **WHEN** a person picked Brazil in a list of Portugal and Brazil, and the client draws the list with France first
- **THEN** Brazil is picked in the list drawn, and the page is told of it

#### Scenario: Fields that cannot be told apart

- **WHEN** a part held two fields labelled "Quantity", the second with "12" typed in it, and the client draws three
- **THEN** none of the three takes the "12"
