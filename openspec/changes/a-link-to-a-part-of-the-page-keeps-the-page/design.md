# Design

## Prior art

**Flutter** keeps the page, because the fragment is no part of what it routes by. On the web `PathUrlStrategy.getPath()`
answers the path and the query, and leaves the hash out unless the app asks for it (`url_strategy.dart`). When the browser
fires `popstate` for an entry the app did not push, `MultiEntriesBrowserHistory.onPopState` hands the framework that path as
a new route information (`navigation/history.dart`), the parser answers the same configuration, and the `Navigator` keeps the
page it has. A move within a page is not something Flutter's web apps get from the browser, since their page is a canvas.

**Blazor** decides before it navigates. `performInternalNavigation` in `NavigationManager.ts` asks `isSamePageWithHash`, and
an address that differs from the current one only by its fragment saves the entry, scrolls to the element and returns, before
the callbacks that can hold a navigation back. Going Back over it reaches `Router.cs`, which renders the same route and keeps
the component it already has, then scrolls to the fragment.

**.NET MAUI**'s Shell reads a fragment out of the address it is given and carries it on the request (`ShellUriHandler.cs`,
`ShellNavigationRequest.cs`), and nothing that navigates reads it from there. Scrolling to an element is the page's own call
(`ScrollToAsync`).

What is taken is their one answer, that a fragment is a place and not a page. Two things differ. Blazor compares the new
address with the browser's, which has already moved while a page loads, and this router compares it with the page that is on
screen. And where Blazor scrolls by itself, the move is left to the browser, which also takes the keyboard there and matches
`:target`.

## The page on screen

- **The router holds the address of the page on screen**, path and query. The browser's own address answers another question:
  a navigation moves it before its page has loaded, and Back moves it before `popstate` says so. Comparing with it, every
  `popstate` would look like the same page.
- **The address changes hands when the next page is drawn**, not when its navigation ends. The boot script says so
  (`drawing()`) once the bundle and the data are there and nothing waits any more. A page that goes to a part of itself as it
  mounts does it inside the navigation that drew it. With the address set at the end, that `popstate` belonged to another page,
  and the page was drawn again, mounted again, and went there again, for as long as it stayed. The scroll the navigation
  would have ended with gives way to the one the page asked for, or to the page's top when it holds no such part. Nothing is
  written on the entry of a page that has not landed: the window still stands where the page before it did.
- **The route and the title change hands with it.** They were published as the navigation began, and the page on screen goes on
  building while the next one loads: a clock that ticked meanwhile drew `/users/1` with the id of `/users/2`, and a menu marked
  a place nobody saw yet (`Navigator.Of(context).Location` read the browser's address). A navigation that ended built the page
  anew and hid it. A page that is kept would go on showing it. A layout that builds meanwhile keeps what it draws over its
  page's address, where it made the next item's component and showed it with nothing loaded (#2770).
- **Back before the next page is drawn** ends that navigation. The page never left, so it stands where the reader left it,
  whatever its entry holds: an entry reached by Back or Forward holds nothing, since no one can write on it once the browser
  has moved. A module of the page that was let go may still fail, and then draws no error over the one on screen.
- **An error in a page's place has no address.** The boot script answers `false` when it drew one, and the next move, within
  that page or not, asks for the page again. Held as the page on screen, Back to another part of it kept the error.
- **A page drawn again is let finish.** `Navigator.Go` to the page's own address asks for it with its new data. A move within
  the page meanwhile is not the reader coming back from another: it goes there now, and the page drawn again lands there.
- **A page that sends the reader on as it mounts lands too.** It is what they see while the next one loads, and what they keep
  if they come back first, so it stands at its own top and not where the page before it was scrolled.

## The move

- **The browser moves.** A click on a link to a part of the page was already left to it. `Navigator.Go` to one is
  `location.assign`, which adds the entry, scrolls, takes the keyboard's next stop to the target, matches `:target` and fires
  `popstate`, as a click does. Measured in Chromium and Firefox. A `pushState` and a scroll of the router's own would give the
  scroll alone.
- **From the address as the browser holds it.** `/plans?#prices` is `/plans` to the router, whose query is empty, and another
  document to the browser. The fragment is put on the browser's own address, so the document is never loaded for it.
- **The scroll is written on the entry that is left**, before the browser adds the next. The router takes the restoration of
  the scroll from the browser (`history.scrollRestoration = 'manual'`), so an entry with nothing written has nowhere to
  return the reader, and Back went to the top.
- **`popstate` scrolls to what the entry holds**, or to the fragment. A fragment that names nothing leaves the reader where
  they are, and `#top` is the top of the page when no element carries that name, as the browser reads it.
- **Navigation guards are not asked.** They answer whether the reader may leave the page, and nothing leaves. A click on such
  a link never asked them.

## What it does not change

A link to the address of the page with no fragment is the browser's to load, and `Navigator.Go` to it draws the page again.
A scroll view inside the page is not given its own offset back by Back, as a browser does not. On Photon a bookmark is
inert, as the wiki says of it, and a destination is handed to the app's own handler as it was written.
