# Design

#2602, a slice of feature #2451 of epic #1035, designed on 2026-12-22 together with #2569
(`a-state-changes-a-boxs-shape-and-its-own-size`), which reshapes the same types and lands first. It is the
style primitive #2572 (icon buttons, selection controls, chips) and #815 (the text field) wait for, and it is on
the 1.0 path.

Every claim about the tree names the file or the command that shows it, read on `79c96f74e` (#2568's branch).
Every claim about a design system, a framework or a platform names the page it was read on, in "Sources", each
read on 2026-12-22, the sources downloaded and read as files.

## The start, measured: the issue is half overtaken

The issue says "a hover, a press or a focus is a diff of the box the pointer or the focus is on". That stopped
being true with #1391 (issues #508, #614 and #616), which `openspec/specs/interaction-states` holds: "A hover
inside a control is the control's", "A control's press shows on every box inside it", "A control's focus shows
on every box inside it". On the web the three are families whose selector starts at the nearest enabled
`Pressable` (`StyleSink.StateSelector`); on Photon the pressable's visit sets the scope its boxes read
(`EmitVisitor.cs`, `PressScope.ControlHovered`, `.InPressedControl`, `.InFocusedControl`). So a box around a
button's icon that states `Hover = new StyleDiff { Foreground = brand }` is recoloured when the BUTTON is
hovered, apart from the label, today, on both targets. #2568's design read the spec's first requirement ("While a
box is hovered") and missed the one #1391 added; its row R14 and this issue repeat it.

What is NOT there, and is this slice:

1. **A slot states one part.** `ButtonTheme` has `Container` and nothing for the icon, and `Button` draws its
   leading node and its spinner in the container's ink (`Button.cs`). So a theme cannot state Fluent's subtle
   button or Material's disabled icon, though the realizers could draw both.
2. **Only a `Pressable` is a control.** A control made of several nodes has no state its parts can read. The
   text field is the measured case: `TextInput` keeps `_focused` in its own state and rebuilds on every focus
   and blur (`SetState(() => _focused = focused)`), which on the web is JavaScript and a second lowering where a
   selector would do; its border is recoloured by that rebuild; nothing is drawn for a hover, which Material and
   Fluent both state; and `Simulated(SimulatedState.Focused, …)` cannot picture a focused field, since the
   picture reaches boxes and the field's focus is no box's.
3. **A box inside a DISABLED control keeps its own hover** (`_inEnabledControl ? ControlHover : ":hover"`;
   `ControlHovered = null` under a disabled pressable). No author read here draws a hover on a disabled control.

## Prior art

**Flutter.** A value that varies by state is a `WidgetStateProperty`, a function from the SET of the component's
states to a value, one per member (`ButtonStyle` has sixteen), resolved against `statesController.value` in the
button's own build (`button_style_button.dart`). The icon's colour is one of them (`iconColor`, falling back to
`foregroundColor`), so a part beside the label is a member the button's author thought of. What the button does
not build takes what it hands down (`DefaultTextStyle`, `IconTheme`). A text field's decoration is handed
`isFocused` and `isHovering` as parameters by the field's state, which listens to its focus node and wraps the
field in a `MouseRegion` (`input_decorator.dart`): a rebuild per hover and per focus. It costs a function per
member, which nothing can serialize or merge member by member, and a state that only the component which owns the
controller can read.

**Jetpack Compose.** The control's state is an object, an `InteractionSource`, that the parts which emit
(`hoverable`, `focusable`, `clickable`, `draggable`) and the parts which draw are handed: "This allows hoisting
the `MutableInteractionSource` out of the component and observing all the `Interaction`s produced by the
component. You can use this to control the appearance of that component, or any other component in your UI."
Which control a part follows is whichever source it was handed, so a nested icon button with its own source is
another control, and a track handed the slider's source is part of the slider. Its interactions "don't interpret
which user actions might take priority over other actions"; the ripple shows "the most recent interaction" of
hover, focus and drag (15 ms in and out for a hover, 45 ms in for a focus) and draws the press as a ripple OVER
that layer. It costs a recomposition per state and an object threaded by hand.

**SwiftUI.** A style is handed the control's state as facts: `ButtonStyleConfiguration` has `label`, `isPressed`
("whether the user is currently pressing the button") and `role`, and a view reads `isEnabled` from its
environment ("whether the view associated with this environment allows user interaction"). The condition flows
down the tree; the look is code.

**.NET MAUI.** Visual states belong to one element, and its setters reach others: "it's also possible to create
visual states that are attached to a single element, but that set properties on other elements within the same
scope", by `TargetName`. That is .NET's own form of this issue's sentence. The states of a group "are mutually
exclusive", so a look for two at once is a state someone names, and the common ones are `Normal`, `Disabled`,
`Focused`, `Selected` and `PointerOver`, with `Pressed` on a button.

**Blazor** styles with CSS; its Fluent UI library's token page answered no content on 2026-12-22.

**The authors, on the web.** Fluent UI React v9 writes the part under the control's state: the subtle button's
`':hover'` holds ``[`& .${buttonClassNames.icon}`]: { color: tokens.colorNeutralForeground2BrandHover }``, and its
pressed look is `':hover:active,:active:focus-visible'`. Its input's WRAPPER takes `:hover`, `:active` and
`:focus-within`, so a button inside the field keeps the field focused. Its switch styles the indicator and the
label from the hidden input's state (`':enabled:checked'` holding ``& ~ .${switchClassNames.indicator}``), a
condition holding its own hover and press. Material Web writes `.selected:not(.disabled):active .handle`, and its
text field is focused only while the input itself is (`this.focused = this.inputOrTextarea?.matches(':focus')`).
Handoffs name the same thing `group`: "mark the parent with the `group` class, and use `group-*` variants like
`group-hover`", with a name for a nested one (`group/{name}`).

What they agree on: **a state belongs to the control, a part is drawn for it, and the control is a scope around
its parts.** They differ on whether a control nested in another is part of it: Fluent's field says yes for a
focus and a press, Material's says no, Compose leaves it to whoever threads the source.

What this design does better: the scope is a node of the tree, so it is the same on every target and no object
is threaded; the look is data on the part, so it crosses to the browser and merges member by member; on the web
it is a selector, with no rebuild and no JavaScript; and a gallery can picture it (`Simulated`).

## Decisions

### D1. The rule, and the shape an app writes

**A box's `Hover`, `Focus` and `Pressed` (and `Dragged`, when #2481 lands) are its control's, and its control is
the nearest one around it.** This is the tree's rule already; this slice makes it hold for every control. An app
writes a state where it writes the part, as a diff of the part's box or of its look:

```csharp
// Fluent's subtle button, as an app composes it out of the vocabulary.
Pressable(onPressed: Save, child:
    Box(new BoxStyle { Foreground = grey26, Hover = new() { Background = grey96, Foreground = grey14 } },
        Row(children: [
            Box(new BoxStyle { Hover = new() { Foreground = brand80 }, Pressed = new() { Foreground = brand70 } },
                Icon(Icons.Check)),
            Text("Save"),
        ])))

// The same from a theme, for the catalog's Button.
theme.With(button: new ButtonTheme
{
    Icon = new() { Ghost = new() { Hover = new() { Foreground = brand80 }, Pressed = new() { Foreground = brand70 } } },
})
```

The alternatives, each weighed against what Material 3, Fluent 2 and Apple state:

| Shape | What it buys | Why not |
|---|---|---|
| A state named on the part (`Hover`, `Focus`, `Pressed`), read from the nearest control | what the tree has; one line per part; data | taken |
| A scope the control provides, as an object threaded to its parts (Compose's `InteractionSource`) | a part can follow any control, however far | an object an app threads by hand through every builder, and no selector can follow an object: the web would need the rebuild this slice removes. The nearest control, with a node that says where a control starts (D2), reaches every case read |
| A named scope (`group/{name}`) | a part follows a control that is not the nearest | no author read here needs it: a part that follows the row and not the button in it is written outside the button. Additive on `Control` if one does |
| A combination of states per look (a selector, MAUI's named state) | "hovered and pressed" apart from "pressed" | every author's combination read here is two looks laid over each other in a fixed order (D4), or a CONDITION holding its states (D5). A member per combination multiplies every recipe |
| Flutter's `WidgetStateProperty` map | any function of the set | a function per member: nothing serializes it, merges it member by member, or lowers it to a selector |

### D2. A control of several nodes says it is one: `Control`

A new node of the vocabulary, a wrapper like `Group`: it draws nothing, takes no focus, answers no key and adds
no geometry.

```csharp
// A field composed by an app: its label, its box and its line follow the field.
Control(disabled: locked, child:
    Column(children: [
        Box(label.ApplyTo(new BoxStyle(), theme), Text("Email")),        // Focus = { Foreground = Primary }
        Box(container.ApplyTo(box, theme), Row(children: [ leading, TextEntry(email, onChanged: Set), clear ])),
        Box(helper.ApplyTo(new BoxStyle(), theme), Text(hint)),
    ]))
```

- **What it is in.** A `Control` is hovered while the pointer is over anything it holds; focused while a stop it
  holds has the focus that stop shows (the keyboard's, for a pressable; any, for a text entry); pressed while a
  press is held on anything it holds. A `Pressable` keeps its own three as they are.
- **Which control a box follows.** The nearest `Pressable` or `Control` around it. So the boxes of a button
  inside a field follow the button, and the field's own boxes follow the field.
- **Where a control stops.** A `Pressable` inside a `Control` is a part of it: its focus and its press are the
  control's too, which is Fluent's field and a slider whose track halves are pressables. A `Control` nested in a
  `Control` is a control of its own: its focus and its press are not the outer's, which is Material's field with
  an icon button inside (`Control(iconButton)`). A hover is where the pointer is, so it reaches every control
  around it, as it does for a pressable in a pressable. Composition decides, with no flag: it is Compose's rule
  (whoever is handed the source), written as a node.
- **A `Pressable` in a `Pressable` stays as #616 left it**: two controls, neither a part of the other.
- **`Simulated` pictures a `Control`** as it pictures a pressable, so a gallery draws a focused field.
- **Why a node and not a flag on `TextEntry` or `Adjustable`**: the entry is a leaf beside the label and under the
  container, so it is no ancestor of the parts that follow it; and a capability is a node around any child
  (`docs/PRINCIPLES.md` 15).
- **Would the word exist if the web did not?** UIKit's `UIControl`, WPF's and MAUI's `Control`, and the tree's own
  prose ("the CONTROL this box is inside", `BoxStyle.Focus`). Flutter has no node for it: its nearest are
  `FocusableActionDetector` and the `statesController`, both objects of one widget.

### D3. A disabled control shows none of its states

`Control(disabled: true)` and a disabled `Pressable` alike: no box inside applies a `Hover`, a `Focus` or a
`Pressed` diff, real or pictured, up to an enabled control nested in it. The hover is the change: a box inside a
disabled pressable applied its own until now.

### D4. Several states at once

The order stays the tree's, member by member: the box's own style, its header's scroll and collapse, then
`Hover`, then `Focus`, then `Pressed`, and `Dragged` above them when #2481 adds it. A member a stronger state
does not name keeps the weaker one's.

- **Fluent** needs nothing else: its pressed look is written under hover and active together and is the pressed
  tokens alone, and its focus is a ring (#2531).
- **Material's state layer** is one layer at a time in Compose (hover 0.08, focus 0.1, dragged 0.16), the most
  RECENT of the three, and the press is a ripple over it. The fixed order differs from Compose in one sequence
  (focused first, then hovered: Compose shows the hover's 0.08, this order the focus's 0.1), which no selector
  can tell apart. Flutter's Material 3 buttons use a third order (pressed, hovered, focused). What Material's
  specification says could not be read (`m3.material.io` answered a title). The press over the layer arrives
  with #2532, where a press is an effect of its own and no longer the layer.

### D5. Selected and disabled are conditions, laid over when the part is built

#2568's D4 stands, and holds for an app's own control as it does for the catalog's: what a control IS (selected,
checked, in error, disabled) is stated by whoever builds it, which already knows it, and a look for it is a
`PartStyle` laid over (`Selected`, holding its own `Hover` and `Pressed`: Fluent's `':enabled:checked'` block) or
`PartStyle.Disabled`. No realizer applies a condition, for three reasons: a condition holds states of its own, so
a realizer-applied one would be a diff of diffs; the tree states it, where a hover is observed by the host
(`Simulated`'s own doc draws this line); and a rebuilt look glides under the box's transition as a state does.
What a control does not build (the developer's `child`, a builder's row) takes the ink, the type and the icon size
the part hands down (`BoxStyle.Foreground`, `ContentStyle`), which is Flutter's and Compose's answer too.

### D6. A slot states more than one part: `ButtonTheme.Icon`

`VariantStyles?`, the look of what leads the label (the leading node and the spinner) in each variant: its ink,
its icon size, and what the button's hover, focus, press and disabled condition change of it. `Button` draws the
leading part in a box of that look when the look states anything, and as today when it states nothing, so the
markup under `PhotonTheme` does not move. `ButtonTheme.Default.Icon` is null.

`MaterialTheme` states `Icon` from the token files: the icon's disabled ink is `OnSurface` at 0.38 where the
label's is `OnSurfaceVariant` at 0.38, which one container's `Foreground` cannot say. This is the convention the
family slices follow: **a part with a look of its own is a member of the slot, and the component draws it in a
box of its own.**

### D7. The web

- A `Control` lowers to a host that generates no box, carrying the class `eq-control`, and a disabled one the class
  `eq-control-disabled`, which no family selects and which only stops the control around it.
- A box whose nearest control is a `Control` writes its diffs into three families of their own. Every scope part
  rides in a `:where()`, which weighs nothing, and the box's class is written two, three and four times, so the
  order is hover (0,2,0) under focus (0,3,0) under pressed (0,4,0), as the pressable's families are:
  - hover: `:where(.eq-control:hover) .c.c:not(:where(.eq-control:not(:hover) .c))`, under `@media (hover: hover)`
  - focus: `:where(S) .c.c.c:not(:where(S .eq-control .c))`, with
    `S = .eq-control:has(:focus-visible):not(:has(:is(.eq-control, .eq-control-disabled) :focus-visible))`
  - pressed: the same with `S = .eq-control:active:not(:has(:is(.eq-control, .eq-control-disabled):active))` and
    the class four times
- A box whose nearest control is a `Pressable` writes what it writes today, byte for byte: the realizer knows the
  nearest control's kind where it lowers the box.
- Measured in Chrome 159, with a class standing in for `:focus-visible` (a headless page never has the focus):
  with the mark on the field's own entry the field's label takes the rule and a label inside a nested `Control`
  does not; on a plain button inside the field, the same; on the stop of the nested `Control`, the field's label
  does not and the nested one does. `:has()` is not nested in another, which CSS forbids.
- No JavaScript, and first paint equals hydration: a class and rules, state or no state. `TextInput`'s rebuild on
  focus goes when #815 adopts it.
- **Cost.** Nothing for a page with no `Control`. A box inside one pays a longer selector per declaration of its
  focus and press (about 150 bytes each before compression, once per page per distinct declaration), and the
  host one element.

### D8. Photon

`ControlStates` (#2569) gains the node: a `Control` is hovered while its position is in the host's hover chain,
focused while the focused stop is inside it and inside no `Control` nested in it, pressed while the pointer that
is held went down inside it and inside no `Control` nested in it. Each `Control` registers a hover region, under
what it holds, and as a press goes down the host keeps the position of the innermost one covering the point, which
a press on a part that is no pressable needs; one position is enough, since no other control is pressed. The focus
is read by walking down from the control's position to the focused stop or the entry under edit, past no nested
`Control`. A state change draws the frame again, as today, and nothing is added per frame.

### D9. An email

An email draws no state and lowers a `Control` to its child.

### D10. What each language states with it

| | Material 3 (Compose's tokens, 41.1.19) | Fluent 2 (`webLightTheme`) | Apple |
|---|---|---|---|
| A button's icon apart from its label | a colour per state for each (`HoveredIconColor`, `PressedIconColor`), and disabled `OnSurface` at 0.38 beside the label's `OnSurfaceVariant` at 0.38 | subtle: label `#424242`, `#242424` hovered and pressed; icon `#0f6cbd` hovered (brand 80), `#115ea3` pressed (brand 70); fill none, `#f5f5f5`, `#e0e0e0` | a style is handed `isPressed`; no value published |
| A field's parts under its hover and focus | a label, an indicator, two icons and a supporting text, each with a hover and a focus colour; the field's own focus only | the wrapper's bottom stroke `#616161`, `#575757` hovered, and a 2 wide `#0f6cbd` underline while the focus is within | not published |
| A handle under its switch's press | the handle's size and colour (`UnselectedPressedHandleColor`) | the indicator's colours | not published |

Fluent's source comments beside two of these tokens state other values (`#0078d4`, `#106ebe`); the values above
are `brandWeb`'s own entries, which the theme is built from.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| `Control` | a boxless host with a class | `ControlStates` | its child | `IVisualNodeVisitor.Visit(Control)`: a realizer that does not realize it does not compile; the node coverage suites enumerate it |
| A part under its control's state | the three families | the same scope the emit and the layout read | none | a test per target: a control whose icon and label take different colours on hover, which fails when the state is read from the part's own box |
| A control nested in another | the selectors of D7 | the same rule | none | the scenarios of the spec delta, driven on both |
| A disabled control | no rule written | no state applied | none | one test per target, real and pictured |
| `ButtonTheme.Icon` | none of its own: a box | the same | the same | the census: a look of the icon moved by the slot; the variant matrix's pins unmoved under `PhotonTheme` |

**What a target itself cannot do.** Nothing here.

## The surface that moves

- `eQuantic.UI.Primitives`: `Control` (`NodeKind` "control"), `IVisualNodeVisitor<…>.Visit(Control, …)`,
  `ButtonTheme.Icon`. `eQuantic.UI.Components`: the `Control` factory. `eQuantic.UI.Material`: its buttons' icon.
  `eQuantic.UI.Primitives` also gains `PartStyle.StatesNothing`. `eQuantic.UI.Native.Framework` (experimental):
  `ControlStates`' members for the node and for a held pointer, `HeldControlAt` among them.
  `eQuantic.UI.Native.Components` (experimental): `PhotonRealizer.Realize` gains `heldControlAt`, so the shape
  without it is removed, the one public signature that goes.
  The runtime: the node's twin, its lowering, the three families in `shared/style-atomizer.ts`.
- The developer surface outside C#: nothing.
- What an app meets: a box inside a DISABLED `Pressable` no longer applies its own `Hover`. A realizer of an
  app's own (`IVisualNodeVisitor`) gains one member to implement.

## The branches in flight

#2528, #2482 and #712 reshape members of `PartStyle` and `PartDiff` (a fill as a brush, a shadow list, a border as
one value). `ButtonTheme.Icon` is a `VariantStyles` of those looks and follows each with no edit of its own, and
no member here is one they touch. #2569 lands first and moves the control's states into the one type this slice
extends.

## Gaps this found, each for another slice

| The gap | Evidence | Where it closes |
|---|---|---|
| `TextInput` draws its focus by a rebuild, and no hover | `TextInput.cs`, `_focused` | #815, which wraps the field in `Control` and states each part's look; its focus border needs a border that takes no room, which is #712 |
| Material's layer is the most recent of hover, focus and drag | `Ripple.kt` | none planned: listed with its evidence; #1045 measures it against Compose |
| A press drawn over the hover's layer | `Ripple.kt`, Material Web's two layers | #2532 |
| `Dragged`, for a control | #2450's M8 | #2481: a `Control` is dragged while a drag it holds is live, by this design's rule |
| Fluent swaps a regular icon for a filled one on hover | `iconFilledClassName` | no new primitive: two icons stacked, an `Opacity` diff each; #2454 writes it |

## Measured, and not

Measured: the selector structure of D7, in Chrome 159.0.8154.113, headless, on 2026-12-22. Read in the tree: the
start. Read in source: everything under "Prior art" and D10.

Measured, in Chrome 159.0.8154.113 driven through its DevTools protocol (a real pointer and a real focus),
2026-12-22: the three families of D7 on a host that generates no box (`display: contents`), a field of a label,
an entry, a plain button and a nested `Control`. Each cell says which look the parts of the field and of the
nested control took.

| What the person does | The field's own parts | The nested control's part |
|---|---|---|
| The pointer over the label, the entry or the plain button | hovered | none |
| The pointer in the gap between two parts, the element around them taking the pointer | hovered | none |
| The pointer over the nested control | hovered | hovered |
| A press held on the label or on the plain button | hovered and pressed, pressed wins | none |
| A press held on the entry | hovered, focused and pressed, pressed wins | none |
| A press held on the nested control | hovered | hovered and pressed, pressed wins |
| Tab to the entry or to the plain button | focused | none |
| Tab to the nested control | none | focused |
| The entry clicked, the pointer gone | focused | none |
| The plain button clicked, the pointer gone | none | none |
| Anything outside | none | none |

In an app's tree the gap is not the field's: a `Column` that paints nothing takes no pointer on the web
(`pointer-events: none`), so what is behind the field has it. `control-states.spec.ts` drives it in a browser, and
Photon reads the hover, as it reads the press, from what the pointer lands on.

Not measured: the same in a second engine (the e2e suite's, in CI), and a touch. Nothing on Photon, and no build
was run.

Measured by the build (2026-12-24). The sample's `/control-states` asks the hover, the focus, the nested control's
focus and a locked field of a real browser in Chrome and Firefox (`control-states.spec.ts`), the press of a part
and a touch excepted. A box inside a disabled pressable no longer applying its own hover moved one pin, the
component parity fixture's `control-states-disabled-simulated`, which lost its hover class, and
two tests of the web realizer that asserted the old rule, in `AHoverInsideAControlRealizerTests` and
`SimulatedStateTests`. A field's hover and
focus on that page are three rules, 738 bytes of the sheet, 89 after gzip.

Measured on a Linux runner (2026-12-25): the scenarios of `control-states.spec.ts` pass in Chromium and Firefox.
Firefox as Playwright ships it there answers `(hover: hover)` false while `:hover` matches the control, so no rule of
D7's hover family applies in it, nor any box's hover under a `Pressable`; the tests' Firefox is given a desktop's
pointer. Not measured: Safari. Nobody drove `/control-states` in the macOS shell.

## Settled

1. **The name is `Control`.** `ControlScope` says more and reads worse where it is written.
2. **A control stops by composition**: a nested `Control` starts over. It lets one nested control be a part and
   another not, which a parameter of the outer one cannot.
3. **The estimate is 8.**
4. **The two slices land in one pull request**, #2569's commits first: they edit the same realizers, and the
   second extends the type the first creates.

## Sources, each read on 2026-12-22

- Fluent UI React v9, under <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/>:
  `react-components/react-button/library/src/components/Button/useButtonStyles.styles.ts`,
  `react-components/react-input/library/src/components/Input/useInputStyles.styles.ts`,
  `react-components/react-switch/library/src/components/Switch/useSwitchStyles.styles.ts`,
  `tokens/src/alias/lightColor.ts`, `tokens/src/global/brandColors.ts`, `tokens/src/global/colors.ts`
- Compose, `Ripple.kt`:
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material/material-ripple/src/commonMain/kotlin/androidx/compose/material/ripple/Ripple.kt>;
  Compose Material 3's `tokens/SwitchTokens.kt`, `tokens/StateLayerTokens.kt`, `tokens/FilledButtonTokens.kt` and
  `tokens/FilledTextFieldTokens.kt` (41.1.19), under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>
- Compose, handling interactions: <https://developer.android.com/develop/ui/compose/touch-input/user-interactions/handling-interactions>
- Flutter, `button_style.dart`, `button_style_button.dart` and `input_decorator.dart`, under
  <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/>
- Material Web, the text field and the switch's handle:
  <https://raw.githubusercontent.com/material-components/material-web/main/textfield/internal/text-field.ts>,
  <https://raw.githubusercontent.com/material-components/material-web/main/switch/internal/_handle.scss>,
  <https://raw.githubusercontent.com/material-components/material-web/main/ripple/internal/_ripple.scss>
- SwiftUI, from each page's data: <https://developer.apple.com/tutorials/data/documentation/swiftui/buttonstyleconfiguration.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/environmentvalues/isenabled.json>
- .NET MAUI, visual states: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/visual-states?view=net-maui-10.0>
- MDN, `:has()` and `:focus-visible`: <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Selectors/:has>,
  <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Selectors/:focus-visible>
- Tailwind CSS, states: <https://tailwindcss.com/docs/hover-focus-and-other-states>

Not reached: <https://m3.material.io/foundations/interaction/states/state-layers> (a title and no content) and
<https://www.fluentui-blazor.net/DesignTokens> (no content).
