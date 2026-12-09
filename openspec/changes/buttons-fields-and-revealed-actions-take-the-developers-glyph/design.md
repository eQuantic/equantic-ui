## Context

#1580 decided how every family of the catalog takes the developer's content, and #2001 taught its guard to see a
member that takes only a glyph where content belongs. Seven such members are owed by no family slice still open, and
they live in three families: the button's (`Button.Leading`, `IconButton.Glyph` and `SelectedGlyph`), the field's
(`TextInput(leading)`, `FormInput.Leading`, `CultureSwitcher.Icon`) and the list's (`SwipeableRow.ActionIcon`). The
mechanism they need is on main: #1577's content look lets a box state `ContentStyle.IconSize` and `Foreground`, and an
`Icon` that names neither is drawn at that size in that colour, on both targets.

## How Flutter solves it

Every one of these takes a node of the developer's own in Flutter. `ElevatedButton.icon` takes an `icon` and a `label`,
`IconButton` takes `icon` and `selectedIcon`, `InputDecoration` takes `prefixIcon` and `suffixIcon`, `PopupMenuButton`
takes `icon`, and `flutter_slidable`'s `SlidableAction` takes `icon` beside its `label`. Each draws that node under an
`IconTheme` built from its own style, so a bare `Icon(Icons.add)` takes the control's size and colour, and an `Icon`
that names its own keeps them. Flutter never converts an `IconData` to a node: the caller writes `Icon(...)`. This
change takes the same
three things: a node, the look stated around it (#1577 is our `IconTheme`), and an explicit `Icon(...)` at the call
site.

## Decisions

### 1. Each member takes a `VisualNode`, named for the slot

- `Button.Leading`, `TextInput`'s and `FormInput`'s `leading` and `Leading`, and `CultureSwitcher.Icon` keep their
  names. `leading` names a slot in this vocabulary (`ListItem.leading`, `TextInput.trailing`), and `Icon` names
  `PopupMenuButton`'s, so neither names a kind of content.
- `IconButton`'s `glyph` and `Glyph` become `icon` and `Icon`, and `SelectedGlyph` becomes `SelectedIcon`. A member
  named for a glyph that holds any node misnames it, and Flutter's `IconButton` names them `icon` and `selectedIcon`.
  `CultureSwitcher` already carries a member named `Icon` of another type than `Icon`, so the name is proven in the
  tree and in its twin.
- `SwipeableRow`'s `actionIcon` and `ActionIcon` keep their names, beside `actionTitle`.

Each is nullable where it was, so `IconButton.Icon` and `SwipeableRow.ActionIcon` stay required.

### 1b. Each is a constructor parameter, with no setter

#2122 settles how a component takes a knob: an optional parameter of its constructor, mirrored by its factory, read
back through a property with no `init`, and no factory tail. A member this change retypes takes that shape now, or
#2142 and #2143 would move it a second time. So `Button`'s `leading`, `CultureSwitcher`'s `icon` and `IconButton`'s
`selectedIcon` join the end of their constructors, which keeps every positional call as it is, and lose their
`init`. `TextInput`'s `leading` keeps its private setter: the field adopts its parent's next configuration through it,
as it does every member it holds. Only the glyph members move here. The components' other knobs move with #2142 and
#2143.

### 2. The look is stated on the box around the node

Each component states, on a box around the node, the icon size and the colour it gave its glyph, and passes the node
through untouched:
- `Button`: its container already states `Content.IconSize` (the size table's step) and `Foreground` (the label's
  colour, at the disabled opacity when inert) for its child (#1607). The leading node joins the same row, so it needs
  no box of its own. The loading spinner keeps taking the slot.
- `IconButton`: a box states the step by size and the tint by kind and selection (at the disabled opacity when
  disabled), around the icon or the selected icon. Today it re-creates an `Icon` from the node's glyph and drops the
  node's own size, colour and label. It stops doing that.
- `TextInput` (and `FormInput`, which hands its `Leading` on): a box states the slot's `IconSize` (`Dense` by default)
  and the muted text colour, as the glyph took them (spec B9).
- `SwipeableRow`: a box states the slot's `SwipeIconSize` (`Dense` by default) and the action's on-colour, as the box
  around its title already states the colour.
- `CultureSwitcher`: hands its `Icon` to its `Button.Leading`, which states the look.

`Icon(Icons.X)` with no size or colour is then drawn as the glyph was, and the pins with a glyph are the proof: the
geometry and the semantics do not move, and the markup moves only by the wrapper box where one is new.

### 3. Naming does not move

An `IconButton` is named by its required `label`, a field by its title, a button and a revealed action by their words.
An `Icon` with no `label` is decorative on both targets, so a leading node adds nothing to what a reader hears. A node
that carries words of its own (a `Text` beside a flag) adds them, as any content of the control does.

### 4. A glyph does not convert to a node

Rejected: an implicit conversion from `IconGlyph`, or from `Icons`, to `VisualNode`, so that `Leading = Icons.Plus`
kept compiling. Every parameter that takes a node would then take a bare glyph, a child list included. The conversion
would need a static on the runtime's `VisualNode` twin. And from `Icons` it cannot be declared at all without a second
operator, since C# chains no user-defined conversions and an enum declares none. Flutter asks for `Icon(...)`, and so
does the one-line migration. A string converts to a node because text is the content most handed. A glyph is
handed in a handful of slots, each named for it.

Rejected: keeping a glyph-typed overload beside the node. A component's twin is JavaScript and has one constructor (the
reason `IconButton` documents for having one), and the preview rule removes the old shape.

## Risks / Trade-offs

- **A node larger than the glyph** widens the slot: a leading `Row` in a field or a badge on an icon button lays out
  as the developer drew it, inside the control's height. An icon button stays square at its size, and its content is
  centred in it.
- **Every call site that handed a glyph moves at once**, in the samples, the templates, the tests, the runtime's specs
  and the wiki's five languages, in this pull request: a preview break with one migration line per member.
