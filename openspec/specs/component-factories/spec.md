# component-factories Specification

## Purpose
The declarative surface a source generator writes for an app's own components (`AppUI.g.cs`): which
components get a factory, so that the file a developer never wrote always compiles and names only
components the browser has a module for.

## Requirements

### Requirement: A factory is written for a component the surface reaches

The generated declarative surface SHALL write a factory for a concrete, non-generic component in a
namespace that is not a page only when the component and every type it is declared in are public, and
the build writes the component a module: no type it is declared in is marked `[ServerOnly]`, itself
or through a class it derives from, or `[RuntimeProvided]`, or is an attribute, and a nested component
is not marked `[ServerOnly]` either, itself or through a class it derives from, since the attribute is
inherited. A top-level component SHALL keep its factory whatever it derives from, since
the component path ignores the attribute and a top-level component always ships. The surface SHALL
compile whatever the app declares.

#### Scenario: A public component inside an owner that is not public

- **WHEN** `public sealed class Door : StatelessComponent` is declared inside an `internal` class, a
  `private` one, a `protected internal` one, or a public one nested in an `internal` one
- **THEN** the surface writes no `Door` factory, writes the other components' factories, and the app
  compiles with it

#### Scenario: A component that never crosses

- **WHEN** the class a component is declared in is marked `[ServerOnly]` or derives from a class that
  is, or the nested component is marked so itself or through its base
- **THEN** the surface writes no factory for it

#### Scenario: A component inside an attribute or a type the runtime provides

- **WHEN** a component is declared inside a class deriving from `System.Attribute`, directly or through
  another attribute, or inside a class marked `[RuntimeProvided]`
- **THEN** the surface writes no factory for it, as eqc writes it no module

#### Scenario: A top-level component and the attribute

- **WHEN** a top-level component is marked `[ServerOnly]`, or derives from a component that is
- **THEN** the surface writes its factory, as eqc writes its module

#### Scenario: A public component inside a public owner

- **WHEN** `Door` is declared public inside a public class
- **THEN** the surface writes `public static global::Demo.Vault.Door Door(string label)`, and the app
  compiles with it

### Requirement: A component's statics are read from another namespace

The generator SHALL write, beside the factory surface, a `global using` alias of the component's name for
each component with a factory that declares a static member or a nested type the app may read, so that
`ProductEditor.Toggled(true)` binds to the component in a file that imports its namespace with a `using`
at the compilation unit's level, while `ProductEditor("a")` still binds to the factory. It SHALL write no
alias for a generic component, nor for a component whose name a namespace imported at the compilation
unit's level by any file of the app declares as another type, a class a file imports with `using static`
nests, an alias a file declares names, or the global namespace declares.

#### Scenario: A helper and a constant from another namespace

- **WHEN** `Shop.Components.ProductEditor` declares `public static bool Toggled(bool on)` and
  `public const int MaxName = 40`, and a file in `Shop.Pages` with `using Shop.Components;` writes
  `ProductEditor.Toggled(on) && ProductEditor.MaxName > 0 ? ProductEditor("a") : Plain("b")`
- **THEN** the app compiles, and the surface holds `global using ProductEditor = global::Shop.Components.ProductEditor;` and no alias for `Plain`

#### Scenario: A component named like a type a file imports

- **WHEN** a component is named `Timer` and declares a static helper, and a server file with
  `using System.Threading;` writes `new Timer(callback, null, 0, 1000)`
- **THEN** no alias is written, and the server file's `Timer` is `System.Threading.Timer`

### Requirement: A referenced project's components get factories

The factory surface SHALL give a factory to every public component, with the rules of the app's own
components, of an assembly the app references that came from a project the build compiles from source
(not the SDK's own projects, not an icon pack), and to none of an assembly that came from a package. Every
such project SHALL get its factories wherever it comes in the app's references and whatever characters its
assembly's name holds. The surface SHALL stay in the namespace the app's own components share, or, for an
app with none or whose components share none, in the one its assembly's name gives, written as an identifier. A component of the app and one of a referenced
project with one name SHALL leave the factory to the app's, with EQ3102 naming the other.

#### Scenario: A library's component composed by a page

- **WHEN** a page of an app that references the project `Brand.Common` calls `Wordmark("Since 1998")`,
  and `Brand.Common` declares a public `Wordmark(string tagline = "")`
- **THEN** the surface holds `Wordmark(string tagline = "")` building `global::Brand.Common.Wordmark`, and
  the app compiles

#### Scenario: A project that is not the first referenced

- **WHEN** an app references `Domain`, a project with no component, and `Lib`, which declares
  `Seal(float size = 32)`, and a page calls `Seal(24)`
- **THEN** the app builds, and its surface holds `Seal(float size = 32f)` building `global::Lib.Sections.Seal`

#### Scenario: An assembly named with a character an analyzer config ends a value at

- **WHEN** the same `Lib` is built as an assembly named `Brand#Lib`
- **THEN** the app builds, and its surface holds `Seal(float size = 32f)`

#### Scenario: The compilation an editor loads

- **WHEN** a design-time build of the app's `Compile` alone runs
- **THEN** the compiler is handed `equantic.factory-projects.txt` among its additional files, naming
  `Domain` and `Lib`

#### Scenario: Components that share no namespace

- **WHEN** an app whose assembly is `my-shop` declares `Brand.Seal` and `Till.Screens.Desk`, and `Desk` composes `Seal(24)`
- **THEN** it compiles, and its surface is `my_shop.AppUI`

#### Scenario: A package's component

- **WHEN** `Brand.Common` came from a package rather than a project
- **THEN** the surface holds no `Wordmark`, and the page's call does not compile

#### Scenario: The shared library sample

- **WHEN** `samples/SharedLibrary/SharedLibrary.Web` composes `Wordmark()` and is built
- **THEN** its `AppUI` builds the library's `Wordmark`, its module draws it, and the page shows it in each
  of its languages

### Requirement: A factory reaches every knob its type takes at construction

Every init-only property a factory's type declares, its own bases included and the knobs every node carries left
out, SHALL be reachable through the factory: as a constructor parameter the factory mirrors, or as an optional tail
parameter named like the property. A screen SHALL never need an object initializer to set a knob of a type that has a
factory. The knobs no factory reached when this requirement arrived SHALL be listed in a baseline that may only
shrink, each with its reason, and a knob not on it SHALL fail the factory contract's test.

#### Scenario: A focus-scoped shortcut

- **WHEN** a screen wants a chord that answers only while the focus is inside its subtree, and live only while a panel
  is open
- **THEN** it writes `Shortcut(child, chord, onPressed, focusScoped: true, enabled: open)`, and an initializer that sets
  `FocusScoped` or `Enabled` does not compile

#### Scenario: A new knob no factory reaches

- **WHEN** a type with a factory gains an init-only property and no parameter of its factory carries it
- **THEN** the factory contract's test fails naming it, and regenerating the baseline does not add it

#### Scenario: A knob the drain reaches

- **WHEN** a factory gains a parameter for a knob the baseline lists
- **THEN** the test fails until the baseline is regenerated, which removes that knob's line

#### Scenario: An anchored panel, an overlay and a banner

- **WHEN** a screen opens a panel under its anchor, lays a non-modal layer over the page, or shows a banner with an
  action and a dismiss
- **THEN** it writes `Anchored(anchor, panel, open: isOpen, onDismiss: Close)`, `Overlay(sheet, modal: false)` and
  `Banner(status, title, primaryAction: retry, onDismiss: Hide)`, and so for every knob of `Anchored`, `Overlay`,
  `Popover`, `Tooltip`, `Banner` and `Drawer`, and an initializer that sets one does not compile

#### Scenario: A text, an image and a status component

- **WHEN** a screen sets a paragraph in italic, frames a portrait at a focal point, or shows a dot badge or an empty
  state with its actions
- **THEN** it writes `Text(content, italic: true)`, `Image(src, w, h, focalPoint: new Point(0.3f, 0.7f))`,
  `Badge(dot: true)` and `EmptyState(icon, title, action: retry)`, and so for every knob of `Text`, `Image`, `Avatar`,
  `Badge`, `EmptyState`, `Markdown` and `PageIndicator`, and an initializer that sets one does not compile

#### Scenario: A draggable, an adjustable, a stepper and the pickers

- **WHEN** a screen drags a sheet sideways within limits, announces a separator a reader can move, counts from one to
  nine, or shows a date picker that cannot be changed
- **THEN** it writes `Draggable(sheet, axis: DragAxis.Horizontal, min: -96, max: 0)`,
  `Adjustable(handle, Resize, role: AdjustableRole.Separator, label: "Panel width")`, `Stepper(count, Set, min: 1, max: 9)`
  and `DatePicker(day, disabled: true)`, and so for every knob of `Draggable`, `Adjustable`, `Stepper`, `Calendar`,
  `DatePicker`, `DateTimePicker`, `TimePicker` and `Select`, and an initializer that sets one does not compile

#### Scenario: A button, a toggle, a pressable and a link

- **WHEN** a screen disables a button until its form is valid, shows a "select all" box over a partly selected set,
  colours a tag, or links to a page that starts where the reader had scrolled to
- **THEN** it writes `Button("Save", onPressed: Save, disabled: !valid)`,
  `Checkbox(any, ToggleAll, "Select all", indeterminate: some)`, `Chip("Paid", ChipKind.Tag, variant: Variant.Success)`
  and `Link("/docs", title, keepsPosition: true)`, and so for every knob of `Button`, `IconButton`, `Checkbox`, `Chip`,
  `SegmentedControl`, `Pressable` and `Link` that is not the node's own, and an initializer that sets one the
  constructor gained does not compile

#### Scenario: A list's row, a list-detail, a table's cell and a tree

- **WHEN** a screen puts an avatar before a row's title and marks it as the one open, keeps five rows built beyond each
  edge of a list, fills a list-detail's empty pane, or gives a tree a width
- **THEN** it writes `ListItem(name, address, leading: Avatar(name), selected: isOpen)`,
  `ListView(count, 44, RowFor, overscan: 5)`, `ListDetail(list, detail, placeholder: nothing)` and
  `TreeView(roots, width: SizeValue.Fixed(240))`, and so for every knob of `ListItem`, `ListView`, `ListDetail`,
  `TableViewCell`, `TreeView` and `Navigable`, and an initializer that sets one does not compile

#### Scenario: A navigation rail, a language switch, a status bar and a web frame

- **WHEN** a screen centres a rail's destinations under its header, puts a language switch in a crowded header, gives a
  sheet's status bar a width, or frames a page at a phone's width
- **THEN** it writes `NavigationRail(items, page, Go, leading: menu, alignment: MainAlign.Center)`,
  `CultureSwitcher(languages, shape: CultureSwitcherShape.Menu)`, `StatusBar(sheet, width: 480)` and
  `WebFrame(content, "Preview", width: 390)`, and so for every knob of `NavigationRail`, `CultureSwitcher`, `StatusBar`,
  `AppBar` and `WebFrame`, and an initializer that sets one the constructor gained does not compile

#### Scenario: A size that fills unless told

- **WHEN** a screen gives a `WebFrame` or a `StatusBar` no width
- **THEN** it fills the room it is given, from the factory as from the constructor, on the server as in the browser, and
  `width: SizeValue.Hug` is a hug

#### Scenario: A canvas, a sorted list and a table view

- **WHEN** a screen follows a press over a chart, lets a board's lists exchange cards, or pins a table's header
- **THEN** it writes `Canvas(Draw, onPointerDown: Start, label: "Spend by month")`,
  `Sortable(list, "todo", Move, group: "board", label: "To do")` and `TableView(rows, columns, Cell, pinnedRows: 1)`, and
  so for every knob of `Canvas`, `CameraPreview`, `TableViewport`, `TableView`, `Sortable`, `SortableItem`, `DropZone`,
  `DragItem`, `DropTarget`, `ContextTarget`, `Listener` and `RawGestureDetector`, and an initializer that sets one does
  not compile

#### Scenario: A control, a menu and what a reader hears

- **WHEN** a screen names a switch, bounds a slider, says how far an upload is, opens a menu above its trigger, or
  announces a region
- **THEN** it writes `Switch(on, Set, label: "Wi-Fi")`, `Slider(limit, Set, min: 0, max: 900, step: 50)`,
  `ProgressBar(ratio, label: "Uploading")`, `Menu(trigger, items, placement: AnchorPlacement.TopStart)` and
  `LiveRegion(status, label: "Upload status")`, and so for every knob of `Switch`, `Slider`, `RadioGroup`, `ProgressBar`,
  `TextInput`, `Menu`, `ContextMenu`, `Progress`, `LiveRegion`, `Group`, `Semantics` and `ExcludeSemantics`, and an
  initializer that sets one does not compile

#### Scenario: A line, a grid and a stack

- **WHEN** a screen paints a bar's background and rounds it, pads a grid, or gives a stack a size
- **THEN** it writes `Row(gap: Space.S2, background: theme.Surface, cornerRadius: new CornerRadii(8), children: [ … ])`,
  `Grid(tracks, gap: Space.S4, padding: EdgeInsets.All(Space.S4))` and `Stack(width: SizeValue.Fill, height: 240)`, and
  so for every knob of `Row`, `Column`, `Grid`, `Stack`, `Spacer`, `Flexible`, `Card` and `Divider`, and an initializer
  that sets one does not compile

#### Scenario: What stands in its parent, and what scrolls

- **WHEN** a screen lays a layer over its siblings, follows how far a list is scrolled, pins a header that collapses, or
  changes its arrangement at a width of its own
- **THEN** it writes `Positioned(badge, top: 8, end: 8, layer: 1)`, `ScrollView(list, height: 400, onScrolled: Follow)`,
  `Pinned(header, collapseExtent: 144, scrolledStyle: raised)` and `AdaptiveNode(phone, expanded: desk, expandedFrom: 980)`,
  and so for every knob of `Positioned`, `ScrollView`, `CustomScrollView`, `Pinned`, `SafeArea`, `AdaptiveNode` and
  `InView`, and an initializer that sets one does not compile

#### Scenario: A spacer of one length

- **WHEN** a screen wants a rigid gap
- **THEN** it writes `Gap(24)`, which is `Spacer.Fixed(24)`, and no constructor of `Spacer` takes a length beside its
  weight: the one would undo the other

### Requirement: A text field takes every knob as an argument

`TextEntry`, `TextInput`, `NumberInput` and `MoneyInput` SHALL take every knob as a constructor parameter that their
factories mirror, and SHALL keep no init accessor for one, so that a screen sets each knob as an argument and an
object initializer that sets one does not compile. `TextEntry`'s factory SHALL have no parameter its constructor does
not have. The ready-made fields SHALL take `focusNode` and `autofocus` so, and no callback for the focus: a `Focus`
around the field hears it.

#### Scenario: A rename field

- **WHEN** a screen wants a field that takes the keyboard when it appears, selects its text and commits on Enter
- **THEN** it writes `Focus(TextEntry(name, Rename, label: "Name", onSubmit: Commit, selectOnFocus: true), autofocus: true)`,
  and `new TextEntry(name, Rename) { SelectOnFocus = true }` does not compile

#### Scenario: A form field that is checked when it is left

- **WHEN** a form disables its fields while it saves and checks a field when the focus leaves it
- **THEN** it writes `Focus(TextInput(email, SetEmail, "Email", disabled: saving), onFocusChange: Check)`, and
  `NumberInput(…, disabled: saving)` and `MoneyInput(…, disabled: saving)` the same way

#### Scenario: The baseline drains

- **WHEN** the factory contract's test runs on this change
- **THEN** no knob of `TextEntry`, `TextInput`, `NumberInput` or `MoneyInput` is in the knob baseline, and the
  regenerator removed their sixteen lines

### Requirement: Every factory takes the node's key as its last tail

Every factory that builds a node, the SDK's and the ones the generator writes for an app's components, SHALL take the
node's key as an optional `string? key = null`, its last tail, before a trailing `children` with a default or a
`params` array, and SHALL set `VisualNode.Key` to it. A constructor that takes a `key` of its own SHALL be the one the
factory mirrors. A list of nodes keyed through their factories SHALL keep each item's element across a rebuild that
reorders it, on the web and on Photon, and on the web the element that held the focus SHALL hold it still.

#### Scenario: A framework factory takes a key

- **WHEN** a screen writes `Pressable(Text(id), onPressed, label: id, key: id)`
- **THEN** the node's `Key` is `id`, and every factory of `UI`, `ChartsUI` and `SpreadsheetsUI` that builds a node
  takes `key` as its last tail

#### Scenario: An app component's factory takes a key before its children

- **WHEN** an app declares `Shelf(string title, VisualNode[]? children = null)` and `Labelled(string key)`
- **THEN** the generator writes `Shelf(string title, string? key = null, VisualNode[]? children = null)` building
  `new Shelf(title, children) { Key = key }`, and `Labelled(string key)` mirroring the constructor's own key

#### Scenario: A keyed list reorders on the web

- **WHEN** a component rebuilds a column of three pressables keyed by their ids in a rotated order, and the first had
  the focus
- **THEN** each pressable keeps its element, and the focus stays on the one it was on; unkeyed, each element stays at
  its place and the focus lands on another item

#### Scenario: A keyed list reorders on Photon

- **WHEN** the same list is realized through `PhotonHost` and rebuilt in a rotated order
- **THEN** each item keeps its element, and unkeyed none does

### Requirement: An interface that says it is a value is the caller's to pass

A component's constructor parameter whose type is an interface marked `[NotAService]` SHALL be a value its caller
passes: the generated factory SHALL offer it in its place, the component's twin SHALL take it in its constructor, and
every site that builds the component, a class derived from it included, SHALL hand it over. Any other interface outside
`System` SHALL stay a service the container fills, one that extends a marked interface included. The container is the
caller of a page the browser's router builds, whether an attribute, its own or one it inherits, or `MapPage<T>` routes it,
named in the app's sources or reached from them through a type parameter, of a method or of a type, a base list, an
interface, an override and the name of a method included: it SHALL hand the page the class the app registers for each
marked interface its constructor takes, the app's own or one of the SDK's with a twin, as .NET's container does, and a
required one nobody registers SHALL fail the build with EQ2116. A page written as DOM SHALL be handed the services its
browser code reads too, a guard of its constructor included, and one only server code reads SHALL stay on the server.
Where neither the app nor the SDK declares the service, such a page SHALL be built without it. Every public interface of a contract assembly SHALL carry the mark
unless a host registers it or an app does.

#### Scenario: A rule of the vocabulary's

- **WHEN** a component declares `Field(ITextInputFormatter? rule = null)` and a screen writes `new Field(new Upper())`
- **THEN** the browser's field reads `Upper`, as .NET's does, and the factory is `Field(ITextInputFormatter? rule = null)`

#### Scenario: An interface of the app's, beside a service

- **WHEN** `[NotAService] interface IMark` is declared and a component takes `(string label, IClock? clock, IMark mark)`
- **THEN** the twin takes the three in C#'s order, and asks the container for the clock where nobody hands it one

#### Scenario: A page the router builds

- **WHEN** a page takes `IMark mark` in its constructor, and `Program.cs` registers `AddSingleton<IMark, Stars>()`
- **THEN** the browser's router builds it with a `Stars`, whether `[Page]` or `MapPage<T>` routes it

#### Scenario: A class of the SDK

- **WHEN** a page takes `ICodeLanguage? language = null`, and `Program.cs` registers `AddSingleton<ICodeLanguage, JsonLanguage>()`
- **THEN** the browser's page has the `JsonLanguage`, as .NET's does

#### Scenario: A page routed through a method of the app's

- **WHEN** `Program.cs` calls `Section<Marked>("/m")`, whose body is `app.MapPage<TPage>(route)`
- **THEN** the browser's router builds `Marked` as one `MapPage<Marked>` routes

#### Scenario: A page routed through a type of the app's

- **WHEN** `class Area<TPage>` maps `app.MapPage<TPage>(route)`, and a class says `: Area<Marked>`
- **THEN** the browser's router builds `Marked` as one `MapPage<Marked>` routes

#### Scenario: The default theme, registered

- **WHEN** a page takes `IAppTheme theme`, and `Program.cs` registers `AddSingleton<IAppTheme, PhotonTheme>()`
- **THEN** the browser's page has a `PhotonTheme`, as .NET's does

#### Scenario: A service a DOM page's prefetch alone reads

- **WHEN** `class Blog(IPosts posts) : HtmlElement, IServerPrefetch` reads `posts` in its `[ServerOnly]` prefetch alone, and
  the class registered for `IPosts` reads a file
- **THEN** the app builds, and the browser's page asks for no `IPosts`

#### Scenario: A service a DOM page's constructor guards

- **WHEN** that page's constructor writes `_posts = posts ?? throw new ArgumentNullException(nameof(posts))`
- **THEN** the browser's page asks for the `IPosts`, and one whose class only the server can run fails the build

#### Scenario: A page another component draws

- **WHEN** a component draws that page as `new Marked(new Dots())`
- **THEN** the page has the `Dots`, on the server and in the browser

### Requirement: An app's surface is the same on every target

An app built with the native SDK SHALL get the factories an app built with the web SDK gets, for its own components and for
those of the projects it references, by the same rules, and the form of each of its `[FormModel]` classes. Each SDK SHALL
hand its generator the same input. `EqGenerateFactorySurface=false` in the project SHALL leave out the factories and nothing
else either SDK's generators write or check.

#### Scenario: A component both apps compile

- **WHEN** a web app and a Photon app compile the same file, which declares `BrandSpecimen` and is composed elsewhere as
  `BrandSpecimen()`
- **THEN** both build, and each has the factory in its own `AppUI`

#### Scenario: A device head, from the packages

- **WHEN** `dotnet new equantic-native --shell tabs` is built for `net10.0` and for `net10.0-android` against the packages alone
- **THEN** it builds, and its profile screen composes the app's own `SettingRow("Notifications", …)`

#### Scenario: A component that needs a device

- **WHEN** a Photon app declares `Place(string label, ILocation? location = null)` and composes `Place("Here")`
- **THEN** the factory takes the label alone and resolves the location from the scope, as on the web

#### Scenario: The factories switched off

- **WHEN** an app says `<EqGenerateFactorySurface>false</EqGenerateFactorySurface>`, composes its own components with `new`
  and marks a model `[FormModel]`
- **THEN** no `AppUI` is written, and the model's form is

### Requirement: A member the caller sets keeps its component out of the surface

A component with a `required` member, its own or a base's, that the constructor its factory would mirror does not say it sets
SHALL get no factory, and SHALL be composed with `new` and its initializer.

#### Scenario: A required member

- **WHEN** an app declares `Tile` with `public required string Title { get; init; }` and composes `new Tile { Title = "a" }`
- **THEN** the app compiles, and its surface holds no `Tile`

#### Scenario: A constructor that sets it

- **WHEN** `Seal(string maker)` sets its `required` member and is marked `[SetsRequiredMembers]`
- **THEN** the surface holds `Seal(string maker)`

#### Scenario: Two constructors elected

- **WHEN** a component with a `required` member marks two constructors `[UiFactory]`
- **THEN** the build says so with EQ3101, as it does for any component

### Requirement: A factory takes what the constructor takes

The surface SHALL compile in every app that compiles without it, one that treats warnings as errors included, and a call that
leaves a parameter out SHALL build, in .NET and in the browser, what the constructor builds without it. A component whose
constructor takes a parameter by `ref` or `out`, or a pointer, SHALL get no factory. A parameter whose name is a word of C#'s own SHALL keep its sign. A default SHALL be written as
the value it is: a text or a character escaped, a number no literal writes by its name, an enum's value cast to its type where
no member has it, and the same under a nullable type. A `params` collection SHALL be a parameter the caller may leave out,
which hands the constructor an empty one. A component or a constructor marked `[Obsolete]` or `[Experimental]` SHALL have a
factory marked the same, so a call of it is told what `new` would tell.

#### Scenario: A parameter named by a keyword

- **WHEN** a component's constructor takes `string @event`
- **THEN** the app compiles, and its factory takes `string @event`

#### Scenario: Flags with no member of their own

- **WHEN** a component's constructor takes `SafeEdges edges = SafeEdges.Top | SafeEdges.Start`, and a screen composes it with no
  argument
- **THEN** the component gets the top and the start, and not `None`

#### Scenario: A collection after a default

- **WHEN** a component's constructor is `Tally(string tag, int size = 2, params int[] items)`
- **THEN** the app compiles, and `Tally("a")` builds one of size 2 with no items

#### Scenario: A collection on the stack

- **WHEN** a component's constructor is `Marks(string tag, params ReadOnlySpan<int> items)` and reads `items.Length`, and a page
  composes `Marks("a")`
- **THEN** the page draws one with no items, as `new Marks("a")` does

#### Scenario: An obsolete component in an app whose warnings are errors

- **WHEN** an app with `TreatWarningsAsErrors` declares `Old`, marked `[Obsolete("Use Tile.")]`, and composes it nowhere
- **THEN** the app builds, and a screen that composes `Old()` gets the warning `new Old()` would

### Requirement: An argument sets the knob it is named for

Every argument a factory takes for its type's constructor SHALL land on the property it is named for, or on the field of
its name where a component keeps it to itself, and change no other argument's. A parameter the type holds under another
name SHALL be listed with where it is held. The runtime's hand-written twin of a node SHALL take its C# constructor's parameters by the same
names and in the same order, its config after them, since a transpiled creation hands its arguments on by position.

#### Scenario: A constructor that crosses two knobs

- **WHEN** a constructor assigns its `enabled` to `Nests`, or a factory hands `nests` and `enabled` on in the other order
- **THEN** the factory contract's test fails, naming the argument and the property it moved

#### Scenario: A twin in another order

- **WHEN** the runtime's `Sortable` takes `enabled` before `nests`, two booleans no type check tells apart
- **THEN** the suite fails naming both lists, before a page sets one from the other
