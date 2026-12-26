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

#### Scenario: A warm load leaves the target a fraction of a pixel above the top

- **WHEN** a page under a 65px floating header is loaded with `#liability` from the cache, the target
  sits at a document offset of 2471.796875, and the browser's jump scrolls to 2472 before the
  header's height is published
- **THEN** the target ends 65px below the top of the window, where it was left at -0.203125

#### Scenario: A reader past the target

- **WHEN** the target sits a whole device pixel or more above the top of the window, which is two
  CSS pixels on a page zoomed out to a device-pixel ratio of 0.5
- **THEN** the page does not move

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
