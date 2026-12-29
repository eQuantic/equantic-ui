# component-testing Specification

## Purpose
How an app's own tests draw a component with no browser and no window. On the web, through the
vocabulary's live owner and the web realizer the server uses, so a test sees the frames a browser would,
acts on a control by the name a screen reader announces, and reads what is announced in the vocabulary's
words rather than ARIA's. On Photon, through the host the native shells drive, so a test measures each
node's box and its text's lines as a shell lays them out, the same on every OS.

## Requirements

### Requirement: A test renders a component with a theme and a culture, and no browser

`eQuantic.UI.Testing` SHALL provide `ComponentTester`, which a test in an ordinary xUnit or NUnit
project constructs with a theme, a culture, a viewport width in dp, a density, a service provider
and whether the person asked for less motion, each optional, and which depends on no test framework.
Without a theme it SHALL use the SDK's (`PhotonTheme`), and without a culture the invariant one.
Without a word on motion it SHALL build with motion as written. Every build, lowering and event
handler the tester runs SHALL see the culture as both `CultureInfo.CurrentCulture` and
`CurrentUICulture`, and the tester SHALL restore the caller's cultures when it returns.

#### Scenario: A component that reads the theme renders without one being registered

- **WHEN** a test pumps a `Select` of `One` and `Two` with `One` chosen, with a `ComponentTester`
  constructed with no argument
- **THEN** the frame draws, and announces one combo box whose value is `One`

#### Scenario: The culture a test names is the one a component formats with

- **WHEN** a test pumps a component that writes `1234.5.ToString("N1")` with a tester for `pt-BR`
- **THEN** the markup reads `1.234,5`, and `CultureInfo.CurrentCulture` after the call is the one the
  test had before it

#### Scenario: A component that rests under less motion

- **WHEN** a test pumps a component that writes `context.ReducedMotion` as text, with a tester
  constructed with `reducedMotion: true` and again with none
- **THEN** the markup reads true, then false

### Requirement: A test draws frames through a live owner

`ComponentTester.Pump(root)` SHALL mount the root in a live `BuildOwner` and draw the first frame;
`Pump()` SHALL draw the next one, building only the positions a `SetState` marked. A stateful instance
SHALL be kept by its position from frame to frame, `OnMount` SHALL run once when the frame that first
built it ends, and disposing the tester SHALL take the tree down so every `OnUnmount` runs once.
`HasScheduledFrame` SHALL say whether a `SetState` asked for a frame not yet drawn.

#### Scenario: A stateful component a page builds keeps its state

- **WHEN** a page builds a counter, the test taps the counter, and pumps again
- **THEN** the frame reads `Count: 1`, where the server's one-frame lowering of the same page reads
  `Count: 0`

#### Scenario: Mount, and unmount when the test ends

- **WHEN** a test pumps a component with `OnMount` and `OnUnmount`, pumps twice more, and disposes the
  tester
- **THEN** `OnMount` ran once and `OnUnmount` ran once

### Requirement: A test acts on a control by the name a screen reader announces

`Tap(name)` SHALL invoke the click handler of the control announced by that name, and `Tap(role,
name)` the one announced with that role and name. `EnterText(name, text)` SHALL hand the text to the
change callback of the text entry announced by that name. Neither SHALL draw a frame. A name that no
control, or more than one, is announced by SHALL fail with an exception that lists what is announced,
and so SHALL a disabled control.

#### Scenario: A form typed into and submitted

- **WHEN** a test pumps a form with an email field and a button, enters `ana@example.com` into
  `Email`, taps `Sign up` and pumps
- **THEN** the frame announces a static text `Welcome, ana@example.com`

#### Scenario: A name nothing announces

- **WHEN** a test taps `Delete` on a frame that announces `Save` and `Cancel`
- **THEN** the call throws, and its message names `Save` and `Cancel`

### Requirement: A test reads what a screen reader announces, in the vocabulary's words

`ComponentTester.Semantics` SHALL list what a screen reader announces in the current frame, in reading
order, as `Announcement`s carrying a `SemanticRole`, a name, a value and the disabled, checked,
selected, expanded and current states and the heading level. The selected state SHALL be that of a
button that toggles as it is that of a tab or an option, true or false, and null on a stop that states
none. It SHALL be computed from the ARIA the web realizer lowered: the role from the `role` attribute
or the element's own, the name from `aria-labelledby`, `aria-label`, `alt`, or the text of a role
named from its content. A subtree hidden by `aria-hidden="true"`, `hidden`, an inline `display: none`
or `visibility: hidden`, or an adaptive gate that does not show at the tester's width SHALL NOT be
announced. `Find(name)` and `Find(role, name)` SHALL answer the one announcement that matches, and
fail as `Tap` does otherwise. `Html` SHALL be the markup of the current frame.

#### Scenario: A checkbox

- **WHEN** a test pumps `Checkbox(true, null, "Accept")`
- **THEN** `Semantics` holds one announcement with role `Checkbox`, name `Accept` and checked `True`

#### Scenario: The arm a width hides

- **WHEN** a test pumps an adaptive node whose compact arm says `Phone` and whose expanded arm says
  `Desk`, with a tester 1280 dp wide
- **THEN** `Semantics` announces `Desk` and not `Phone`, and `Html` holds both

#### Scenario: A button that toggles

- **WHEN** a test pumps a `Pressable` whose `Selected` is true and which its press turns off, beside a
  `Button` that states no selection, then taps the first and pumps
- **THEN** the first is announced selected before the tap and not selected after it, in its `ToString`
  too, and the `Button` says neither

### Requirement: A page's server data loads before its first frame

`PumpPageAsync(page)` SHALL run the rounds the server runs: it SHALL call `PrefetchAsync` on every `IServerPrefetch`
component the tree reaches, the page included, one at a time and with the tester's services, SHALL build each for the
first time once it has loaded, and SHALL do the same for any component that build reaches, until a round reaches none;
then it SHALL draw the first frame. The instance that prefetched SHALL be the one the frame draws. A page still reaching
components to ask after ten rounds, the server's bound, SHALL fail with an exception naming them.

#### Scenario: A page that reads a service

- **WHEN** a page's prefetch reads `675617` from a service the test registered, and the test calls
  `PumpPageAsync`
- **THEN** the first frame reads `Downloads: 675617`

#### Scenario: A stateless component that loads, inside a page

- **WHEN** a page builds a new stateless component on every build, and that component's prefetch
  loads `Title stats`
- **THEN** the first frame reads `Title stats`, where rebuilding every component after the prefetch
  hands the position a fresh instance each round and never settles

#### Scenario: A component the data brings

- **WHEN** a page builds one prefetching card per item its own prefetch loaded, and each card's
  prefetch loads its title
- **THEN** the first frame shows every card's title

#### Scenario: A page that never settles

- **WHEN** each prefetch of a page builds a new component that prefetches
- **THEN** `PumpPageAsync` throws, saying the page still asks for data after ten rounds

#### Scenario: A component that keeps a node built from its data

- **WHEN** a page, or a component a page composes, loads a title and keeps the text it builds from it, and the test calls
  `PumpPageAsync`
- **THEN** the first frame reads the title, and the component was built once

#### Scenario: A page handed again

- **WHEN** a page that loaded its data is pumped again as a fresh instance handed the same arguments
- **THEN** it is drawn with what the first one loaded

### Requirement: A test measures a component as Photon lays it out, with no window

`eQuantic.UI.Native.Testing` SHALL provide `PhotonTester`, which a test constructs with a theme, a
culture, a viewport width and height in dp, a density, a theme mode, a type scale, a contrast level
and whether the person asked for less motion, each optional, and which depends on no test framework.
`Pump(root)` SHALL draw the first frame of the root through a `PhotonHost` with no window and no GPU,
at the settings the tester was constructed with, and `Pump()` the next one, building what a
`SetState` marked. `Root` SHALL be the page's layout and `Layers` each shown overlay layer's, in
paint order, as `MeasuredNode`s carrying the node laid out, its box in dp, the lines its text
measured (null for a node that is not text), and its children. A measurement SHALL stay what its
frame measured after the next frame is drawn.

#### Scenario: A text's lines are the ones its width allows

- **WHEN** a test pumps a column holding a sentence of twelve words, at 1280 dp and again at 160 dp
- **THEN** the sentence's node measures one line at 1280 dp and more than one at 160 dp, and its box is
  inside the viewport in both

#### Scenario: The density a test names is the one the controls are laid out at

- **WHEN** a test measures the same button with a tester at `Comfortable` and another at `Compact`
- **THEN** the button's box is shorter at `Compact`

#### Scenario: A measurement held across a frame keeps what it measured

- **WHEN** a test keeps the measurement of a counter's text from its first frame, then twice marks the
  counter with a `SetState` that changes the text's length and pumps a frame, the second of which
  reuses the first frame's nodes, as a host that recycles frames does
- **THEN** the kept measurement still reads the first frame's box and line, and the newest root reads
  the newest text

#### Scenario: The motion setting a test names is the one a component reads

- **WHEN** a test pumps a component that shows one node under less motion and another without, with a
  tester constructed with `reducedMotion: true` and again with none
- **THEN** the first frame's root holds the resting node, and the second's the moving one

### Requirement: The same measurement on every OS, and the one the native goldens are held to

`PhotonTester` SHALL measure text with the engine's deterministic measurer and draw it as the native
goldens draw it, so a measurement is the same on every OS a test runs on. `ReadPixelsSrgb()` SHALL paint
the last frame through the CPU reference backend as sRGB RGBA rows of the viewport's size.

#### Scenario: A golden scene painted through the package matches its golden

- **WHEN** the SDK's native suite pumps the wave-2 gallery through a `PhotonTester` with the SDK's
  theme, light, at 380 by 460 dp, and reads its pixels
- **THEN** they match `wave2-gallery-light.png`, the golden the host-driven test is held to

### Requirement: A test finds a measured node by the name it announces

`PhotonTester.Find(name)` and `Find(role, name)` SHALL return the `MeasuredNode` of the one node
Photon's semantics tree announces by that name (and role), mapped by its position. A name announced by
no node, or by more than one, SHALL fail naming what the frame announces.

#### Scenario: A button is found by its label

- **WHEN** a test pumps a card holding a `Button` labelled `Sign up` and finds `Sign up`
- **THEN** it answers the button's node, whose box lies inside the card's

#### Scenario: A name nothing announces fails with what is announced

- **WHEN** a test finds `Log out` in a frame that announces `Sign up` and `Ana`
- **THEN** it fails, and the message names `Sign up` and `Ana`

### Requirement: Photon testers draw from one UI thread a process

Photon's dispatcher and frame ticker belong to the process, as an app's one UI thread does, so every
`PhotonTester` whose tree is mounted at the same time SHALL draw from one thread. A pump from a second
thread while another tester is mounted SHALL fail, naming the rule and how to run the tests one at a
time; testers mounted on one thread SHALL measure side by side.

#### Scenario: A second thread is refused while a tester is mounted, and served once it is disposed

- **WHEN** a test mounts a tester, and pumps another on a thread of its own
- **THEN** that pump fails saying Photon has one UI thread a process, and once the first tester is
  disposed, a tester on the other thread draws

#### Scenario: Two testers on one thread measure side by side

- **WHEN** a test mounts a button in a `Comfortable` tester and in a `Compact` one, both alive
- **THEN** each answers its own box, the `Compact` one shorter

### Requirement: The native half is opt-in and experimental

`eQuantic.UI.Testing` SHALL reference nothing of the native track, and `eQuantic.UI.Native.Testing`
SHALL carry `[Experimental("EQX0001")]`, as every assembly of the native track does.

#### Scenario: The web half stays off the native track

- **WHEN** the layering pin reads the testing packages' project references
- **THEN** `eQuantic.UI.Testing` references the web realizer alone, and `eQuantic.UI.Native.Testing`
  the Photon host and the reference backend

#### Scenario: The native half is marked as the track is

- **WHEN** a test reads the attributes of the assembly `PhotonTester` lives in
- **THEN** it carries `ExperimentalAttribute` with the id `EQX0001`

### Requirement: The web reading follows the accessibility tree a browser builds

`ComponentTester.Semantics` SHALL read the lowered markup as a browser builds its accessibility tree: an
element another element owns through `aria-owns` SHALL be read under its owner, after the owner's own
children and in the order the attribute lists; a field with no other name SHALL be named by its `title` and
then its `placeholder`; and a live region (`role` `status`, `log` or `alert`, or `aria-live` other than
`off`) SHALL be announced as a `Group` around what it holds. The region a surface speaks its moves through SHALL be no
stop while it holds nothing, as it is for a reader.

#### Scenario: A table written in bands is read row by row

- **WHEN** a test pumps a table viewport labelled `Ledger` whose cells are added down the columns
- **THEN** its semantics read `Ledger`, `0:0`, `0:1`, `1:0`, `1:1`

#### Scenario: A field with no label is named by its placeholder

- **WHEN** a test pumps a text input with no label and the placeholder `Search the archive`
- **THEN** a text field named `Search the archive` is announced

#### Scenario: A live region is a group around its message

- **WHEN** a test pumps a toast saying `Saved`
- **THEN** its semantics hold a `Group` and, after it, the static text `Saved`

#### Scenario: A spreadsheet's voice is no stop

- **WHEN** a test pumps a spreadsheet whose active cell is A1
- **THEN** its semantics hold the text field `Spreadsheet` with the value `A1, blank` and no `Group` after its grid

### Requirement: A test reads the stylesheet a frame is written against

`ComponentTester.Css` SHALL be the atomic stylesheet of the current frame: the rule of every atomic
class that `Html` names, as the server writes it beside the page. It SHALL throw when no frame has been
drawn, as `Html` does.

#### Scenario: A button's rules are beside its markup

- **WHEN** a test pumps `Button("Pay")`
- **THEN** every atomic class the markup names has its rule in `Css`, and `Css` holds `min-width:64px`

### Requirement: Every shipped control is pinned at every variant, size and density it accepts

The SDK's suites SHALL draw every public component of its assemblies, derived from the build output
and never listed, at every `Variant` and `SizeVariant` it accepts and at both densities. A component
accepts an axis when its widest constructor takes one of that type, or when it has one public property
of that type with a public setter. Each cell SHALL be pinned three ways: the markup and the atomic
rules the web lowers, what its semantics announce, and every box Photon lays out. The pins SHALL be
rewritten only behind `EQ_UPDATE_VARIANT_MATRIX=1`. A cell that cannot exist SHALL be a line of a
baseline with its reason, and the baseline SHALL only shrink: an entry is written by hand, and the
update drops the entries that no longer occur.

#### Scenario: A look changes

- **WHEN** a badge's horizontal padding changes from 4 to 8
- **THEN** the matrix fails, naming the badge's 20 cells whose pin differs

#### Scenario: A control joins the SDK

- **WHEN** a component with no variant and no size is added, with no pin and no line in the baseline
- **THEN** the matrix fails, naming its missing pin and the two axes it lacks

### Requirement: A served page is hydrated in a test

`HydrationAssert.PageAsync(factory, path)` SHALL serve the app on a port of the machine, load the page at
`path` as a browser loads it, run the page's scripts against the server's markup, and throw a
`HydrationException` whose message names, the most telling first, each thing that went wrong: an error the page
reported, the browser's router choosing another page than the server drew, a page the browser drew over, a
missing string, and each text, attribute or element the browser drew differently from the server. A page that
hydrates as the server drew it SHALL pass. A frame the page draws SHALL have a window at its address with an empty
document, as a browser's frame has before its page loads: nothing SHALL be fetched from that address, and neither
the load it is not given nor what the page posts to it SHALL be reported as the page's error. The frame itself SHALL
be compared as any other element is. The page SHALL be asked for with the cookies `HydrationOptions.Cookies` names,
each redirect on the way SHALL be followed as a browser follows it, sending the cookies held for its address and
keeping each cookie its answer sets, and every request the page makes once it is drawn, its server actions included,
SHALL carry the cookies the browser then holds, a cookie set `HttpOnly` kept from the page's scripts, and a cookie set
`Secure` sent on the loopback as a browser sends it there, one named with the `__Host-` or `__Secure-` prefix too. A cookie name that is not a token, or a value with a character
outside a cookie's octets, bare or between double quotes, SHALL be refused with an
`ArgumentException` before anything is served. It SHALL run under the embedded bun the app was built with, which the
package's build targets find from the app the test project references, so a test project installs nothing
else.

#### Scenario: A page that hydrates as the server drew it

- **WHEN** a test asks for the fixture site's home page, a heading and a counter
- **THEN** the report passes, names `HomePage` as the page the server drew and the router chose, and holds no
  difference

#### Scenario: A label the browser draws blank

- **WHEN** a page's prefetch keeps its title in a static field, which does not cross, and the server draws
  "Our cakes"
- **THEN** the test fails, saying the text was 'Our cakes' on the server and '' in the browser

#### Scenario: An icon size the browser refuses

- **WHEN** a page sets an icon's size to 0 once it is mounted, which happens in the browser alone
- **THEN** the test fails, saying the page reported an error that names "An icon's size is a finite number of dp above zero."

#### Scenario: A string kept in the first request's language

- **WHEN** a page caches a resource string in a static field on its first build, and the server served the page
  in pt-BR first
- **THEN** a test of the page in English fails, saying the text was 'Olá' on the server and 'Hello' in the
  browser

#### Scenario: A path the router gives another page

- **WHEN** the server rewrites `/promo` to the catalogue, and the route table gives `/promo` to `PromoPage`
- **THEN** the test fails, saying the server drew `CataloguePage` and the browser's router chose `PromoPage` for
  `/promo`

#### Scenario: A page that imports a chunk for its side effects

- **WHEN** a page reaches a component only through another component in a chunk of its own, so its module
  imports the first component's chunk for its side effects alone, as `import"./CataloguePage-….js"`
- **THEN** the chunk is fetched from the server like any other import, and the page hydrates and passes

#### Scenario: A page that draws frames

- **WHEN** a page draws two frames as it hydrates, one framing a page of its own site and one another site, each
  talking through `OnMessage` and posting to its document through `Post`
- **THEN** the page hydrates and passes, the report names no error, and the page of its own site was never asked for

#### Scenario: A frame the browser draws otherwise

- **WHEN** a page's prefetch keeps a frame's address in a static field, which does not cross, so the server frames
  `/framed?drawn=server` and the browser `/framed`
- **THEN** the test fails, saying the attribute src was '/framed?drawn=server' on the server and '/framed' in the
  browser, and names no error

#### Scenario: A page drawn for the cookies the test gives

- **WHEN** a page reads a cookie in its prefetch, draws its word, and once mounted asks a server action which word its
  request carries, and the test gives that cookie in `HydrationOptions.Cookies`
- **THEN** the page hydrates and passes, the report names no error, and the server action heard the word the page was
  drawn with

#### Scenario: A cookie a redirect sets

- **WHEN** the test asks for an address that sets the same cookie `HttpOnly` and redirects to that page
- **THEN** the report stands at the page the redirect led to, which hydrates and passes with no error

#### Scenario: A Secure cookie on the loopback

- **WHEN** the address sets the cookie `Secure` and `HttpOnly`, and the app is served on `127.0.0.1` over plain http
- **THEN** the page and its server action both carry it, and the page hydrates and passes

#### Scenario: A `__Host-` cookie on the loopback

- **WHEN** the address sets the cookie `Secure`, on the root path, under a name with the `__Host-` prefix, and the app is
  served on `127.0.0.1` over plain http
- **THEN** the page and its server action both carry it, and the page hydrates and passes

#### Scenario: A page drawn for a cookie, without it

- **WHEN** the test asks for that page with no cookie
- **THEN** the test fails, saying the page reported "The page was drawn with no cookie."

#### Scenario: A cookie no browser could hold

- **WHEN** the test gives a cookie named `bad;name`, or one whose value is `two words`
- **THEN** `PageAsync` throws an `ArgumentException` naming the cookie, and nothing is served

### Requirement: A test reads what Photon announces, in the same words

`PhotonTester.Semantics` SHALL list the semantics nodes Photon hands a platform's screen reader in the
last frame, in reading order, each with its role, name, value and states, and SHALL fail before a first
frame is drawn. A stop SHALL say there what `ComponentTester.Semantics` says of it on the web, in the
same words.

#### Scenario: A button that toggles, on Photon

- **WHEN** a test pumps a `Pressable` whose `Selected` is true beside a `Button` that states none, turns
  the first off through its state and pumps
- **THEN** the first node's `Selected` is true and then false, and the `Button`'s is null in both frames

### Requirement: A page a test changes keeps what it loaded

After `PumpPageAsync`, a frame that builds a component anew SHALL draw it with what the page loaded, as the browser does
(`hydration-contract`, "What the server loaded stays with its component"). The element that holds a component's data
SHALL put it on every fresh instance built there, wherever the element's key moves it, while the component is handed what
it was handed when it loaded. A fresh instance handed anything else SHALL take the data loaded for a component of its type
handed the same key and arguments, where the page loaded one, and otherwise SHALL keep what its element holds, with the
arguments its parent hands it. Of several loaded for the same key and arguments it SHALL take the one handed the very
objects it is handed, then its element's own, and then the first of them on the page, whichever finished loading first.
An element that holds none SHALL draw the component's defaults, since nothing loads again.

What a component is handed SHALL be what the build named in the hydration manifest (`hydration-contract`, "The manifest
names what a component's parent hands it"), read as the parent made the component, before its first build. A component
with state stays the first instance while its page loads, and SHALL count as handed what its parent handed it last. Two
values SHALL be the same when they hold the same, whatever handlers are inside them, or when they are one object, whatever
the page or the component has done to it since, and one with nothing to compare, or that cannot be read, SHALL be told by
its instance alone. Content SHALL be told by what it holds too, since a page makes it
anew on every build: a component in it by what it was handed, a class of the SDK's that is what it holds, a sliver or a
code document, by that, and a key or a controller in it by its instance. A query SHALL be told by the items it answers,
which are what the browser is handed. An argument the server's code changed in place SHALL be the same argument both as it
was and as that code left it. An argument the page or the component has changed since what it was loaded with SHALL stay
the page's object, beside what was loaded.

For a component no manifest describes, one a test project declares, every member that would cross and every one a parent
can set SHALL count as handed, since nothing says where a value of it came from, and what its parent hands it SHALL win.
So SHALL every such member a base of another project declares: the build says it beside the bundle
(`hydration-contract`, "What a base of another project loads crosses"), which a component test does not read. Beyond those,
a component whose assembly has a manifest that names nothing of it SHALL carry nothing, as in the browser. An object only its
instance tells SHALL be the component's own there when no code outside can set it and no constructor takes it.

Each instance SHALL take a copy of what was loaded, and of what the pairs, the tuples and the collections in it hold,
those that never change included. What a component makes for itself and its prefetch does not write, a focus node or a
controller, SHALL stay with the instance that made it. So SHALL a value the page's data cannot carry, which the browser is
never given: a handler, content, and whatever holds one of them where the server's writer would meet it. A component with state SHALL keep its instance, and a new
instance of one SHALL take what was loaded for it once. The data SHALL be the tree's it was loaded for: a root of
another kind has none, and another `PumpPageAsync` SHALL load its page anew, over no instance and no data of the page
before.

#### Scenario: A page that counts, over a component that loads

- **WHEN** a page with a counter holds a stateless component whose prefetch loads `Title stats`, and the test taps the
  counter and pumps
- **THEN** the frame reads `Tapped 1` and `Title stats`, where it read the component's default `loading`

#### Scenario: A list whose rows loaded changes

- **WHEN** a page loaded `acme=10` and `beta=20`, and taps reverse the rows, remove `acme` and bring it back, with a `Key`
  on the rows or without one
- **THEN** each frame shows every row with the price loaded for its own symbol

#### Scenario: A row nothing was loaded for

- **WHEN** a tap adds a row the page never loaded, with a `Key` of its own
- **THEN** it reads `new=0`, and the rows beside it keep their prices

#### Scenario: An argument changes

- **WHEN** a tap marks another row as chosen, an argument of the same component
- **THEN** both rows show the mark their page hands them, and each keeps its price

#### Scenario: A member starts from the time of the build

- **WHEN** a component's private field and a property other code can set start from the clock, its prefetch sets both, and
  the page builds again
- **THEN** both read what was loaded

#### Scenario: An argument its component keeps in another shape

- **WHEN** a page hands a title through a property that trims it into a private field, or a week as a number its
  constructor makes a date of, and a tap hands another title or another week
- **THEN** the frame shows the new title and the new date, beside what was loaded

#### Scenario: Content made anew

- **WHEN** a page hands two loaders a text, a component or a list of records with content in them, makes that content anew
  on each build, and taps reverse the loaders, close them and open one again
- **THEN** each frame shows beside every content what was loaded for it

#### Scenario: A query made anew

- **WHEN** a page hands two loaders a filter, an order or a method that yields, which it makes on each build, and taps
  reverse the loaders, close them and open one again
- **THEN** each frame shows what was loaded for the loader handed the same items

#### Scenario: Handlers a component keeps in what it makes

- **WHEN** a component that loads makes a list of labels with their handlers in its constructor, and a tap hands it another
  quantity
- **THEN** a press runs the handler of the component on the page, with the new quantity, beside what was loaded

#### Scenario: Two loaders handed the same

- **WHEN** two loaders handed the same were loaded apart, the first on the page a round after the second, and the page
  closes them and opens one
- **THEN** it shows what was loaded for the first on the page

#### Scenario: A list the page packs into

- **WHEN** a page hands two crates that load a number each a list it keeps, one of bolts and one of bolts and nuts, and a
  tap adds nuts to the first list
- **THEN** each crate reads its own number, beside what its list holds now

#### Scenario: A panel handed what its page loads

- **WHEN** a page loads the title it hands a panel with state, which loads a count of its own, and taps close the panel
  and open it again
- **THEN** the panel reads `Sales: 42`, as it did when the page loaded

#### Scenario: A row over a base of another project

- **WHEN** a row that loads takes its symbol through a property a base of another project declares, and a tap reverses two
  of them, with no `Key`
- **THEN** each reads the price loaded for its own symbol

#### Scenario: A component of the test's own

- **WHEN** a test declares a component that loads, with an argument, and a tap hands it another one
- **THEN** the frame shows the new argument, beside what was loaded

#### Scenario: An instance writes into the list it loaded

- **WHEN** a handler adds an item to a list a stateless component loaded, and the component leaves the page and comes back
- **THEN** the new instance shows the list as it was loaded

#### Scenario: Another page

- **WHEN** a test calls `PumpPageAsync` again with another page of the same components
- **THEN** each one loads again, over nothing of the first page

#### Scenario: A row whose base of another project loads

- **WHEN** a base of another project loads a weight into a private field of its own, and a tap reverses two rows of a class
  that derives from it, with no `Key`
- **THEN** each row still draws the weight loaded for its own symbol
