# Proposal

Closes #2912 and #2938, two Bugs.

## Why

A word wider than the box its text stands in, a long German compound, an address, a file name, was drawn whole on the web:
it ran out of the box, over what stood beside it and past the edge of the page, since CSS breaks no word unless it is told
to. Photon broke it inside a plain `Text`, and in a text with runs it did not: the word kept its line and what was past the
room was clipped. So one screen wrapped three ways, and a heading in German was cut on a phone.

A text kept inside what holds it met a second defect on the way. On the web what a horizontal `ScrollView` holds was as wide
as the view, since its child is a block, so a line of a log was cut at the view's end with nothing to scroll to (#2938). What
ran past the view, a text in a column that starts its children, could be scrolled to only because nothing bounded it.

## Prior art

- **Flutter** breaks a word that does not fit a line of its own, in every `Text` and `RichText`, from its engine's paragraph
  (SkParagraph's line breaker falls back to the cluster when a word is wider than the line). An app says nothing.
- **Blazor** draws HTML and leaves it to the app's CSS, so the word overflows. Bootstrap, which its template brings, ships
  `text-break` for it: `word-wrap: break-word` and `word-break: break-word`, an app's to remember.
- **.NET MAUI** has `LineBreakMode` on `Label`: `WordWrap`, the default, breaks at the word's boundary and leaves a longer
  word to each platform's text engine, and `CharacterWrap` breaks at any character.

We follow Flutter: the text breaks the word by itself on every target, and there is no knob.

In a horizontal scroller, Flutter's `SingleChildScrollView` lays its child out with no bound on the scroll axis, and MAUI's
`ScrollView` measures its content with an infinite width. Photon does the same already, and the web follows here.

## What Changes

- **On the web a word wider than its text breaks inside it.** One rule of the theme's stylesheet, `overflow-wrap: break-word`
  and `max-width: 100%`, finds every type role's class. The server and the browser write that class already, so nothing is
  added to a node, and only the theme's stylesheet grows, one file every page shares.
- **On Photon a text with runs breaks it too**, on a line of its own, a link in it included, which stays one stop and is heard
  whole. The cut falls between two letters as a reader sees them. A line is found from the count of letters that likely fits,
  so a token of 2,000 letters costs 2.5 ms a frame, and not the 24 ms that halving what is left for each line did.
- **Photon's stand-in measurer breaks it as every shell's does**, so a test lays a screen out in as many lines as a device.
- A text that keeps one line, in a column that does not stretch it, ends at its box with its ellipsis on the web. It ran out
  of the box with none.
- **On the web what a horizontal scroll view holds is as wide as it takes.** It stands in a room of its own, one more element
  in the view, as wide as what it holds takes on one line and never narrower than the view. The content is lowered in it as it
  is anywhere else, so a control in it keeps its own width. In a view it fills it is as tall as the view and no
  taller, so a list that scrolls down inside it still has a height to scroll in. A `Canvas`, a `Drawing` or a `WebFrame` that
  fills gives the room no width: a browser counts 300 pixels for one, and a narrower view scrolled for nothing, so each carries
  a class that the theme's rules find inside a room. They follow the width down from the room, through what is as wide as its
  place, a control that a column, a share or a grid stretches included, and a picture anywhere else, in a card of a row say,
  keeps the 300, since nothing gives it a width to be seen by. The
  first rules listed instead what is as wide as what it holds, and a container left out of that list drew the picture with no
  width at all. One left out of this list draws it wider than its place, where it is seen.
- **A control or a heading around a `Canvas`, a `WebFrame` or a `Grid` that fills is as wide as the place it stands in**, on
  the server and in the browser. The list a wrapper reads its child by knew a drawing and not those three, so a pressable
  around a chart was 300 pixels wide on the web, in a sideways view and out of one. A test asks every node with a width.

### Why `break-word` and not `anywhere`

`overflow-wrap: anywhere` counts a break between any two letters when a box is measured, so a short word beside a long
sentence in a row gave its room away and was drawn a letter to a line. `break-word` breaks at the same places and leaves
the measure alone.

## What it does not do

A container that takes the width of what it holds, inside one that does not stretch it (a column in a column that starts its
children, a padded box, a `Pressable`, a `Stack`), is as wide as the word on the web, and then no word is wider than its
text. On Photon that container stops at the room and the word breaks. That is the container's width and not the text's
break: #2930.

A text a row leaves no room at all breaks its word to a letter a line on the web, where Photon breaks none in a room of
nothing. CSS has no way to tell the two apart that leaves the text's intrinsic size alone. A flexible column of a `DataTable`
the others leave no width is such a room: a name of several lines in it shows nothing, as before, and makes its row taller.
A name of one line, which the dashboard sample's tables have, does not.

`Flexible` children of a row in a sideways view share, on the web, the width that what they hold takes together, where Photon
gives each the width of its own. The view scrolls as far on both.

A `Canvas`, a `Drawing` or a `WebFrame` that fills is drawn with no width on Photon in a sideways view that does not fill its
viewport, and inside what is as wide as what it holds in one that does. The web draws it as wide as the view, and inside what hugs
300 pixels wide, as a browser draws a picture that states none: #3191.

A plain text also breaks where the platform's line breaker finds a place, after a hyphen or a slash or between two Chinese
characters, and a text with runs does not on Photon: #2939.

## Impact

- `src/eQuantic.UI.Web/ThemeStylesheet.cs`, one rule for every type role
- the lowering of a horizontal `ScrollView`, in the server's realizer and in the browser's
- `src/eQuantic.UI.Native.Framework`: the layout of a text with runs, and the stand-in measurer
- `openspec/specs/typography`, `openspec/specs/text-measurement`, `openspec/specs/scrolling`, `openspec/specs/layout`, and `openspec/specs/data-table`, whose cell cuts what has a
  width of its own and no longer a text of several lines
