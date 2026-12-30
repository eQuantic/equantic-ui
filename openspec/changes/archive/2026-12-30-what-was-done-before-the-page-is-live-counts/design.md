# Design

## Prior art

**Flutter** and **.NET MAUI** draw no page before the app runs, so neither has the question.

**Blazor** empties what was prerendered on the root component's first interactive render (`BrowserRenderer.updateComponent`, which clears
`elementsToClearOnRootComponentRender`), so what was typed goes with the field. Keeping the markup is asked for in
dotnet/aspnetcore#42561.

**React**, which hydrates as we do, compares each field with the value the client's tree gives it (`hydrateInput`, `hydrateTextarea`,
`hydrateSelect`), and queues the ones that differ. After the commit it dispatches at each the events a browser sends for the change
(`replayChangeEvent`). It is behind `enableHydrationChangeEvent`, on in its experimental channel alone. Of a group of radios it tells the one
that is picked.

What is taken: the field speaks for itself, with the browser's own events, after the page is up. What is done otherwise is how a field is
known to have been used, below, and the parts the client draws again, which React leaves empty.

## A field that was used

React compares with the client's value, so a field nobody touched whose value the client decides otherwise counts as typed in. Hydration
already compared with the markup (`value` with `defaultValue`), which is what the person saw, and that stands.

It is not enough by itself. A browser writes a value of its own where the markup has none it takes: a range stands at its middle and a colour
at black, and `defaultValue` is empty for both, so both would be told to the page as a person's doing, on every load. So a field that differs
from its markup's word is compared with what that markup makes alone, parsed once more in a template. The same reading answers for a list,
whose markup says which option is picked only when one is. Measured in Chromium and Firefox over sixteen inputs and six lists, all of them as
the page left them: none differs, and each list with an option does once another is picked.

A textarea is read by `defaultValue` alone. Its markup, written out and parsed again, loses a first empty line, and no browser writes one for
it.

## When the page hears

After the root is mounted, and after its `OnMount`: what the person did is a gesture, and a gesture comes after the page is up. So a page
that fills a field as it mounts has the person's words over its own, as it would for a gesture a moment later. The handler runs in the same task as
the hydration, so nothing renders between.

A browser says `change` as a text field is left, so one that is still being typed in is told by `input` alone. A box, a radio, a list and a
file say both at once.

## A part drawn again

`drawOver` stands around the two places where the client's elements take the server's place (`UNMEASURED_MARK`, and the full mount that
follows a hydration that failed). Fields are paired by what names them, tag, type, `id`, `name`, label and placeholder, in the order they
stand, and only where the two parts have as many of that name. A box and a radio are named by their value too, which is what tells a group's
apart, and an option of a list is known by its value and not by its place. The trees may differ, which is why the part is drawn again, and
words in a field they were not written in are worse than words written again.

## What it does not do

A press before the page is live is still lost, on a button and on a box the vocabulary draws, which is one: nothing on screen said it was
taken. The code editor and the sheet take the keyboard through a field nobody sees, and show nothing of what is typed until they are live.
