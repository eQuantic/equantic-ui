## Context

#1580 decided how every family of the catalog takes the developer's content, builders and style, and left the
families to slices. #1612 (#2071) gives this family its style and the menus their item builder, and adds a trailing
`style:` to every constructor this slice changes; this design assumes it is on `main`. This slice is the content:
a dialog, its actions, a toast, a banner, an empty state, a tooltip, an avatar and the consent card still take what
they show as a `string` (or, for the empty state, an `Icon` whose glyph alone travels).

The mechanisms it needs are on `main`: #1577's content look (`BoxStyle.Content`, `Foreground`, a string as a node,
whose implicit conversion is `[return: NotNullIfNotNull]`), and #1916's `LabelPart`, which names the nearest
nameable, a modal, open `Overlay` among them, on the web (`NamingParts`, `naming-parts.ts`) and on Photon
(`NamedByParts`). The precedent is #1607's slice (#2076), whose decisions this one repeats for the family; #1609
(#2063) and #2089 are the same pattern in inputs and lists.

## How Flutter solves it

All three trees are involved, and the question is about the WIDGET tree (what the developer hands) and the SEMANTICS
tree (what a reader hears); the render tree is untouched.

- `AlertDialog` takes `title`, `content` and `actions` widgets. It draws the title under a `DefaultTextStyle` of the
  theme's `titleLarge`, the content under `bodyMedium`, and wraps the title in `Semantics(namesRoute: true)` on the
  platforms whose readers name a route by it: the title's words name the dialog, whatever widget holds them.
  `actions` is a `List<Widget>`, conventionally `TextButton`s, laid in an `OverflowBar`.
- `SnackBar` takes `content` (a widget, under the snackbar's `contentTextStyle`) and `action`, a `SnackBarAction`
  whose `label` is a `String`. `MaterialBanner` takes `content` and `actions` widgets.
- `Tooltip` takes `message` (a `String`) or `richMessage` (an `InlineSpan`), never both; the message is the
  semantics `tooltip` of the child's node, which a reader announces after the child's label.
- `CircleAvatar` takes `child` (conventionally a `Text` of initials, drawn under the theme's `titleMedium` in the
  foreground colour), `backgroundImage`, and colours; it neither clips the text to two letters nor derives a colour.

This slice takes the widgets, the look (#1577 is our `DefaultTextStyle` and `IconTheme`) and the title's part
(`docs/FLUTTER-PARITY.md`, the row `Semantics(namesRoute: true)` → `LabelPart`, SAME since #1916). It differs in
three places, each said below: the names #1580's decision 1 gives the slots, one parameter per slot (a string
converts, so `richMessage` and `SnackBarAction.label` need no twin), and a dialog's actions, which stay records
(decision 2).

## Decisions

### 1. The names follow #1580's decision 1

`Label` is the accessible name in this vocabulary, so content never takes it, and a body is `content`:

| Component | Today | Becomes | Member |
|---|---|---|---|
| `Dialog` | `string title, string body` | `VisualNode title, VisualNode content` | `Title`, `Content` |
| `DialogAction` | `string Label` | `VisualNode Child` | `Child` |
| `Toast` | `string message, string? actionLabel` | `VisualNode content, VisualNode? action` | `Content`, `Action` |
| `Banner` | `string title, string? body` | `VisualNode title, VisualNode? content` | `Title`, `Content` |
| `EmptyState` | `Icon icon, string title, string? body` | `VisualNode icon, VisualNode title, VisualNode? body` | `Icon`, `Title`, `Body` |
| `Tooltip` | `string text` | `VisualNode message` | `Message` |
| `Avatar` | `string initials` | `VisualNode? child = null` | `Child` |
| `CookieConsent` | `init` `string?` `Title`, `Body`, `AcceptLabel`, `RejectLabel`, `PolicyLabel` | constructor `VisualNode?` `title`, `content`, `accept`, `reject`, `policy` | the same names |

Each constructor keeps its order with `style` last (#2071). The empty state's `body` keeps its name: an empty
state is not a dialog or a banner, and its body is the line under its title, the name the component and its spec
(B17) use; renaming it would cost a migration line for no new meaning. Its `icon` keeps its name too: decision 1
lists `icon` among Flutter's slot names, and Flutter calls a widget slot `icon` whatever widget fills it.

Rejected: `illustration` for the empty state's slot. Truer to a picture, but a rename every named call pays, against
a word decision 1 already gives. Rejected: `AcceptLabel` kept with a node type. `Label` would then mean content in
one place and an accessible name everywhere else.

CookieConsent's five texts move into the constructor (#1580's decision 7: a factory mirrors its constructor, and an
`init` member is out of the declarative surface's reach). `policyHref` stays first, so `CookieConsent("/privacy")`
compiles unchanged, and the members stay readable, since `AdoptConfig` reads the fresh instance's.

### 2. A dialog's actions stay records, whose content is a node

`DialogAction` becomes `record DialogAction(VisualNode Child, Action? OnPressed = null, Variant Variant =
Variant.Primary)`. The dialog builds each as today, `new Button(action.Child, action.Variant, SizeVariant.Medium,
action.OnPressed)`, and since #1607 a button is named by its content and draws a string child in its label's look.

Measured (a C# console in the scratchpad, .NET 10, the conversion declared as `VisualNode`'s is, with
`[return: NotNullIfNotNull(nameof(text))]`): `new DialogAction("Cancel")` compiles with zero warnings under
`Nullable` enabled and its `Child` is the `Text` of "Cancel".

Rejected, Flutter's own shape: `actions` as `VisualNode[]` of the developer's buttons. The dialog reads two things
from its actions: which is SAFE (the `Ghost`, which takes the initial focus so an Enter pressed on reflex cancels),
and whether one DESTROYS (which makes the layer an alert). A list of nodes would make it type-test the developer's
tree (`action is Button { Variant: Ghost }`) and miss a button inside a component, the reading #1607 rejected, and it
could not set `InitialFocus` on a button it did not build. It would also drop the one-to-two rule's meaning, since a
node may hold three buttons. The record keeps all three and takes the content as a node, which is what the
baseline's entry asks for.

### 3. Each component states its look on the box around the content

Where a component drew `new Text(s, role, colour, maxLines) { StyleOverride = … }`, it wraps the developer's node in a
box whose style states the same look, so a `string` or a bare `Text` is drawn exactly as before and the pins with a
plain string do not move:

| Where | `Content` | `Foreground` |
|---|---|---|
| dialog title | `Role = Title` | none (as today) |
| dialog content | `Role = BodyM, MaxLines = 6` | `TextSecondary` |
| toast content | `Role = BodyM, MaxLines = 2` | the slot's `ToastText`, or `TextInverse` |
| toast action | `Role = Label` | the same |
| banner title | `Role = Caption, Type = (size, line height, title weight, 0, 1.3), MaxLines = 2` | `tint.OnSubtle` |
| banner content | the same with the body weight, `MaxLines = 4` | `tint.OnSubtle` |
| empty state icon | `IconSize = WellIconSize ?? Lg` | `WellIconColor ?? TextMuted` |
| empty state title | `Role = Title, Type = (20, 26, SemiBold, 0, 1.3), MaxLines = 2` (the slot's values first) | `EmptyTitleColor ?? TextPrimary` |
| empty state body | `Role = BodyM, MaxLines = 2` | `EmptyBodyColor ?? TextSecondary` |
| tooltip message | `Role = Caption, MaxLines = 1` | `TooltipText ?? TextInverse` |
| avatar child | `Role = Caption, Type = (label size, label size, weight, 0, 1.3), MaxLines = 1` | `tint.OnSubtle` |
| consent title / content | `Label`, 2 lines / `BodyM`, 6 lines | `TextPrimary` / `TextSecondary` |
| consent policy | `Role = LabelSmall, MaxLines = 1`, inside the `Link` | the primary variant's base |

The consent card's accept and reject are buttons, which state their own look since #1607. The empty state's icon is
the developer's node centred in the well: an `Icon(Icons.Search)` that names no size or colour is drawn at the well's,
as today, and one that names its own keeps them (today the component re-created the `Icon` from its glyph and dropped
both, which `FactorySemanticSurfaceTests`' `Icon(Icons.Info, IconSize.Sm)` call shows). A picture larger than the well
is the developer's to size, or the well's to grow through #2071's `BadgeTheme.WellSize`.

### 4. A dialog is named by its title's part, which names only the dialog

Today the layer says `Label = Title`, so a dialog is named in every case. With a node title there is no string to
hand it, and a helper that reads the words out of the node at the component's build misses a component handed as the
title (#1607 and #1609 rejected it for that reason). The title is wrapped in a `LabelPart` that NAMES ONLY THE
NAMEABLE CONTAINER around it (`new LabelPart(title) { NamesContainer = true }`), and the `Overlay` states no
`Label`. A modal, open overlay is one of #1916's nameable containers on both targets, so the web lists the title's id
in the dialog's `aria-labelledby` and Photon names the layer's stop by the text under the part (`NamedByParts`, read
by `SemanticsVisitor.AnnounceOverlay`). This is Flutter's `Semantics(namesRoute: true)` around the title: the flag
names the route, never the nearest control.

**Why the flag.** #1916's rule, read in `NamingParts.Other` (C#), its twin `naming-parts.ts` and Photon's
`NamedByParts.Other`: a part reaches the first ancestor that holds one nameable control that no part reached and that
names nothing itself. The title and the content sit in one column, so with a plain part:
- one unlabelled field in the content takes the title as its name, and the dialog goes unnamed;
- two unlabelled fields make the realizer THROW the refusal ("A LabelPart reaches a column holding 2 controls…");
- a labelled field, or two, leaves the title to the dialog, because a control that names itself is no candidate.

Today none of this can happen, because the content is a string. The rule already holds the state the dialog needs: a
part that passed a node holding a control is marked to "name only a container from then on" (`Pending.ContainerOnly`
in C#, `containerOnly` in TypeScript and in `NamedByParts`), and such a part passes every candidate and is never
refused. `LabelPart.NamesContainer` lets a part be born in that state. With it the dialog is named by its title with
an unlabelled field, a labelled one, two fields of either kind, and a content that is a component of the app's own
(the web lowers a component in place, Photon lays it out in place, so its fields are candidates like any other), and
each field is named as it would be anywhere else: by its own label, by a part beside it inside the content, or not at
all.

The flag is the vocabulary's own state made public, not a parallel mechanism: one `init` member on `LabelPart`
(default `false`, so every part written today behaves as it does), one argument through the three funnels, read at
the three places a part is lowered. The realizer change, each with its twin:
- `src/eQuantic.UI.Primitives/Nodes/LabelPart.cs`: `public bool NamesContainer { get; init; }`, documented with
  Flutter's `namesRoute`; `PublicAPI.Unshipped` of Primitives;
- the web: `NamingParts.Part(…, containerOnly)` in `src/eQuantic.UI.Web/NamingParts.cs`, called from
  `WebLoweringVisitor.cs` where a `LabelPart` is lowered; its twin `partLowered(…, containerOnly)` in
  `src/eQuantic.UI.Runtime/src/shared/naming-parts.ts`, called from `lowering.ts`, with `namesContainer` on
  `LabelPart` in `vocabulary.ts` and `LabelPartNode` in `nodes.ts`;
- Photon: `NamedByParts.Part(…, containerOnly)` in `src/eQuantic.UI.Native.Components/NamedByParts.cs`, from its
  `Settle`.

It changes no existing container's behaviour: a part without the flag reaches what it reaches today, and a flagged
part behaves exactly as a part the rule has already marked does today: it passes every candidate beside it, is never
refused, and is taken by the first nameable container around it (or by a control it stands inside, which a dialog's
title never does). The funnels' existing cases (`NamingParts*Tests`, `naming-parts.spec.ts`, Photon's naming tests)
run unchanged.

Rejected, the two other shapes:
- *The modal overlay claims a part placed directly in it.* The title is drawn inside the card, under a column, a box,
  a centring column, a stack and a presence, so it is never directly in the layer; and widening the claim to "any
  part in a dialog's layer outside a control" would take a field's own label inside a dialog (`Column(LabelPart(
  "Name"), TextEntry)`) away from its field.
- *The content is a scope the title does not reach into.* The vocabulary's only scopes are a nameable container
  (`Group`, `LiveRegion`), which is a stop of its own (`role="group"` on the web, an announced group on Photon), and a
  layer that is no dialog, which drops every part inside it. Wrapping the content in either adds a stop to every
  dialog or silences its content's own labels. A new transparent scope node would be the parallel vocabulary.

The title is a part only where the dialog is a layer. Drawn in the flow (`context.InFlow`, the Components page's
`InFlow(Dialog(…))`), the dialog returns its card with no overlay, and a part there would reach whatever nameable
stands around the card in the page, a `Group` or a live region, as a second name: the title is then drawn and read
where it stands, as the text it was. This is #1607's rule for the radio group's heading.

The dialog's content is not marked as its description (`DescriptionPart`), though that part's summary names "a
dialog's message". A dialog's content may be a form, and a description reads it whole after the name; today's dialog
says no description, and choosing what an alert dialog describes is an accessibility decision of its own (open
question 1).

### 5. A control is named by its content

A dialog's action is a `Button` (decision 2). The toast's action is a `Pressable` around a padded box: it stops
handing the `Pressable` its words as `Label`, and both targets already name a control that has none, the web's
`<button>` by the text inside it and Photon by every `Text` under it (`TextWithin`). The consent card's buttons are
`Button`s and its policy link a `Link` around its content, named the same way. So an action that is a component of
the developer's own still names its control. The banner's dismiss button and the dialog's scrim keep
`SdkStrings.Dismiss`: their content is a glyph or nothing, and a control whose content carries no text takes a
string for its name (#1580's decision 4).

The banner's and the empty state's titles name nothing: neither names a nameable today (a banner is a live region
whose whole content is announced), and making the title the region's name would change what a reader hears.

### 6. The consent card's defaults stay the SDK's localized strings

Each of the five nodes defaults to null, and the card draws `config.Title ?? SdkStrings.CookieConsentTitle` and its
siblings: the localized string converts to a node, so a card the developer leaves alone reads in the visitor's
culture, as today. Measured in the same console: `VisualNode? accept = null; accept ?? Strings.Accept` is a node
of the default's words with zero nullable warnings, and the developer's node wins when given. That eqc lowers the
`??` with the conversion applied to its right side is NOT measured here: ValueFlow settles the implicit conversion
the bound tree shows, and the consent card's conformance case executes it on both sides (task 2.4). `PolicyHref`
stays a `string`, an address, and the link is still drawn only when it names one.

### 7. An avatar draws its child whole, and its name seeds its tint

`Avatar(VisualNode? child = null, …)`: the child is drawn centred in the circle in the initials' look, and no child
draws the person glyph on the neutral fill, as an empty string does today (`Avatar()` replaces `Avatar("")`).

- **Clipping.** The component can no longer cut a node to its first two characters. Like Flutter's `CircleAvatar`,
  it draws what it is handed, on one line (`MaxLines = 1`) inside the circle's width, so a longer text is cut by
  the line's ellipsis rather than overflowing. The circle does not clip its child (`Clip` stays off), so the markup
  and the paint of today's avatars do not move; a photo goes in `ImageSource`.
- **The tint.** Today the seed is `Name ?? Initials` and the tint is `TintPalette[seed.Length % 5]` (read in
  `Avatar.cs`): the LENGTH of the seed picks one of five tints, so two-letter initials with no name are all `Info`
  today, and only names of different lengths differ. The seed becomes `Name`, then the words of a plain string child
  (`Child is Text text ? text.PlainContent : ""`), so every avatar given a name or a string keeps exactly the tint it
  has today and no pin moves. A child that is any other node (a component, a row, an icon) has no words to read at
  the component's build and takes the palette's first tint, a graceful fallback. Reading the child here is not
  #1607's rejected `TextOf`: the tint is no name a reader hears, it reads only the one node a string converts to
  (never a walk of the tree), and what it misses costs a colour, not a name. Rejected: `Name` alone, which shifts
  every unnamed avatar from today's tint to the first one.
- **The photo's name.** The photo tier labels its `Image` with `Name ?? ""` (today `Name ?? Initials`; `Image`'s
  `label` is a non-nullable `string` whose default `""` is a decorative picture), so a photo with no name is named
  by nothing (risk 4).

### 8. A tooltip's description follows the words of its lowered panel

The message is drawn in the pill in decision 3's look, on both targets: the web's hover reveal and Photon's hover
layer draw whatever node the panel holds.

On the web the anchor's `aria-describedby` points at the panel's id, which hashes the panel's text, read from the
node tree BEFORE the panel is lowered (`TextContentOf` in C#, `visualTextOf` in TypeScript). A component in the panel
answers `""` there, its words not built yet. One tooltip with a component message works by accident; two of them
on one page share `eq-tip-<hash of "">`, and the second anchor is described by the first panel's words, the defect
the existing `RichTextPlainContentTests` case fixed once for runs. So the panel is lowered first, and the id hashes
the words of the lowered panel (its elements' text, in C#; the built element's `textContent`, in TypeScript), which
include a component's. For a panel of plain text, rich runs or a group, the words are the ones hashed today, so the
id and every pin holding one do not move; the two existing cases keep their meaning. SSR and hydration agree because
both hash the same words of the same lowered panel.

Rejected: the panel's id from its lowering PATH, as the menu's is. It is unique by construction, but it moves the id
of every tooltip in every pin, and the C# and TypeScript spellings of a path must then agree, which the menu never
needed (an open menu is never server-rendered). It is the fallback if lowering the panel first cannot keep the
lowering order (risk 3).

Photon reads no tooltip as a description today: nothing under `src/eQuantic.UI.Native.*` reads
`Anchored.DescribesAnchor` (read in the code, not executed), and a hover panel is a deferred slot built only while
it is shown. This slice keeps Photon there; a node message changes nothing a reader hears on Photon (open question 2).

### 9. What stays as it is

- `MenuItem.Label` and `MenuItem.Icon` (an item's name and the glyph its builder replaces, #2071), `BottomSheet.Label`
  (an accessible name), `Avatar.ImageSource` and `CookieConsent.PolicyHref` (addresses), and `Avatar.Name` (the
  tint's seed and the photo's name) stay as text, with their reasons, in the baseline.
- `Banner.PrimaryAction`, `Banner.SecondaryAction`, `EmptyState.Action` and `EmptyState.SecondaryAction` are already
  `Button` nodes, and stay `init` members: this slice changes no member it does not convert.
- `MergedReading` and its twin `mergeReading`: no naming part of this family stands inside a `MergeSemantics`. An
  avatar inside a merged list row is read as the text it holds, as today.

## Risks / Trade-offs

1. **A content's own unnamed field stays unnamed.** The title no longer names an unlabelled field in the content
   (decision 4), so a one-field dialog whose field has no label of its own ("Rename file" around a bare entry) names
   the dialog and leaves the field nameless, where a plain part would have named the field and left the dialog
   nameless. The dialog's name is the one an alert must have; the field takes its own `label` (#1609), which a test
   holds beside the unlabelled case.
2. **A title or an action with no text** (an icon alone) leaves the dialog or the action unnamed, as a button with
   no words is. The developer puts words beside the glyph, or uses `IconButton`, which takes a name.
3. **Lowering the tooltip's panel before its anchor** changes the order the realizer meets the two subtrees in. Ids
   on both sides are derived from paths and text, not from a counter, so the order should not show; the parity
   fixture and the hydration cases are what prove it. If it does show, decision 8's fallback is the path.
4. **A photo with no name** was named by its initials; it is now named by nothing. Every photo avatar in the tree
   names its person, and the web's image with an empty `alt` is decorative, which is honest for a picture whose
   person the developer did not name.
5. **An empty state's `Icon` with a size of its own** now keeps it, where it was silently redrawn at the well's
   size. That is the content rule (a node that names its look keeps it), and a migration line says it.
6. **#2071 edits the same constructors.** This design assumes it is on `main`; whichever lands second merges `main`
   and keeps both, the content nodes first and `style:` last.
7. **Every call site that named a renamed parameter or read a renamed member moves at once**, in the samples, the
   tests and the wiki in five languages, in this pull request: a preview break, with one migration line per name.

## Migration Plan

The proposal's migration lines go into the Upgrading page's "To 0.2.0-preview.77" section (English and pt-BR, the two
languages it is written in) and the release's notes beside the `*REMOVED*` lines this change's
`PublicAPI.Unshipped` file declares. A call that passed strings positionally compiles unchanged.

## Open Questions

1. **Should a dialog's content describe the dialog?** `DescriptionPart`'s summary names "a dialog's message", and the
   ARIA alert dialog pattern describes it by its message. A content that is a form would then be read whole after
   the name. Left as today (no description); a follow-up issue under #1550's parent if it is wanted.
2. **Photon's tooltip description.** Photon announces no tooltip today, string or node, because the hover panel is
   built only while shown. Giving the anchor its description on Photon means building the message for semantics
   while the panel is closed. Outside this slice; it should be an issue of its own.
