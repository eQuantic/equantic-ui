# links Specification

## Purpose
Where a link leads and when it is warmed: a `Link` and a run of text that links, lowered the same
way on the server and in the browser.

## Requirements

### Requirement: A link carries the active language

A `Link` and a `TextRun` with a `Destination` SHALL lower to an anchor whose `href` carries the active
language when the app serves languages as a path prefix and the destination is an app-internal path,
the same on the server and in the browser. A destination that is somebody else's (an absolute URL, a
protocol-relative one, a fragment, a `mailto:`) SHALL be left as written.

#### Scenario: A run under Portuguese

- **WHEN** the app declares the prefixes `en` and `pt-BR`, the reader is in `pt-BR`, and a Text holds
  a run linking to `/terms` and one linking to `https://example.com/docs`
- **THEN** the first lowers to `href="/pt-BR/terms"` and the second to `href="https://example.com/docs"`,
  on both producers

### Requirement: An app-internal link warms on hover

A `Link` and a run that links SHALL carry `data-prefetch` exactly when their destination is an
app-internal path: rooted, and not protocol-relative.

#### Scenario: Three destinations

- **WHEN** a Link leads to `/`, another to `//cdn.example.com/x`, and a run to `/terms`
- **THEN** the first and the run carry `data-prefetch` and the protocol-relative one does not

### Requirement: A fragment lands its target below the pinned chrome

A URL whose fragment names an element SHALL leave that element one pinned header below the top of
the window, on a cold load, on a warm load and after a navigation, the header's height being measured
and never declared. When the browser's own jump leaves the target under the chrome before the
height is known, the runtime SHALL scroll it into place once. It SHALL treat as under the chrome a
target whose top is anywhere from one device pixel ABOVE the top of the window, and never less than
one CSS pixel, down to the chrome's edge, because the jump lands a fractional layout position on a
whole-device-pixel scroll offset. A reader a whole device pixel or more past the target SHALL be left
where they are.

Chrome SHALL count where it is over a column a bookmark of the page is in. Chrome beside every bookmark, and chrome the
bookmark is inside of, SHALL keep no room above it, however tall it is.

#### Scenario: A warm load leaves the target a fraction of a pixel above the top

- **WHEN** a page under a 65px floating header is loaded with `#liability` from the cache, the target
  sits at a document offset of 2471.796875, and the browser's jump scrolls to 2472 before the
  header's height is published
- **THEN** the target ends 65px below the top of the window, where it was left at -0.203125

#### Scenario: A reader past the target

- **WHEN** the target sits a whole device pixel or more above the top of the window, which is two
  CSS pixels on a page zoomed out to a device-pixel ratio of 0.5
- **THEN** the page does not move

#### Scenario: A side bar beside the content

- **WHEN** a page has a side bar pinned as tall as the window beside a column with a bar pinned over it and the element
  `two`, and it is opened at `#two`, or a link to `#two` is pressed
- **THEN** `two` stops where the bar over its column ends, and the side bar moves it nowhere

#### Scenario: A header over the side bar and the content

- **WHEN** a header 56px tall is pinned over the whole window, and the bookmark is in one column under it
- **THEN** the bookmark stops 56px below the top of the window

### Requirement: A link writes an href only for a scheme it may carry

A `Link`, a `TextRun` with a `Destination` and a Markdown link SHALL lower to an anchor whose `href`
holds the destination only when it has no scheme or its scheme is `http`, `https`, `mailto` or `tel`,
and to an anchor with no `href` for any other scheme, the same on the server and in the browser. The
scheme SHALL be read as a browser's URL parser reads it, with its letter case and the characters that
parser ignores folded away.

#### Scenario: A Markdown link with another scheme

- **WHEN** a `Markdown` holds a link whose target has the `javascript` scheme
- **THEN** the run of that link lowers to an anchor with no `href`, on both producers

#### Scenario: A scheme folded as a browser folds it

- **WHEN** a `Link`'s destination has the `javascript` scheme in mixed letter case, with characters a
  browser's URL parser ignores around and inside it
- **THEN** its anchor carries no `href`

#### Scenario: The schemes a link may carry

- **WHEN** runs lead to `mailto:team@example.com`, `tel:+351210000000`, `HTTPS://example.com`, `#top`
  and `docs/next?page=2`
- **THEN** each lowers to an anchor whose `href` is its destination as written

### Requirement: A link may open beside the page

A `Link` with `OpensBeside` SHALL write `target="_blank"` and `rel="noopener noreferrer"`, on the server
and after hydration alike, and the router SHALL leave its click to the browser. On Photon, a tap on the
link or its activation by id SHALL hand an absolute `http` or `https` destination to `IUrlLauncher` and
leave the app where it is, and SHALL navigate in place to a destination that is one of the app's routes.
A link without it SHALL write neither attribute.

#### Scenario: The terms beside a consent form

- **WHEN** a page draws `Link("/terms", Text("Terms of use"), opensBeside: true)`
- **THEN** both producers write `target="_blank" rel="noopener noreferrer"` on the anchor

#### Scenario: On Photon

- **WHEN** a link to `https://example.com/terms` that opens beside is tapped or activated
- **THEN** the launcher receives the address and nothing navigates; a link to `/terms` navigates there

### Requirement: A link takes the pointer wherever it stands

A `Link`, and a run of text whose destination is written, SHALL take the pointer on their own element, whatever is
around them: a row, a column or a box that paints nothing takes none, and what is inside it inherits that. A run that
links nowhere, or whose destination no `href` carries, SHALL take none of its own.

#### Scenario: A sentence in a column

- **WHEN** a `Column` with no background holds a `Text` one of whose runs links to `/terms`, and the reader clicks it
- **THEN** `/terms` opens, on the page the server drew and after hydration alike

### Requirement: On Photon, a release follows the link its press began on

On Photon a release SHALL follow a link only when the press began on that same link, with no control inside it taking the
press, and is on it still. A press that left the link and came back SHALL follow it. A press that began elsewhere, on
another link included, SHALL follow none.

#### Scenario: From one link to another

- **WHEN** a press goes down on a link to `/orders` and lifts on a link to `/invoices`
- **THEN** neither is followed, as in a browser

#### Scenario: There and back

- **WHEN** a press goes down on a link, leaves it and lifts on it again
- **THEN** the link is followed

### Requirement: A move within the page keeps the page

An address whose path and query are the ones of the page on screen SHALL move the reader and keep the page: no new instance,
no request and no `eq:navigate`. It SHALL hold for a link, for Back and Forward, for the address bar and for
`Navigator.Go`. An address whose path or query differs SHALL be a navigation. Which page is on screen SHALL be answered by the
page that is drawn, not by the browser's address, which moves before a page has loaded.

#### Scenario: A link to a bookmark

- **WHEN** a page whose count is 2 and whose field holds "Ada" has a `Link("#far", …)`, and the reader presses it
- **THEN** the element with `Bookmark = "far"` is at the top of the window, the keyboard's next stop is the one after it, the
  count is 2, the field holds "Ada", and nothing was asked of the server

#### Scenario: From code

- **WHEN** a button calls `Navigator.Of(context).Go("#far")`
- **THEN** the page goes there and keeps what it holds, as over the link

#### Scenario: Another query

- **WHEN** the page `/parts` has a link to `/parts?from=5#far`, and the reader presses it
- **THEN** the page is drawn anew for that query, with its data, and stands at the bookmark

#### Scenario: A page the app asked to draw again

- **WHEN** a page calls `Navigator.Go` with its own address to show new data, and the reader follows a link to a part of it
  before the data has come
- **THEN** the page goes to that part, is drawn again with its data, and stands at that part

#### Scenario: A page that did not come

- **WHEN** a page's module fails to load, an error stands in its place, and the reader goes Back to another part of that page
- **THEN** the page is asked for again

#### Scenario: A page that goes to a part of itself as it mounts

- **WHEN** a page reached by a link calls `Navigator.Go("#today")` in `OnMount`
- **THEN** it is drawn once, one navigation is announced, and it stands at that part, or at its top when it holds none of that
  name

### Requirement: Back returns the reader within the page

Back over a link to a part of the page SHALL return the reader to where they pressed it, and Forward to the part. `#top` SHALL
be the top of the page when no element carries that name, and a fragment that names nothing SHALL leave the reader where they
are.

#### Scenario: There and back

- **WHEN** the reader scrolls to 300, follows a link to a part of the page and goes Back
- **THEN** the page stands at 300 and holds what it held, and Forward takes them to the part again

### Requirement: Back before the next page is drawn keeps the page

A page still loading when the reader goes Back to the one on screen SHALL NOT be drawn, and neither SHALL an error of its
load. The page on screen SHALL keep its instance and stand where it stood, and no navigation SHALL be announced. Until the next
page is drawn, `context.Route`, `Navigator.Location` and the document's title SHALL be the ones of the page on screen.

#### Scenario: A slow page left before it came

- **WHEN** the reader follows a link whose page's data has not come, and goes Back
- **THEN** the page they were on holds what it held, and the other is not shown when its data comes

#### Scenario: A page that builds while the next one loads

- **WHEN** `/users/1`, which draws its id from `context.Route`, builds again while `/users/2` loads
- **THEN** it draws 1

#### Scenario: A module that fails after it was let go

- **WHEN** the reader goes Back before the next page's module has come, and that module then throws as it loads
- **THEN** the page they were on stays, with no error drawn over it
