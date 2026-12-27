# Design

## Prior art

**Flutter** draws its own scrollers and makes none a stop of its traversal: a `Scrollable` is scrolled by the keyboard
from a control inside it, through its `Shortcuts` and `ScrollAction`. On the web its view holds the focus as one element,
and Tab leaves for the browser past the view's edge. Nothing of its walk has to agree with the browser's.

**Blazor** moves no Tab: every stop is the browser's, scrollers and frames included, and so is every difference between
two engines.

**.NET MAUI** hands the walk to each platform.

**What we take and what we do differently.** Our controls are the browser's own elements, as Blazor's are, so the answer
a person expects is Blazor's: the browser's. The walk exists for what an app says with `Focus`, and where an app says
nothing it must not be noticed.

## Decisions

### Which engine runs the page is read from the page's window

No script can ask a browser where its Tab would stop: `tabIndex` answers -1 for a scroller in both, and `focus()` lands on
one in both. So the rule is chosen by the engine, told by `mozInnerScreenX`, a member of the window that Firefox alone
has. Alternatives: the user agent, which privacy settings rewrite, and a style only Firefox reads, which other engines
adopt for compatibility. The comparison of every screen, run in both engines, fails the day the member goes.

Safari follows Chromium's rule, as before: no engine of ours has measured it (#2739 decides which browsers are held).

### The way into a frame is the browser's

A script that focuses a frame does not enter it where Tab does. The driver already leaves the browser's Tab to run at the
page's edge, holding out of that key what the walk skips, and the way to a frame is the same question with an end. A
frame that stands the other way, where a closed loop wraps onto it, is still focused as an element: the browser's Tab
would not get there.

### A box goes with the only control it held

Holding a control out of one key is a write of `tabindex="-1"`, and in Chromium a box that scrolls is a stop when Tab
stops at nothing inside it, so the write can make a stop of its own. The stops at a scroller are read before and after
the write, and a box that only then became one is held out with it. Reading them from the same rule keeps one place that
knows what each engine does, and in Firefox the two readings never differ, since its rule does not look inside the box.
