# Design: a control's parts follow whether its entry holds text, and a state changes the type of a part's text

Issue #3010, split out of #815, whose design keeps the field written on this (decisions D3, D4 and D7 were written
there and moved here, corrected by the measurements below). The decisions keep their numbers.

## Prior art

Read for #815's design (its "Prior art" names each file and page):

- **Flutter.** `InputDecorator` is handed `isEmpty`, `isFocused` and `isHovering` by the field, which listens to its
  controller and rebuilds on each. The label floats by a transform (one controller, 167 ms, scale 0.75), so the raised
  label's line and tracking are the resting one's scaled, not a type style of their own.
- **Jetpack Compose.** A field is in one of three phases (focused, unfocused and empty, unfocused and not empty),
  computed from the text in composition; the label's type is `lerp(bodyLarge, bodySmall, progress)`, a real style set at
  each frame.
- **Material Web.** `populated` is a class the element sets from its value in script, so a page whose script has not run
  draws the label over a value.
- **Blazor and .NET MAUI.** Neither has a state for "holds text": MAUI's `Entry` states a text, a placeholder and a clear
  button's visibility.

What this takes and does better: Compose's real raised style, told by the realizer as a focus is, so nothing rebuilds and
the first paint of the server is already the populated one.

## Decisions

### D3. A control's parts follow whether its entry holds text: `Populated`

Three ways were weighed: the component rebuilds when the text becomes empty or stops being so (a handler on every field,
and a field typed into before the page's code runs keeps its label over the text); the component passes a boolean it
computed (the same); **the realizer tells it, as it tells a focus** (taken).

`BoxStyle.Populated` is a `StyleDiff` applied while the control the box is inside is populated, and
`PartStyle.Populated` its mirror. A control is populated while a `TextEntry` it holds, and no `Control` nested in it
holds, has text, or as its `Control` says: `Control(child, disabled, populated)`, where `populated` is null (follow the
entries), true or false.

**Only a `Control` is populated.** A `Pressable` inside one is a part of it (#2602), so a box inside that pressable
follows the field's populated fact, while it follows the pressable's hover, focus and press. A `Pressable` holds no
entry. A box outside every `Control` never applies the diff. A disabled control still shows it: a disabled field with a
value keeps its label raised.

The order, member by member: the box's own style, `Scrolled`, `Collapsed`, `Populated`, `Hover`, `Focus`, `Pressed`. It
is what a field IS, so it lies under what the pointer and the keyboard do. `Simulated` pictures no populated state: a
picture of a populated field is a field with a value.

**The web.** A rule on the control's host, by CSS alone:
`.eq-control:has(<an entry that shows a value>)`, where "shows a value" is
`.eq-entry:is(:not(:placeholder-shown), :autofill)` (measured, 1.2; the entry's own class, so the text area a code
or a sheet surface types through and an input the app writes by hand are not read, as Photon reads `TextEntry` alone), or the host's `eq-populated` class for a
control that says so. `:placeholder-shown` needs a placeholder to be present, so **every entry inside a `Control` writes
one**, a single space when the app states none.

**Which entries are a control's own.** CSS has no "not inside a nearer control" relative to the anchor of `:has`, so a
control nested in another carries its depth (`eq-control-2`, `eq-control-3`, counted in `Control`s alone) and the rule
of a box at depth d anchors on the control of that depth and leaves out an entry that d + 1 controls stand above. A
control that is not nested, which is every field, writes the class it wrote before. So the outer field stays populated
when its own entry holds text AND a nested control's does, which the pattern the focus family uses
(`:not(:has(<nested> <state>))`) would have lost: a focus is on one element, a value may be in several.

**The specificity** is (0,1,3): over the box's resting class, its header's scroll (0,1,1) and its collapse (0,1,2), and
under the control's hover (0,2,0), focus and press. A selector `html body :where(<anchor>) .class:not(eq-none)`, the
last part naming no element, gives it.

**Photon.** The control's scope gains the fact from the editing value of the entries its position holds, each time a walk
enters it, so it follows a keystroke from one frame to the next. A composition in flight counts, as the browser's value
holds it.

**Email** has no state: a field in an email is drawn at rest (#2451).

### D4. A state changes a text's type: `StyleDiff.Type`

`StyleDiff.Type` is a `TypeStyle?` that replaces, while the state is active, the type the box hands down to the text and
the entry inside it that state none of their own. `PartDiff` mirrors it as `Role` and `Type`, a style winning over a
role, and `Resolve` reads the role from the theme. It glides on the geometry channel (`StyleChannels.Size`).

**The web** (measured, 1.3: a text with its own type class never takes a type from the box). A box one of whose diffs
states a type is a box that TYPES its text:

- it says what it hands down on itself: its `ContentStyle.Type` as four declarations, else the `eq-type-{role}` class of
  its role (`BodyL` when none is handed down), which carries the face;
- every text and entry under it that states no type of its own takes `eq-type-inherit` in place of a role's class and
  writes no type of its own, so it inherits; a box between them that states a `Role` or a `Type` of its own hands down
  its own, as before;
- each state writes `font-size`, `line-height`, `letter-spacing` and `font-weight` on the box, and `font-family` and
  `font-style` where its type names a face or a slant (one it leaves unnamed stays what it is under the state, on both
  targets), and the
  box's transition on the geometry channel names the first four: a face does not interpolate.

A rich paragraph's runs that state a size keep it.

**Photon** shapes the text at the state's style, and at the interpolated style while it glides: the size, the line height
and the tracking interpolate, the weight interpolates as a number and is drawn at the nearest weight.

### D7. An entry takes its look from the part it is in

- `TextEntry` takes its ink (`BoxStyle.Foreground`) and its type (`ContentStyle.Role` and `.Type`) from the box around it,
  as a `Text` does. Its `role` is `TypeRole?`: null is the box's, and `BodyL` when none is handed down.
- `ContentStyle.Caret` is the colour of the caret of an entry inside, and `PartStyle.Caret` its mirror. None handed down
  is the colour it had.
- `TextEntry.DrawsPlaceholder` (true by default). False draws no placeholder and the entry still announces its
  `Placeholder` as its placeholder. **On the web the words stay in the native `placeholder` attribute and only the
  `::placeholder` pseudo-element is hidden** (measured, 1.2: `aria-placeholder` beside a native `placeholder` of one space
  is not read, the native one wins). `theme.Placeholder` stays the ink of an entry that draws its own.
- `TextEntry.ReadOnly`: the text can be selected and reached by the keyboard, every edit is refused, and a screen reader
  is told.

### A field says its placeholder beside its name

`SemanticNode.Placeholder` carries `TextEntry.Placeholder` to the shells. A field with a label is named by the label and
says the placeholder beside it; a field with none is named by the placeholder, and the member is null, so it is said
once; so it is where the label and the placeholder are the same words. Each shell says it with its platform's own:

| Platform | Said as | When |
|---|---|---|
| macOS | [`accessibilityPlaceholderValue`](https://developer.apple.com/documentation/appkit/nsaccessibilityprotocol/accessibilityplaceholdervalue()), "the placeholder value for the accessibility element" | always: VoiceOver chooses when to read it |
| Android | the node's [hint text](https://developer.android.com/reference/android/view/accessibility/AccessibilityNodeInfo#setHintText(java.lang.CharSequence)), after the label | while the field holds nothing, when Android shows a hint |
| Windows | [`UIA_HelpTextPropertyId`](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-automation-element-propids), which "can be supported with placeholder text appearing in edit or list controls", before what describes the field | while the field holds nothing, "prior to the user's actual input" |
| iOS | the field's `accessibilityValue` | while the field holds nothing |

**iOS has no placeholder property**, and [`UITextField`'s documentation](https://developer.apple.com/documentation/uikit/uitextfield)
says only that text fields are accessible by default. That an empty `UITextField` answers its placeholder as its value is
what XCTest is commonly seen to read from one; **it is not stated by Apple and was not measured here** (a bare simulator
process computes no accessibility value, for a filled field either). It is owed a run of VoiceOver or of a UI test.

**A field that draws its own placeholder** (`drawsPlaceholder: false`) draws the words in a `Text` it marks
`ExcludeFromSemantics`, which the web writes as `aria-hidden` and Photon leaves out of its tree, so they are heard once,
from the entry.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| `Populated` | a rule on the control's selector | the control's scope | none | `StyleCoverageSuite` on each realizer; a browser test with scripts off and after a keystroke; a Photon frame before and after a character |
| A state's type | four declarations in the state's rule, the texts inheriting | shaping at the state's style | none | `StyleCoverageSuite`; a test of the line box at rest and in the state on both targets |
| An entry's ink, type, caret | inherited | read from the walk's content | the text of the value, as before | tests on both realizers |

## Measured

Each on 2026-12-26, with the script kept in the delivery's proof folder (`measure.cjs`, `autofill.cjs`).

**1.2, `:placeholder-shown`** (Chromium 145 headless shell, Firefox 146, scripts off). An empty `input` and `textarea`
with `placeholder=" "` match it; with no `placeholder` attribute an empty input does not, so the rule would call it
populated: the space is needed. An input or a textarea with a value, a password included, does not match it, on the first
paint and after typing with no script run, and matches it again after the value is erased. In Chrome 159, filled through
the DevTools protocol's `Autofill.trigger` (a real autofill, which the headless shell cannot drive), the entry matches
`:autofill` and no longer matches `:placeholder-shown`. Chrome's preview of a suggestion, and its fill of a saved password
before any gesture, were not driven, and there `:autofill` is what says the field shows a value, so the rule asks both.
Firefox's autofill cannot be driven from a test. **WebKit was not measured**: no driver on this Mac.

**1.2, a drawn placeholder.** In Chromium and Firefox an input with `placeholder=" "` and
`aria-placeholder="name@example.com"` is announced with the placeholder `" "`: the native attribute wins, and an input with
`aria-placeholder` alone announces none. An input with `placeholder="name@example.com"` whose `::placeholder` has
`opacity: 0` announces it.

**1.3, a state's type reaching the text** (both engines). A `span` carrying `eq-type-bodyl` keeps 16 on 24 under a box
that states 12 on 16; a bare `span` takes the box's; an `input` with no rule of its own keeps the user agent's font and
takes neither.

**1.5, a type gliding on Photon** (`PerfHarnessTests.AFrameOfATypeGlide_StaysUnderItsCeiling`, eight labels in eight
controls, one gliding, recycled frames). A frame allocates 20,665 bytes and takes 0.11 ms with the headless measurer,
which shapes nothing: a platform's shaping and rasterizing of the gliding text, once per frame for the text that glides,
is not in that number. Each size a glide passes is a raster of its own in `TextRasterCache`, whose 4,096 entries, the
least recently used first out, bound what glides leave behind. The ceiling is 23 KiB, an eighth over.
