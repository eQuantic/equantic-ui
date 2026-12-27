## MODIFIED Requirements

### Requirement: A factory reaches every knob its type takes at construction

Every init-only property a factory's type declares, its own bases included and the knobs every node carries left
out, SHALL be reachable through the factory: as a constructor parameter the factory mirrors, or as an optional tail
parameter named like the property. A screen SHALL never need an object initializer to set a knob of a type that has a
factory. The knobs no factory reached when this requirement arrived SHALL be listed in a baseline that may only
shrink, each with its reason, and a knob not on it SHALL fail the factory contract's test.

#### Scenario: A focus-scoped shortcut

- **WHEN** a screen wants a chord that answers only while the focus is inside its subtree, and live only while a panel
  is open
- **THEN** it writes `Shortcut(child, chord, onPressed, focusScoped: true, enabled: open)`, and an initializer that sets
  `FocusScoped` or `Enabled` does not compile

#### Scenario: A new knob no factory reaches

- **WHEN** a type with a factory gains an init-only property and no parameter of its factory carries it
- **THEN** the factory contract's test fails naming it, and regenerating the baseline does not add it

#### Scenario: A knob the drain reaches

- **WHEN** a factory gains a parameter for a knob the baseline lists
- **THEN** the test fails until the baseline is regenerated, which removes that knob's line

#### Scenario: An anchored panel, an overlay and a banner

- **WHEN** a screen opens a panel under its anchor, lays a non-modal layer over the page, or shows a banner with an
  action and a dismiss
- **THEN** it writes `Anchored(anchor, panel, open: isOpen, onDismiss: Close)`, `Overlay(sheet, modal: false)` and
  `Banner(status, title, primaryAction: retry, onDismiss: Hide)`, and so for every knob of `Anchored`, `Overlay`,
  `Popover`, `Tooltip`, `Banner` and `Drawer`, and an initializer that sets one does not compile

#### Scenario: A text, an image and a status component

- **WHEN** a screen sets a paragraph in italic, frames a portrait at a focal point, or shows a dot badge or an empty
  state with its actions
- **THEN** it writes `Text(content, italic: true)`, `Image(src, w, h, focalPoint: new Point(0.3f, 0.7f))`,
  `Badge(dot: true)` and `EmptyState(icon, title, action: retry)`, and so for every knob of `Text`, `Image`, `Avatar`,
  `Badge`, `EmptyState`, `Markdown` and `PageIndicator`, and an initializer that sets one does not compile

#### Scenario: A draggable, an adjustable, a stepper and the pickers

- **WHEN** a screen drags a sheet sideways within limits, announces a separator a reader can move, counts from one to
  nine, or shows a date picker that cannot be changed
- **THEN** it writes `Draggable(sheet, axis: DragAxis.Horizontal, min: -96, max: 0)`,
  `Adjustable(handle, Resize, role: AdjustableRole.Separator, label: "Panel width")`, `Stepper(count, Set, min: 1, max: 9)`
  and `DatePicker(day, disabled: true)`, and so for every knob of `Draggable`, `Adjustable`, `Stepper`, `Calendar`,
  `DatePicker`, `DateTimePicker`, `TimePicker` and `Select`, and an initializer that sets one does not compile

#### Scenario: A button, a toggle, a pressable and a link

- **WHEN** a screen disables a button until its form is valid, shows a "select all" box over a partly selected set,
  colours a tag, or links to a page that starts where the reader had scrolled to
- **THEN** it writes `Button("Save", onPressed: Save, disabled: !valid)`,
  `Checkbox(any, ToggleAll, "Select all", indeterminate: some)`, `Chip("Paid", ChipKind.Tag, variant: Variant.Success)`
  and `Link("/docs", title, keepsPosition: true)`, and so for every knob of `Button`, `IconButton`, `Checkbox`, `Chip`,
  `SegmentedControl`, `Pressable` and `Link` that is not the node's own, and an initializer that sets one the
  constructor gained does not compile

#### Scenario: A list's row, a list-detail, a table's cell and a tree

- **WHEN** a screen puts an avatar before a row's title and marks it as the one open, keeps five rows built beyond each
  edge of a list, fills a list-detail's empty pane, or gives a tree a width
- **THEN** it writes `ListItem(name, address, leading: Avatar(name), selected: isOpen)`,
  `ListView(count, 44, RowFor, overscan: 5)`, `ListDetail(list, detail, placeholder: nothing)` and
  `TreeView(roots, width: SizeValue.Fixed(240))`, and so for every knob of `ListItem`, `ListView`, `ListDetail`,
  `TableViewCell`, `TreeView` and `Navigable`, and an initializer that sets one does not compile

#### Scenario: A navigation rail, a language switch, a status bar and a web frame

- **WHEN** a screen centres a rail's destinations under its header, puts a language switch in a crowded header, gives a
  sheet's status bar a width, or frames a page at a phone's width
- **THEN** it writes `NavigationRail(items, page, Go, leading: menu, alignment: MainAlign.Center)`,
  `CultureSwitcher(languages, shape: CultureSwitcherShape.Menu)`, `StatusBar(sheet, width: 480)` and
  `WebFrame(content, "Preview", width: 390)`, and so for every knob of `NavigationRail`, `CultureSwitcher`, `StatusBar`,
  `AppBar` and `WebFrame`, and an initializer that sets one the constructor gained does not compile

#### Scenario: A size that fills unless told

- **WHEN** a screen gives a `WebFrame` or a `StatusBar` no width
- **THEN** it fills the room it is given, from the factory as from the constructor, on the server as in the browser, and
  `width: SizeValue.Hug` is a hug

#### Scenario: A canvas, a sorted list and a table view

- **WHEN** a screen follows a press over a chart, lets a board's lists exchange cards, or pins a table's header
- **THEN** it writes `Canvas(Draw, onPointerDown: Start, label: "Spend by month")`,
  `Sortable(list, "todo", Move, group: "board", label: "To do")` and `TableView(rows, columns, Cell, pinnedRows: 1)`, and
  so for every knob of `Canvas`, `CameraPreview`, `TableViewport`, `TableView`, `Sortable`, `SortableItem`, `DropZone`,
  `DragItem`, `DropTarget`, `ContextTarget`, `Listener` and `RawGestureDetector`, and an initializer that sets one does
  not compile

#### Scenario: A control, a menu and what a reader hears

- **WHEN** a screen names a switch, bounds a slider, says how far an upload is, opens a menu above its trigger, or
  announces a region
- **THEN** it writes `Switch(on, Set, label: "Wi-Fi")`, `Slider(limit, Set, min: 0, max: 900, step: 50)`,
  `ProgressBar(ratio, label: "Uploading")`, `Menu(trigger, items, placement: AnchorPlacement.TopStart)` and
  `LiveRegion(status, label: "Upload status")`, and so for every knob of `Switch`, `Slider`, `RadioGroup`, `ProgressBar`,
  `TextInput`, `Menu`, `ContextMenu`, `Progress`, `LiveRegion`, `Group`, `Semantics` and `ExcludeSemantics`, and an
  initializer that sets one does not compile

## ADDED Requirements

### Requirement: An argument sets the knob it is named for

Every argument a factory takes for its type's constructor SHALL land on the property it is named for, or on the field of
its name where a component keeps it to itself, and change no other argument's. A parameter the type holds under another
name SHALL be listed with where it is held. The runtime's hand-written twin of a node SHALL take its C# constructor's parameters by the same
names and in the same order, its config after them, since a transpiled creation hands its arguments on by position.

#### Scenario: A constructor that crosses two knobs

- **WHEN** a constructor assigns its `enabled` to `Nests`, or a factory hands `nests` and `enabled` on in the other order
- **THEN** the factory contract's test fails, naming the argument and the property it moved

#### Scenario: A twin in another order

- **WHEN** the runtime's `Sortable` takes `enabled` before `nests`, two booleans no type check tells apart
- **THEN** the suite fails naming both lists, before a page sets one from the other
