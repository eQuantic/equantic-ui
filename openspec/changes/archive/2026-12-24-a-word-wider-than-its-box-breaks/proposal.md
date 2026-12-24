# Proposal

Closes #2912, a Bug.

## Why

A word wider than the box its text stands in, a long German compound, an address, a file name, was drawn whole on the web:
it ran out of the box, over what stood beside it and past the edge of the page, since CSS breaks no word unless it is told
to. Photon broke it inside a plain `Text`, and in a text with runs it did not: the word kept its line and what was past the
room was clipped. So one screen wrapped three ways, and a heading in German was cut on a phone.

## Prior art

- **Flutter** breaks a word that does not fit a line of its own, in every `Text` and `RichText`, from its engine's paragraph
  (SkParagraph's line breaker falls back to the cluster when a word is wider than the line). An app says nothing.
- **Blazor** draws HTML and leaves it to the app's CSS, so the word overflows. Bootstrap, which its template brings, ships
  `text-break` for it: `word-wrap: break-word` and `word-break: break-word`, an app's to remember.
- **.NET MAUI** has `LineBreakMode` on `Label`: `WordWrap`, the default, breaks at the word's boundary and leaves a longer
  word to each platform's text engine, and `CharacterWrap` breaks at any character.

We follow Flutter: the text breaks the word by itself on every target, and there is no knob.

## What Changes

- **On the web a word wider than its text breaks inside it.** One rule of the theme's stylesheet, `overflow-wrap: break-word`
  and `max-width: 100%`, finds every type role's class. The server and the browser write that class already, so nothing is
  added to a node or to the served runtime, and a page grows by 66 bytes.
- **On Photon a text with runs breaks it too**, on the line the word starts, a link in it included, which stays one stop and
  is heard whole. The cut falls between two letters as a reader sees them.
- **Photon's stand-in measurer breaks it as every shell's does**, so a test lays a screen out in as many lines as a device.
- A text that keeps one line, in a column that does not stretch it, ends at its box with its ellipsis on the web. It ran out
  of the box with none.

### Why `break-word` and not `anywhere`

`overflow-wrap: anywhere` counts a break between any two letters when a box is measured, so a short word beside a long
sentence in a row gave its room away and was drawn a letter to a line. `break-word` breaks at the same places and leaves
the measure alone.

## What it does not do

A container that takes the width of what it holds, inside one that does not stretch it (a column in a column that starts its
children, a padded box, a `Pressable`, a `Stack`), is as wide as the word on the web, and then no word is wider than its
text. On Photon that container stops at the room and the word breaks. That is the container's width and not the text's
break: #2930.

## Impact

- `src/eQuantic.UI.Web/ThemeStylesheet.cs`, one rule for every type role
- `src/eQuantic.UI.Native.Framework`: the layout of a text with runs, and the stand-in measurer
- `openspec/specs/typography`, `openspec/specs/text-measurement`
