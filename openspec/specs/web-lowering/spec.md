# web-lowering Specification

## Purpose
How the browser's half of the web realizer reaches a lowering for every node kind the vocabulary declares: a
strategy per kind in one table that `tsc` checks for completeness, and, for a kind only some pages show, a declared
owner module that registers the lowering when the node's class loads, failing loudly when it has not.

## Requirements

### Requirement: Every node kind the vocabulary declares has its lowering in the browser

The browser's half of the web realizer SHALL reach a lowering for every node kind the vocabulary
declares: either the core lowers it, or the kind is declared deferred to one owner module, which
registers its lowering when it loads. A kind with neither SHALL fail the runtime's build or its test
suite, naming the kind, never reach a page.

#### Scenario: A kind the vocabulary gains

- **WHEN** the vocabulary declares a node kind and the generated kinds are regenerated, with no
  lowering and no owner given for it
- **THEN** the runtime's type check fails, naming the kind

#### Scenario: Every generated kind is reached

- **WHEN** the suite walks every kind the generated list of node kinds holds
- **THEN** each one has a core lowering, or an owner module that, once imported alone, has registered
  a lowering for that kind

#### Scenario: An owner that registers nothing

- **WHEN** a deferred kind's owner module stops registering its lowering
- **THEN** the suite fails, naming the kind and the owner module

### Requirement: A deferred kind's lowering is loaded only with the code that builds its node

The lowering of a deferred node kind SHALL be imported by the module of that node's class and by no
module of the core lowering, so that a page whose code never builds such a node never loads its
lowering, and a page that builds one has it registered before the node is built. A page served with
such a node SHALL hydrate onto the server's markup exactly as it did when every lowering was in one
module.

#### Scenario: The core does not import a deferred lowering

- **WHEN** the import graph of the core lowering is read
- **THEN** it holds no module of a deferred kind's lowering, and each of those is imported by its
  owner module alone

#### Scenario: A served page that shows a deferred node

- **WHEN** a page holding a code surface, a sheet surface and a table viewport is rendered by the
  server and hydrated in the browser
- **THEN** the browser lowers each to the same DOM the server wrote, attribute for attribute and class
  for class, and the page adopts the served markup without drawing over it

### Requirement: A node kind lowered before its lowering has loaded fails loudly

When the browser is asked to lower a node of a deferred kind whose owner module has not been loaded,
it SHALL throw an error naming the node kind and the module that registers its lowering. It SHALL
never write an empty element, a placeholder, or nothing in its place. A node with a kind the
vocabulary does not declare SHALL still throw, naming the kind.

#### Scenario: A deferred node with no owner loaded

- **WHEN** a code surface node is lowered in a runtime that has loaded the core lowering and not the
  code surface's owner module
- **THEN** the lowering throws an error whose message names `codeSurface` and the owner module

#### Scenario: A kind this bundle has never heard of

- **WHEN** a node whose kind is not one the vocabulary declares is lowered
- **THEN** the lowering throws, naming the kind, as it did before this change

### Requirement: The browser writes the markup the server writes

For the same tree the browser's lowering SHALL write the elements, the attributes and the text nodes the server's writes. In
particular, on both sides:

- a pressable that holds a control SHALL be no `button` of its own, where a control is a `button`, a link, an `input`, a `select`, a
  `textarea` or what states the role `button`;
- a pressable SHALL lend itself to the one control it holds through elements that say no role, no name and no words of their own;
- `aria-pressed` SHALL be written on a button alone, and not on a control of another role a pressable lends itself to, and
  `aria-expanded` SHALL be written on no radio and no option;
- a text with no words SHALL be an element that holds nothing;
- a label with no words SHALL name nothing: no `aria-label` is written, and an icon or a drawing with one is hidden from a reader.

The parity fixture SHALL hold no case the two sides are known to answer differently.

#### Scenario: A field inside a pressable

- **WHEN** a `Pressable` holds a `TextEntry`, on a page reached by a link, and a person types "Rio de Janeiro" in it
- **THEN** the pressable is a `span` with the role `button`, and no space of the words presses it

#### Scenario: A selected pressable around a checkbox

- **WHEN** a `Pressable` with `Selected` holds one pressable of the role `Checkbox`
- **THEN** neither side writes `aria-pressed` on the checkbox, and around one with no role of its own both write it

#### Scenario: A pressable around a group that holds a button

- **WHEN** a `Pressable` labelled "Open" holds a `Group` labelled "Trip" that holds one pressable
- **THEN** both sides write a `span` with the role `button` and the name "Open" around the group, and the button inside keeps its own

#### Scenario: A field with no helper line

- **WHEN** a `TextInput` with no helper is served and hydrated
- **THEN** the element of its helper line holds no node on either side

#### Scenario: An icon whose label is empty

- **WHEN** an `Icon` is given the label `""`
- **THEN** both sides write `aria-hidden` and no `role`, as for an icon with no label

### Requirement: Enter and Space press a pressable that yielded its button

In a browser an enabled pressable written on another element than `button`, because it holds a control, SHALL be pressed by the keys
that press a `button`, while it has the keyboard: Enter on the way down and at each repeat, Space on the way up when it went down on
it, with no scroll of the page. A key whose target is a control or a field inside it SHALL be that control's and press nothing around
it. A key something on the page took SHALL press nothing. The keys of a tree's item stay the tree's.

#### Scenario: A row with a link in it

- **WHEN** Tab brings the keyboard to a `Pressable` that holds a text and a `Link`, and Enter is pressed, then Space
- **THEN** its `OnPressed` runs once for each, and the page does not scroll

#### Scenario: A space typed in the field inside

- **WHEN** a person types "Rio de Janeiro" in a field a `Pressable` holds
- **THEN** no press of the pressable runs

#### Scenario: A list that runs its row at Enter

- **WHEN** something around the pressable takes Enter by preventing its default
- **THEN** the pressable is not pressed

### Requirement: A deferred kind's after-write work arrives with its lowering

The module of a deferred node kind SHALL register what the kind owes the document after a write when it loads, and whoever
writes a tree or takes one away SHALL ask the surfaces the page loaded, in one stated order whatever order they loaded in. A
second surface under a name SHALL throw, naming it.

#### Scenario: Each owner brings its surface

- **WHEN** the owner module of a table, a canvas, a layout builder, a custom layout, a web frame or a camera preview is loaded alone
- **THEN** that surface is registered, and loading what the core loads registers none

#### Scenario: A render, a frame and an unmount

- **WHEN** a page renders, an animated builder writes its own frame, or a root is unmounted
- **THEN** every surface the page loaded is settled after each write, and lets go of what the unmount took away
