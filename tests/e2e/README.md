# eQuantic.UI E2E Tests

Testes end-to-end usando Playwright para validar SSR, hidratação e comportamento do framework.

## Instalação

```bash
npm install
npx playwright install
```

## Executar Testes

```bash
# Executar todos os testes
npm test

# Executar com UI
npm run test:headed

# Modo debug
npm run test:debug

# Interface interativa
npm run test:ui

# Ver relatório
npm run report
```

## Testes Implementados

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

CI does not run Playwright (no job serves a site to it); `HydrationAssertTests` in `eQuantic.UI.Testing.Tests` serves
the same page in-process and holds its hydration and its two scopes.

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

`HydrationAssertTests` serves the same four pages in CI, with no real focus and no layout.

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
removes it: a new violation fails, and so does one that is gone, whose line the fix removes. No CI job runs it: like the
rest of this suite it runs by hand, so a change to what the SDK lowers runs it before its pull request opens.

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

## Estrutura

```
tests/e2e/
├── playwright.config.ts    # Configuração do Playwright
├── playwright.space.config.ts # The cases served by tests/HydrationSite: the spacing scale's, the cancelled search and the kept objects'
├── support/
│   └── pages.ts               # The sample's routes, and the bounded waits for a page to load and hydrate
├── tests/
│   ├── accessibility.spec.ts  # Every route read by axe (#2319)
│   ├── app-layout.spec.ts     # The app's layout stays mounted (#1129)
│   ├── customer-search.spec.ts # A page cancels a Server Action (#3013; playwright.space.config.ts)
│   ├── contrast.spec.ts       # Contrast levels in a real browser (#340)
│   ├── sliver-grid.spec.ts    # A grid is a sliver of a scroll view (#2066)
│   ├── sliver-to-box-adapter.spec.ts # A box is a sliver measured where it stands (#2067)
│   ├── frame-messages.spec.ts # A page and the page it frames talk (#2078)
│   ├── listener.spec.ts       # A listener in a real browser (#1562)
│   ├── loop-motion.spec.ts    # Loops, and Reduce Motion, in a real browser (#713)
│   ├── focus.spec.ts          # The focus moved from code, and one Tab walk (#1897)
│   ├── content-security.spec.ts # The strict policy in a real browser (#1270)
│   ├── passkeys.spec.ts       # Passkeys through IPasskeys (#1017)
│   ├── held-objects.spec.ts   # What a page keeps beside its server's data (#2922; playwright.space.config.ts)
│   ├── sheet-clipboard.spec.ts # A sheet's copy and paste on the browser's clipboard (#2269)
│   ├── space-scope.spec.ts    # A theme's spacing scale, nearest wins (#2448; playwright.space.config.ts)
│   ├── uploads.spec.ts        # Uploads through FileUpload (#1215)
│   └── ssr-hydration.spec.ts  # Testes de SSR/hidratação
└── package.json
```
