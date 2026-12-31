# Design

## Prior art

**Flutter.** `Theme` is an inherited widget: what reads `Theme.of(context)` finds the nearest. But what a widget draws when
nobody named a colour is NOT read from there, and `Theme.build` says why in its own comment ("the inherited themes in
widgets library can not infer their values from Theme"). So it wraps its child in two more inherited widgets, `IconTheme`
and `DefaultSelectionStyle` (the selection and the cursor), and `CupertinoTheme` around them
(`material/theme.dart`, `_wrapsWidgetThemes`). A text's ink is not among them: `DefaultTextStyle` is reset by a `Material`
(`material/material.dart`, `AnimatedDefaultTextStyle` from `textTheme.bodyMedium`), so a bare `Text` under a nested `Theme`
keeps the outer ink until a `Material` stands between them, a surprise its users meet often. The scrollbar and the text
field read `Theme.of` in their own `build`. The lesson taken is the one its comment teaches: the default has to be handed
down by the theme itself, for everything a target picks. What this design does better is that ONE rule covers the text,
the icon, the field, the ring, the selection and the scrollbars, with no widget the author must remember to add.

**.NET MAUI.** A `ResourceDictionary` can hang on any element, and a `DynamicResource` is looked up from the element
through its parents (`Element.OnParentResourcesChanged`, `ResourcesExtensions.TryGetResource`), so a section can replace a
key for its subtree. Each control has to bind each colour to a key, and what a platform control picks by itself (the caret,
the selection, the ring) is a handler's, outside the dictionary. The idea of a dictionary replaced at an element is the one
CSS custom properties give the web, and is what is used here. The binding per property is not: the author binds nothing.

**Blazor.** The framework has no theme. Fluent UI Blazor's `FluentDesignSystemProvider` is an ELEMENT of its own that
declares its tokens as custom properties for what it holds, some eighty of them as parameters. The author must place it, it
adds a box that a flex or a grid parent lays out, and it paints a background unless told `NoPaint`. This design adds no
element, and a `Theme` is the vocabulary's own node on every target.

## Where a colour is picked today

| What | Web | Photon |
|---|---|---|
| The ink of a text, an icon or a drawing that names none | `body { color: var(--eq-color-text-primary) }`, computed at the body | `EmitState.Ink`: own, then the foreground above, then the HOST theme's |
| A field's text and caret | the host theme's `TextPrimary`, as a literal | the host theme's |
| The caret of a code or sheet surface, a pattern's tint, a collapsed look | the same | the same |
| The focus ring, the selection, the placeholder, a table's scrollbars | `var(--eq-color-*)`, declared on `:root` | the host theme's |
| The browser's own scrollbars | `scrollbar-color` on `:root`, computed there | none |

## Decisions

### D1. The nearest `Theme` gives what nobody named, and a foreground above wins

Photon's order already: own, then the foreground above, then the theme. It holds whether the foreground was said inside the
section or outside: a section inside a filled button must not draw the label dark on the fill.

### D2. The web declares the whole set on the child's own element, in one class

Where the section's colours differ from the ones in effect, its child's element carries `eq-color-scope`, a marker, and ONE
class whose rule declares every `--eq-color-*` of the theme: sixty declarations, once a theme and not once a section. The
class is named by the registry of #1947 with the block as its declaration, so two sections with the same colours share it
and two that differ only at More do not. The value is `TokenCss.Value`'s, both contrast pairs behind the toggles the root
flips, so the block needs no media query (measured in Chromium and Firefox, Standard and More, inside a second section too).

It is WHOLE, as a face scope is: the nearest section wins on an element two share because the outer one finds the marker.
`--eq-color-on-selection` is always in it, `initial` where the theme answers none, so the block's text never depends on what
is outside. Nothing is written where the colours are the ones in effect, which is the ordinary case: `ListItem` and
`ListDetail` wrap every styled row in a theme that changes a slot, so the comparison reads the tokens and allocates nothing.

### D3. One list of a theme's colours

`ThemeStylesheet` wrote the list, `ThemeVarMap` copied it by hand, and its twin copied that. A scope would have been the
fourth copy. `ThemeColors` holds it once a side: the name, how a theme answers it, and whether a literal is read back to it
(the document's chrome is not, as today). A theme that grows a colour (#344) reaches the sheet, the map and the scope in one
edit, and a fixture both producers read pins the block.

### D4. A literal is read back through the section's colours

The atomizer turns a literal into `var(--eq-color-x, literal)` where it equals a token of the active theme. Inside a scope
that would name the section's `x`, another colour. So the map is the one in effect where the element was LOWERED. The
browser atomizes during the walk, so the colours in effect are one more of the walk's ambients, kept with a lowered record as
the others are. The server atomizes the finished tree, so the scope's element carries the section's colours and the pass
changes map as it goes down. The two agree as long as no parent writes a colour on its child's element, and a test proves
it by ENUMERATING the node kinds, not by sampling them.

### D5. The ink is a declaration, written only where no foreground is in effect

`color` inherits as a computed value, so the section has to say it again, and CSS cannot tell the page's ink from a
foreground. The walk can: a box whose element has a resting colour sets a flag for what it holds. Without one, the scope's
element gets `color: var(--eq-ink, <TextPrimary>)` as an atomic declaration of its own, unless it says a colour already.

The design first agreed had a second marker and a zero-specificity rule, with an exception for the pressable's reset. The
atomic class needs neither: it outranks the reset by coming later, and "says a colour already" is asked of the element.

`--eq-ink` answers a foreground that only a STATE says (`Hover`, `Focus`, `Pressed`, `Scrolled`, `Collapsed`). No walk can
know it, so the state's own rule writes `--eq-ink: currentcolor` beside its `color`, in the box that has no resting one, and
`color: currentcolor` is `color: inherit`. The section takes the box's colour while the state lasts, mid transition too, and
its own otherwise, which is what Photon draws.

`Collapsed` is the state that is always in effect: its rule applies at every fraction and blends from `currentcolor`, the
colour the box inherits. On a section's own root that is the colour from outside, and the rule outranks the resting ink, so
there the blend is written from the section's `TextPrimary`. It cannot read `--eq-ink`, which the same rule sets for what
the box holds, so a hover above such a root does not reach the blend's start.

### D6. What CSS does not carry by itself

- `::selection` reads the variables of the element it is on. Only its `color` needs a rule, since the sheet writes none
  where the page's theme answers no `OnSelection`: inside a scope it is `var(--eq-color-on-selection, currentcolor)`.
- `scrollbar-color` inherits as a computed pair, so the scope says it again: the section's pair where its theme states one,
  `auto` where only the theme around it does, and nothing otherwise, so an app's own scrollbar CSS still applies.

### D7. What leaves the section keeps its block

`keepSectionValues` (#2821) hands the copy of a carried item and a closing layer what they inherited. For the colours it is
the nearest scope's class, one name, which follows the contrast by itself, and not sixty computed values, which would not.

### D8. Photon reads the section's theme where it picks

`EmitState.Faces` holds the section's theme already. It becomes `Section`, and every painter that picks a colour reads it.
The layout's own copy stays as it is. A field's selection was painted over its
glyphs, which a translucent ring colour allowed. The theme's `Selection` may be opaque, so the band goes under them and the
selected characters are drawn once, in `OnSelection` where it is answered. Elevation stays on the host's theme until #2482, on both targets, so the two agree.

## Risks

- **A raw element between.** `HtmlElement` markup that says `color` in CSS is not read by the walk, so a section inside it
  writes its own ink. That is the escape hatch: whoever writes the CSS states the text's colour as well.
- **Size.** A theme's block is one rule of some five kilobytes before compression, mostly repeated text. Measured on ten
  sections of a heading, a paragraph, a button and a field, markup and rules together: 690 bytes compressed with no
  section, the same with ten whose colours are the page's, 1,773 with ten of one theme, and 2,740 with ten of ten themes.
  Lowering that page takes 0.10 ms with no section, 0.13 with ten of one theme and 0.15 with ten of ten.
