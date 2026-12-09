## Why

Closes #1613, the content half of #1550 (dialogs, menus and notices take the developer's own content and a style of
their own), a family slice of #1545, whose design is #1580's
(`openspec/changes/archive/2026-11-16-the-catalog-takes-the-developers-content-and-style`, decisions 1 to 4 and 7).
The family's style and builder half is #1612 (pull request #2071), which gives every component here its trailing
`style:` and is on `main` when this change is written. This half needs #1577, which made a string a node and hands
content the look its component resolved, and #1916's `LabelPart`, which names the nearest dialog. It imitates
#1607's slice for buttons and selection controls
(`openspec/changes/archive/2026-12-02-buttons-selection-and-progress-take-the-developers-content`).

A developer who wants a dialog whose title carries an icon, a toast whose message holds a bold amount, an empty state
with a picture of their own, a consent card whose text links to the terms, or a tooltip with its keyboard shortcut set
apart cannot say so today. These components take what they show as a `string`, drawn the one way the
component draws text.

## What Changes

- **Content is a node.** Where the family draws what the developer hands it, the parameter is a `VisualNode`, named
  as #1580's decision 1 names it (`content` for a body, `child` for a single content, never `label`). A `string`
  still converts to a node, so a call that passed a string positionally reads as it did, and one that named the
  parameter writes its new name:
  - `Dialog(title, content, actions)`: `body:` becomes `content:` (Flutter's `AlertDialog.content`);
  - `DialogAction(Child, OnPressed, Variant)`: `Label` becomes `Child`, the action button's content;
  - `Toast(content, status, action, onAction)`: `message:` becomes `content:` (Flutter's `SnackBar.content`) and
    `actionLabel:` becomes `action:`, the action's content;
  - `Banner(status, title, content)`: `body:` becomes `content:` (Flutter's `MaterialBanner.content`);
  - `EmptyState(icon, title, body)`: `icon:` keeps its name and takes any node, not only an `Icon`;
  - `Tooltip(child, message)`: `text:` becomes `message:` (Flutter's `Tooltip.message`, whose `richMessage` twin
    is not needed, since a string converts);
  - `Avatar(child, size, name)`: `initials:` becomes `child:` (Flutter's `CircleAvatar.child`), and is optional;
  - `CookieConsent(policyHref, title, content, accept, reject, policy)`: the five texts move from `init` members into
    the constructor (#1580's decision 7), as nodes. Left null, each is still the SDK's localized default.
- **The content takes the component's look.** Each component states the look it drew its text in on a box around the
  content (#1577's `BoxStyle.Content` and `Foreground`): a dialog's title in `Title`, its content in `BodyM` on six
  lines in the secondary colour, a toast's content in `BodyM` on two lines and its action in `Label`, both inverse,
  a banner's title and content in its own type style in the status colour, an empty state's icon at the well's size
  and colour, a tooltip's message in `Caption` on one line, an avatar's child in its initials' style. A `string` or
  a bare `Text` is drawn exactly as before, and a node that names its own look keeps it.
- **The names come from the content.** A dialog's title names the dialog through #1916's naming part, so a title
  that is a component of the developer's own still names it. The part names only the dialog (a new
  `LabelPart.NamesContainer`, Flutter's `Semantics(namesRoute: true)`), so a field in the content, labelled or not,
  one or two, never takes the title, and the dialog is named in every case, as it is today. The title is a part only
  where the dialog is a layer: a dialog drawn
  in the flow (`InFlow`) has no layer to name, and its title is text where it stands. A dialog's action and a
  toast's action are named by their words, as both targets already name a control with no label of its own.
- **A tooltip's description follows its words.** The web names a tooltip's panel by a hash of its text, read from
  the node before the panel was lowered, which sees nothing inside a component: two tooltips whose messages are
  components would share one id, and each anchor would be described by the first. The id now hashes the words of
  the LOWERED panel, in the server's lowering and its TypeScript twin, so a panel of plain text keeps the id it has
  today.
- **Text stays text where it is text by nature.** The entries kept with a reason stay in the family's baseline:
  `Avatar.ImageSource` and `CookieConsent.PolicyHref` (addresses), `Avatar.Name` (the tint's seed and the photo's
  name), `BottomSheet.Label` (an accessible name), and `MenuItem.Label` and `MenuItem.Icon` (an item's name and
  the glyph its builder replaces).

What a developer writes:

```csharp
Dialog(Row(gap: Space.S2, children: [Icon(Icons.Warning), "Delete card?"]),
    Row(children: ["Its ", Text("automatic payments", TypeRole.Label), " will stop."]),
    [new DialogAction("Keep", Close, Variant.Ghost), new DialogAction("Delete", Delete, Variant.Destructive)])

Toast(Row(children: ["Sent ", Text("€120.00", TypeRole.Label)]), action: "Undo", onAction: Undo)

EmptyState(Image("/empty-inbox.svg", 48, 48), "Inbox zero", "Nothing waits for you.")

CookieConsent("/privacy", content: Row(children: ["We use cookies. ", Link("/terms", "Terms")]))

Tooltip(IconButton(Icon(Icons.Search), "Search"), Row(gap: Space.S1, children: ["Search", Text("⌘K", TypeRole.Label)]))
```

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `catalog-customization`: dialogs, notices, the empty state, the tooltip, the avatar and the consent card take
  their content as nodes, a dialog is named by its title's part, and a tooltip's description follows the words of
  its lowered panel.

## Impact

- **Components** (`eQuantic.UI.Components`): `Dialog`, `DialogAction`, `Toast`, `Banner`, `EmptyState`, `Tooltip`,
  `Avatar`, `CookieConsent` and their factories in `UI.cs`. The public surface moves: each widened constructor and
  renamed member declares its new signature and retires its old one in
  `PublicAPI.Unshipped.feat-dialogs-and-notices-take-the-developers-content.txt`, as a preview allows.
- **Vocabulary** (`eQuantic.UI.Primitives`): `LabelPart` gains `NamesContainer` (`init`, default `false`), the
  state #1916's rule already gives a part internally, made public. Primitives' public surface moves by that member.
- **Web realizer** (`eQuantic.UI.Web`) and its **TypeScript twin** (`src/eQuantic.UI.Runtime/src/shared/`):
  `NamingParts.Part` and `partLowered` take the flag, read where a `LabelPart` is lowered (`WebLoweringVisitor.cs`,
  `lowering.ts`, with `vocabulary.ts` and `nodes.ts` carrying the member); and the tooltip's id hashes the lowered
  panel's words (`WebLoweringVisitor.Containers.cs`, `lowering.ts`). No part of this family stands inside a
  `MergeSemantics`, so `MergedReading` and `mergeReading` are untouched.
- **Photon** (`eQuantic.UI.Native.Components`): `NamedByParts.Part` takes the same flag from its `Settle`. A modal,
  open layer is already named by its parts, and `TextWithin` names a control by its words.
- **Runtime**: the components' transpiled twins, regenerated. The hand-written TypeScript is the naming funnel's
  flag and the tooltip id.
- **eqc, the SDKs, the templates' code**: untouched. The templates' calls pass strings positionally and compile.
- **Every call site in the tree**: the samples (`WalletMobile`, `DefaultUIDashboard`, `PhotonDesktop`), the tests,
  and the wiki snippets in five languages that named a renamed parameter or read a renamed member.
- **The guard**: the family's seventeen content entries leave `dialogs-menus-and-notices.baseline.txt`; the six kept
  entries stay.
- **Developer surface** (`developer-surface.baseline.txt`): does not move; no MSBuild property, configuration
  section or template parameter changes.
- **Docs**: `docs/FLUTTER-PARITY.md`'s `LabelPart` row (`NamesContainer` is `namesRoute`), the wiki's Components
  and Analytics pages in the five languages, the Upgrading page in the two it is
  written in, and a ledger entry.

A break, in preview, for 0.2.0-preview.77. One migration line per renamed parameter or member:
- `Dialog(body:)` becomes `content:`, and a reader of `Dialog.Body` reads `Content`;
- `new DialogAction(Label: …)` becomes `Child:`, and a reader of `DialogAction.Label` reads `Child`;
- `Toast(message:)` becomes `content:` and `Toast(actionLabel:)` becomes `action:`; `Toast.Message` and
  `Toast.ActionLabel` become `Content` and `Action`;
- `Banner(body:)` becomes `content:`, and `Banner.Body` becomes `Content`;
- `EmptyState.Icon` is a `VisualNode`: a reader of `.Icon.Glyph` keeps the glyph it passed, and an `Icon` given a
  size or a colour of its own now keeps them;
- `Tooltip(text:)` becomes `message:`, and `Tooltip.Text` becomes `Message`;
- `Avatar(initials:)` becomes `child:`, and `Avatar.Initials` becomes `Child`; the avatar draws its child whole
  rather than its first two characters, so pass the initials to draw; `Avatar("")` becomes `Avatar()`; an avatar
  keeps its tint when it has a `name` or a string child, and one whose child is any other node takes the palette's
  first tint unless it is given a `name`, which is what an app passes to keep distinct tints;
- `new CookieConsent(href) { Title = …, Body = …, AcceptLabel = …, RejectLabel = …, PolicyLabel = … }` becomes
  `CookieConsent(href, title: …, content: …, accept: …, reject: …, policy: …)`.

A call that passed strings positionally compiles unchanged.

## Principles

- **1, never a platform artifact**: a consent card with a link in its text is C#, not markup around the card.
- **4, written once**: the components are shared, so both targets take the content at once; the one realizer change
  is written in C# with its TypeScript twin in the same step.
- **6, Flutter**: `AlertDialog.title`, `content` and its actions, `SnackBar.content`, `MaterialBanner.content`,
  `Tooltip.message`, `CircleAvatar.child`, and `Semantics(namesRoute: true)` around a dialog's title
  (`docs/FLUTTER-PARITY.md`, the `LabelPart` row), with the names #1580's decision 1 gives them.
- **The vocabulary speaks no target's language**: `NamesContainer` is a word every platform with a reader needs, the
  one Flutter spells `namesRoute` and AppKit expresses by a container's title element; it says nothing of ARIA.
- **Structural over patch, and .NET's mechanism over a home-grown one**: the dialog's name comes from the funnel's
  existing container-only state, not from a string extracted at build or a fence node added to every dialog.
- **13, break freely in preview**: the renamed parameters and members replace the old ones, with no alias kept.
- **Bent, on purpose**: a dialog's actions stay records rather than becoming Flutter's list of widgets (design,
  decision 2), because the dialog reads which action is safe and which destroys, and a list of nodes would make it
  read the developer's tree to know.
