# links Delta

## ADDED Requirements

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
