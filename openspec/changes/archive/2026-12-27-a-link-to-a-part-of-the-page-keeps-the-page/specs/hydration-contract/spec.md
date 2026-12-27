# hydration-contract Delta

## MODIFIED Requirements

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
