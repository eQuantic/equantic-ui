# eQuantic.UI in a real browser

Playwright cases over two sites of this repository, served as they ship: the dashboard sample and the hydration site
(`tests/HydrationSite`). They hold what only a browser says: whether a page adopts the server's markup, where it stops, what is
under a pointer, what has the focus and what a cascade computes.

## Installing

```bash
npm ci
npx playwright install chromium firefox
```

`capabilities.spec.ts` reads a file the sample's build writes, so build it once before the first run:
`dotnet build samples/DefaultUIDashboard` from the root.

## Running

```bash
npm test                 # the dashboard's cases, in Chromium and in Firefox where a spec says so
npm run test:space       # the hydration site's, in the same engines
npm run test:hot         # the hot reload's, which edits the sample's sources: nothing else may run beside it
npm run test:all         # the three, one after the other

npx playwright test focus            # the specs whose name holds a word
npm run test:headed                  # with the browser on screen; test:debug and test:ui are Playwright's own
npm run report                       # the last run's report
```

`E2E_PORT`, `E2E_SPACE_PORT` and `E2E_HOT_PORT` move each server, beside another checkout's.

Outside CI a server that already answers on the port is used as it is. One started by hand needs the environment
`playwright.config.ts` gives its own: `ASPNETCORE_ENVIRONMENT=Production`, and `Eq__FrameHost__AllowedOrigins__0` and
`Eq__ContentSecurityPolicy__FrameAncestors__0` for the port it is on. Without the last two the browser refuses the frame of
`/frames`, so `frame-messages.spec.ts` fails, and so does the walk of every screen in `focus.spec.ts`, in Chromium.

### Where a spec runs

The dashboard, in Chromium, unless the spec says otherwise on a line of its own, with the reason after it
(`support/specs.ts` reads them, and the configurations ask it):

```ts
// Firefox too: each engine starts its own drag of a picture or a link at its own distance from the press (#2757).
// On the hydration site: /chapters, a pinned bar and three chapters taller than the window, each a bookmark.
// On a server of its own: it runs the sample in Development and edits its sources.
```

### Writing one

`support/pages.ts` has what every spec that opens a page needs: `open`, `hydration` and `settled` for a page that is up, `nextFrames`
for a render that landed, and `mounted` for work inside the page that waits for a module. A case passes the first time on a runner
with three others beside it, or it is not done: run it as `npx playwright test <word> --repeat-each=10 --workers=4 --retries=0`.

### In CI

The merge queue runs every one of them in one Linux job, `browser` (#286), four files at once on the dashboard. A pull request's
own run skips it. One that changes what a page draws runs the specs it reaches here, or asks for the whole pipeline on its branch:

```bash
gh workflow run ci.yml --ref <branch>
```

A case that fails leaves its trace in the run's `browser-failures` artifact, which `npx playwright show-trace <trace.zip>` opens. One
that passed only when run again is named on the run's page.

## The specs

### `bookmark-landing.spec.ts`

A link to the middle of a page stops with its target under the chrome that stays, never behind it (#100, #115, #237), on the
hydration site's `/chapters`, and on `/chapters/beside`, whose side bar is as tall as the window and over no chapter (#3347). The
case waits until the page has not scrolled for forty frames, and compares the top of the chapter with the bottom of the bar:

1. **A page opened at a chapter**, where the browser jumps before the room above a bookmark is measured.
2. **A link pressed on the page.**

Each runs twice on each page, on one that scrolls at once and on one whose root scrolls smoothly, where the jump takes most of a
second.

### `canvas-pointer.spec.ts`

A canvas that listens hears the pointer wherever it stands (#97), on the hydration site's `/dial`, a canvas in a row, under a
column that draws one word:

1. **As the server drew it**, with scripts off, the canvas is what `elementFromPoint` finds.
2. **A press reaches it once the page has hydrated**, in the canvas's own points.

### `fields.spec.ts`

The `/fields` screen's fields (#815), in Chromium and Firefox:

1. **Cura's label**, drawn from a theme alone, is 16px on 22px, bold, in the page's text colour, in light and dark.
2. **Material's filled field** is 56px tall and 280px wide at least, squared at the bottom and filled; a press on its
   room under the entry focuses the entry, and the label rises to 12px in the primary colour.
3. **Material's outlined field** focused raises its label in the primary colour.

### `production-page.spec.ts`

A page in Production asks for no rebuild and downloads no dev loop (#240). `hot-reload-code.spec.ts` holds that the same path is
asked for in Development.

### `ssr-hydration.spec.ts`

1. **Hydration keeps the server's class identity on the showroom** (`/`): the classes the hydrated page holds are
   the server's, element for element, once the page holds the arm its window resolves. The server serves every arm
   of an adaptive node behind its media gate, and after hydrating the browser keeps the one arm the window's width
   resolves, its gate staying as the arm's box (#1794, `openspec/specs/adaptive-layout`), so the server's markup is
   read through that rule before it is compared (#2034).
2. **The adopted DOM is interactive**: the showroom's segmented control switches.
3. **The declarative page hydrates by identity and stays alive** (`/declarative`), under the same rule as the first.
4. **A table's cells keep the ids the server gave them**, one element each.
5. **Link navigation is SPA**: an internal link navigates without a full reload.
6. **A link to an undeclared route still lands on the 404 screen.**

### `passkeys.spec.ts`

Chrome's virtual authenticator, driven over the DevTools protocol, creates and signs with no hardware, so
the sample's `/passkeys` page runs a real Web Authentication ceremony through `IPasskeys` (#1017). Every
test also fails on an exception or a rejected promise the page left unhandled, which the runtime's
development overlay would have shown:

1. **A passkey is created, signs in, and is not created twice**: the sample's relying party finds the
   challenge it issued in each answer's client data, and a second creation, which excludes the passkey
   just registered, answers `AlreadyRegistered`.
2. **A server that does not take the answer leaves the page ready to try again**: the first answer
   handed to the server meets a 503, the page says so, and the next press registers the passkey.
3. **Options the server cannot renew are asked for again outside the press**: with the page's clock
   moved a minute on (`page.clock`), a renewal that fails leaves the page with no options and the
   buttons off, and the next renewal brings them back with nobody pressing anything.
4. **Options older than the page uses start no ceremony**: with the page's clock moved past them and no
   renewal fired, a press asks for new options instead, and the authenticator is never asked.
5. **A page outside a secure context has no passkey to offer**: `passkeys.test` is mapped to this
   machine, so the page is served over plain http from a name that is not localhost, and `CreateAsync`
   answers `Unavailable`.

### `uploads.spec.ts`

The sample's `/uploads` page sends files through `FileUpload` to the real upload endpoint (#1215):

1. **A file of three parts reaches the Server Action whole**: 20 MB go as one creation and three parts at
   their offsets, and the Server Action answers the exact length and SHA-256 of what it read.
2. **A file the policy does not accept is refused in its row**: `setup.exe` shows the policy's reason and
   nothing reaches the endpoint.
3. **The server's own refusal reaches the row in its words**: a creation answered 413 shows its body.

### `progress-motion.spec.ts`

An indeterminate bar and a skeleton under a theme's motions (#2999), on the hydration site's `/waiting`, read as computed
values on the markup the server drew (scripts off) and once the runtime has drawn the page:

1. **The sweep and the shimmer run as the theme states them**: 2.4s on the standard curve, and 0.9s linear.
2. **Both stand still where less motion was asked for**: no animation, the glint hidden and the skeleton's box whole.

### `space-scope.spec.ts`

The spacing scale a theme states (#2448), read on the hydration site's `/spacing` page, which holds a section under
a theme on a 6dp grid, a section nested in it that goes back to the default grid, and text outside both. It runs
with its own config, `npm run test:space` (`playwright.space.config.ts`, `E2E_SPACE_PORT` for another port), since
the dashboard config's server does not hold the page. Each case reads COMPUTED values, once on the markup the server
drew (scripts off) and once after the runtime has adopted the page:

1. **A step resolves against the nearest scale**: `--eq-space-s4` is 16px at `:root`, 24px inside the section,
   16px in the nested default section and 16px in the text outside, with the other nine rungs alongside it, and a
   probe padded by `var(--eq-space-s4)` at each label measures that scale's pixels.
2. **The scopes are the sections' own elements**: two elements carry the `eq-space-scope` marker, the text outside
   neither.

`HydrationAssertTests` in `eQuantic.UI.Testing.Tests` serves the same page in-process and holds its hydration and its two
scopes, on a pull request's own run.

### `colour-scope.spec.ts`

The colours of a section (#2310, #2311), read on the hydration site's `/colours` page with the same config, in Chromium
and Firefox, in both modes and at Standard and More. Each case reads what the browser PAINTS, once on the markup the
server drew (scripts off) and once after the runtime has adopted the page:

1. **What names no colour is the nearest theme's**: a text in the section, in the page's theme nested in it and outside
   both, a field's text and hint, and the scrollbars.
2. **A foreground a box states above a section wins**, at rest, and under the pointer when only its hover states one.
3. **A component of the section drawn again alone keeps the section's ink** after a press.
4. **A selected glyph is the section's `OnSelection`**, and keeps its own colour where the nearest theme states none.
5. **A focus ring drawn inside a control is the colour of the section the control stands in** (#2807), and not of one it holds.

`HydrationAssertTests` serves the same page in-process on a pull request's own run, and holds its hydration and its scopes.

### `held-objects.spec.ts`

What a page keeps beside what its prefetch loads (#2922), read on five pages of the hydration site and run with the same config
as the spacing scale's, `npm run test:space`. Each page uses what it keeps once it is mounted and throws when it is not whole, and
each case asks first that the runtime adopted the page and that it left no error:

1. **A focus node takes the keyboard where the page asks, and hands it on** (`/search`): the first result holds the real focus,
   the pointer moves it, and the result whose node says so is no stop of Tab's.
2. **A sheet takes an entry from the keyboard and undoes it** (`/ledger`).
3. **An editor takes text from the keyboard and undoes it** (`/snippet`).
4. **An object of the app goes on from what the server loaded** (`/basket`): each press counts in what its class keeps to itself.
5. **A form refuses what its rule refuses, and takes the rest** (`/sign-in`).

`HydrationAssertTests` serves four of these pages on a pull request's own run, with no real focus and no layout.

### `borders.spec.ts`

A box's borders (#712), on the dashboard's `/borders`. The pixels are read from a photograph of the page:

1. **A side alone tapers around the corners it meets.**
2. **A hover that widens the border leaves the content where it stood**, and the box its size.
3. **A focus ring stays under a press that raises the box**, and the other states drawn over no room, on the server's markup with
   scripts off and again once the page hydrated.
4. **A border with a gap draws the side across from it whole** (#3011), read along the side from one corner to the other.

### `control-states.spec.ts`

What a control's state reaches (#2569, #2602), on the dashboard's `/control-states`, in Chromium and in Firefox: a control of
several nodes is a host that generates no box, a sized state is a slot around one, and each engine matches and glides them itself.

1. **A pressed handle grows about its own centre, gliding, and moves nothing around it.**
2. **A switch turned on glides its handle to the new size**, from code and out of a press.
3. **The handle and its siblings stand where Photon draws them.**
4. **A full corner glides to a small one as it is drawn.**
5. **The ring of a surface a state sizes is drawn round the box in its slot.**
6. **A part follows the control it is part of**: hovered with it and focused with it.
7. **A disabled control shows no state.**
8. **A press or a focus in a disabled control inside a field is not the field's.**
9. **A label follows whether its field holds text**, gliding, and follows it back (#3010), and hover and focus lie over that look.
   With scripts off, a field the server sends a value in is drawn that way.

Each case that reads a glide makes it last a minute before the change, stops it half way and reads it there, then ends it, so
neither the clock nor a slow machine decides what the case sees. An element that declares no glide is given none, and the case fails.

### `customer-search.spec.ts`

A page that cancels the token it handed a Server Action (#3013), read on the hydration site's `/customer-search` and run with
the same config as the spacing scale's, `npm run test:space`:

1. **The next key stops the search before it, in the browser and on the server**: the first key's request is aborted, the
   second's answer is the one drawn, the arguments hold the action's own default and no token, and the server counts the
   search its token stopped.

### `contrast.spec.ts`

Contrast levels (#340): the browser reads the system's setting as `prefers-contrast: more`, emulated
here with `page.emulateMedia`, and the app states nothing:

1. **Muted text steps up when the system asks for more contrast**, in light and in dark: every element
   painted in Muted paints the handoff's More leg, and steps back down with the setting.
2. **A screen the runtime builds after a navigation reads the same level**: no muted text on it paints
   its Standard leg.

Each case reads the page once it has hydrated (`window.__EQ_HYDRATION__`) and the renders the boot schedules then
have landed. Hydration writes each served element's attributes as the client's tree says them, so a mark the test
wrote on the server's markup before the page hydrated went with them, and on a loaded machine the cases read back no
element (#2037).

### `shadows.spec.ts`

A box's shadows (#2482), on the dashboard's `/shadows`, each case on the server's markup with scripts off and again once the page
hydrated:

1. **The first of a list is on top, a shadow is cut under its box, and a spread keeps a square corner.**
2. **A shadow cast sideways falls where its offset says.**
3. **A hover that adds an outer shadow ahead of inner ones glides it in**, read half way through.
4. **A card at the theme's level 3 casts the level's list.**

### `content-security.spec.ts`

The sample turns on the strict Content-Security-Policy with `UseContentSecurityPolicy()` and names no
source of its own (#1270). The browser is the judge: a listener installed before the page's first
script hears every `securitypolicyviolation`, and each test fails on the first one, naming the page,
the directive and what it refused:

1. **Every page is served with the policy, and loads with no violation**: each route the home page
   links to is loaded by its address, and its response carries the enforced policy with
   `'strict-dynamic'`, so a report-only header cannot pass.
2. **Client navigation through every screen raises no violation**: each route is reached by a click,
   so the runtime builds the screen inside a document already under the policy.

### `app-layout.spec.ts`

The sample declares its frame once, as the app's layout (`UseLayout<ConsoleLayout>()`, #1129), and every
screen returns its content only:

1. **The drawer opened on one screen is still open on the next**: at a phone's width the layout's own
   trigger opens the drawer on `/charts`, a link in it leads to `/table`, and the drawer is still open over
   the new page, lighting its destination. The drawer's state is the layout's, so only the instance that
   opened it can still have it open.
2. **The server renders the page inside the layout's frame**: the markup `/charts` is served with, parsed
   and never run, holds the page once, inside the layout's root, after its sidebar and its toolbar, with
   the page's destination lit.
3. **What the payments screen owns still answers inside the layout**: ⌘K opens its palette, its sandbox
   switch and "New payment" answer, now that the screen draws them instead of the frame.

### `listener.spec.ts`

The `/files` screen resizes its tree by the gap beside it, a `Listener` over an empty box (#1562):

1. **The gap follows a drag that runs past it**: the press goes down in the 16 px gap and moves a hundred
   past it, and the tree is a hundred wider. The gap draws nothing, so it hears the press only because it is
   `Opaque`, and every move but the first lands outside it, so it hears them only because a press is followed.
2. **The same gap, deferring, hears nothing**: its mark changed to `defer`, the browser's own hit test with
   the real computed styles finds nothing drawn in the gap, and the same drag moves nothing.
3. **A press elsewhere moves nothing**: a press that went down on the screen's description and is dragged
   across the gap was never the gap's.
4. **A pen's stroke carries its pressure and how it leans** (#1669): Chromium's own pen, pressed harder and leaned
   another way at each move, reads so on the gap, and the mouse after it reads nothing of a pen.

### `direction.spec.ts`

The `/i18n` screen's last section (#1569) holds a calendar, a switch, a swipeable row, tabs, a horizontal
strip and a folded code block, with no test of the direction anywhere in its source. Served with
`?culture=ar`, the page reads right to left:

1. **The calendar's chevrons turn and trade places**: each glyph computes `scale: -1 1` from `--eq-inline`,
   and "Previous month" stands to the right of "Next month".
2. **A switch dragged leftwards turns on**, and **a swipeable row swiped rightwards opens**: both drags
   measure toward the end of the line, which is on the left.
3. **ArrowLeft chooses the next tab** and ArrowRight the previous one.
4. **A horizontal strip reports its offset from its start**: Chromium's `scrollLeft` of -120 reads as 120.
5. **The code keeps reading left to right**: its host says `dir="ltr"`, and no glyph inside it turns.

Served with `?culture=en`, the same screen reads as it always did: nothing turns, a rightward drag turns the
switch on, ArrowRight is the next tab, and a `scrollLeft` of 120 reads as 120.

### `focus.spec.ts`

The keyboard focus moved from code, and one walk for Tab (#1897):

1. **Enter opens the results, the arrows walk them and on past the last, Escape goes back**: on the `/focus`
   screen, Enter in the search field gives the first result the search shows the keyboard, ArrowDown and ArrowUp
   call the focused result's `NextFocus()` and `PreviousFocus()`, the last result's ArrowDown goes on to "Start
   over" because the results' scope hands the walk back to the page, and Escape gives the field the keyboard
   back. The line under the heading follows each `Focus`'s `onFocusChange`. Photon drives the same screen,
   compiled from the same file, with the same keys (`FocusNodeHostTests`).
2. **An arrow past the last result lands where Tab lands.**
3. **The manager's Tab order is the browser's, on every screen, forward and back**: the driver's Tab is switched
   off by stopping the key at the document, before the window where the driver listens, without preventing it,
   so the browser's own Tab walks; the same walk with the driver on is the order `Traverse` answers. Every
   route the home page links is reached by a click from `/focus`, whose focus nodes installed the driver, and
   any difference fails.
4. **The same over content the manager does not own**: raw markup with an input and a link, a frame with
   controls of its own, a native `select`, an editable region and a `summary`, written into the page around
   the app. The frame's controls are walked by the browser, and the walk takes the focus back past them.
5. **A dialog starts on its safe action and gives the focus back to what opened it** (#1899): opened from the
   `/focus` screen's files by a click, by Enter and by a shortcut, and the key that opened it presses nothing in it.
   A file the dialog deleted gives the focus to the button now in its place, two dialogs that close together give it
   to what opened the first, and a focus the page behind asks for comes back into the dialog. Photon drives the same
   dialogs with the same keys (`FocusNodeHostTests`).

### `frame-messages.spec.ts`

The sample's `/frames` page, at `localhost`, frames the same app at `127.0.0.1`, which the browser treats as
another site (#2078). The framed page talks through `IFrameHost` to the origins the app allows
(`Eq:FrameHost:AllowedOrigins`, set by the config to the server's own port at `localhost`), and the
frame hears only the origin it framed:

1. **The framed page posts select, the frame hears it with its origin, and refresh goes back**: a press in
   the frame reaches the page's `OnMessage` with `http://127.0.0.1:<port>`, and the page's `Post` reaches
   the framed page's subscription, once per version.
2. **A message from any other window or origin is dropped on both sides**: what each page posts to its own
   window is heard by neither, while a real message each way still is.
3. **A framing page of an origin the app does not allow is neither heard nor heard from**: served at
   `127.0.0.1`, which may frame the pages (`Eq:ContentSecurityPolicy:FrameAncestors`) and is no frame
   host, the page hears nothing, and the framed page hears nothing from it.
4. **Outside a frame the framed page says so, and its post goes nowhere**: the server renders it unframed,
   and a press sends nothing.

`E2E_PORT` runs the server on another port, beside another checkout's.

### `loop-motion.spec.ts`

The `/layout` screen's last section (#713) has a live dot whose ring pulses and a typing line whose three dots fade in
turn. The browser's compositor runs them, so each test asks it: the animations are paused at a time, and the computed
style is read:

1. **A ring pulses about the centre of its dot, on the curve Photon draws it on**: at five moments of the period the
   scale and the opacity are the ones `CurveSimulation` gives, and the ring's centre has not moved.
2. **Three dots fade in turn, a third of a period apart, and come back.**
3. **Reduce Motion stills every loop the moment it is asked for, and hides the ring**, and gives them back when it is
   turned off. The rule that stills a loop has to beat the atomic class that declares its animation, which only a
   cascade can say.

### `accessibility.spec.ts`

Every route of the dashboard sample, read by axe (`@axe-core/playwright`) as the first document of a fresh context
(#2319). Each route is held to exactly the rules `known` names for it, each with its reason and the issue whose fix
removes it: a new violation fails, and so does one that is gone, whose line the fix removes. A pull request's own run does not
hold it, so a change to what the SDK lowers runs it before it opens.

A route has 15 seconds to load and 15 to hydrate. One that does not, or whose page says it did not load, is a route axe did
not read: the pass goes on to the routes after it, and fails at its end naming the route and what went wrong (#2495). A second
case takes the runtime away from one route and the page's module from another, and holds the pass to naming both.

### `hot-reload-code.spec.ts`

A save of a page that shows a code surface reloads it under the same module URLs (#2196). The spec runs a server of its
own in Development, on `E2E_HOT_PORT` (5232 by default), and edits the sample's `CodeScreen.cs`. The rebuild writes the
modules into the sample's `wwwroot/_equantic`, which the suite's own server serves too, so the spec puts the source back
and waits for the server to rebuild it before it ends. When it can't, it fails and names the modules that still hold the
edit (#2294).

### `sliver-grid.spec.ts`

The sample's `/specimen-wall` page, a list and then a grid of six hundred plates in one scroll view, laid out by the
maximum-extent delegate and building only the rows in view (#2066). It runs in chromium and in firefox, and reads
`fixtures/sliver-grid.json`, written once: Photon reads the same file over the same screen
(`TheSliverGridTableTests`), so the two targets are held to one set of numbers. The test sizes the scroller as a resized
window would, and each case waits for the plates the table names to be built:

1. **The grid counts its columns from the width it has**: at a scroller 590 wide the wall holds 4 columns of 140 by 105
   points, and at 680, the other side of the threshold at 630, 5 columns of 128 by 96, the last column ending where the
   scroller does.
2. **The window of rows built and the content's extent are the table's**: at each width, at the offsets the table names
   (the top, inside the list, in the middle of the wall and at its end), the first and last plate built, whole rows
   only, and the content's extent (`scrollHeight`).
3. **A scroller of a fractional width holds the last plate inside its edge, and cannot be scrolled across**: at a
   device pixel ratio of 1 and of 2, a scroller laid out 801.5 CSS pixels wide, which the browser reports as 802, has
   no plate ending past its edge at the top or at the end of the wall, and `scrollLeft` set to 50 reads 0. The
   instrument is where a plate ends: `scrollWidth` is not one, since it and `clientWidth`
   are both rounded and an overflow of half a pixel reads equal.
4. **A wall made wider at its end is never empty, not for a frame**: at every frame after the resize the view holds plates.
5. **A wall whose scrollbar comes and goes with its width settles** (chromium, with a scrollbar that takes space): in the
   second after, the page writes nothing.
6. **A plate holding a child wider than its column keeps the layout's width, and so does every other**: a child of 300
   put in the first plate moves no column, at each width.

### `sliver-to-box-adapter.spec.ts`

The sample's `/trail-log` page, two lists with a note between them that opens and closes, and a wall of photographs after
them, in one scroll view (#2067). Nothing states the note's height: the view measures it. It runs in chromium and in
firefox, and reads `fixtures/sliver-to-box-adapter.json`, written once: Photon reads the same file over the same screen
(`TheTrailLogTableTests`).

1. **The sightings built and the content's extent are the table's**, with the note closed and open, at each offset.
2. **A note opened and closed above what is read moves nothing, not for a frame**: every frame is read as the
   browser is about to paint it, and one sighting stands where it stood in all of them.
3. **An image that loads above what is read moves nothing**, read the same way.
4. **A note opened in view stays under the pointer**: the offset does not move.
5. **What is typed in the note is there after scrolling away and back.**
6. **Beside a scrollbar that takes space** (chromium), with the note a paragraph that wraps: where the bar comes and goes
   with the content the page settles and writes nothing in the second after, and past the note, made narrower and wide
   again five times, the offset comes back to where it was.

### `sheet-clipboard.spec.ts`

What the `/sheet` screen's copy puts on the browser's own clipboard, and what a paste takes from it (#2269):

1. **A copy of the whole sheet ends at the last row that holds something**: ⌘A twice and ⌘C on 200 rows put the ledger's
   43 on the clipboard.
2. **An empty cell pasted over a full one clears it**, through an empty line on the clipboard, and an undo gives it back.
3. **A cell copied from the sheet lands where it is pasted.**

## The folder

```
tests/e2e/
├── playwright.config.ts        # The dashboard's cases, in Chromium and Firefox
├── playwright.space.config.ts  # The hydration site's
├── playwright.hot.config.ts    # The ones that start a server of their own
├── fixtures/                   # Tables of numbers the native tests read too
├── support/
│   ├── specs.ts                # Where a spec runs, read from the spec
│   ├── pages.ts                # The sample's routes, and the bounded waits for a page to load and hydrate
│   ├── markup.ts, png.ts
└── tests/                      # One spec per file, each saying what it holds in the comment it opens with
```
