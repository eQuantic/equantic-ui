## ADDED Requirements

### Requirement: Every factory takes the node's key as its last tail

Every factory that builds a node, the SDK's and the ones the generator writes for an app's components, SHALL take the
node's key as an optional `string? key = null`, its last tail, before a trailing `children` with a default or a
`params` array, and SHALL set `VisualNode.Key` to it. A constructor that takes a `key` of its own SHALL be the one the
factory mirrors. A list of nodes keyed through their factories SHALL keep each item's element across a rebuild that
reorders it, on the web and on Photon, and on the web the element that held the focus SHALL hold it still.

#### Scenario: A framework factory takes a key

- **WHEN** a screen writes `Pressable(Text(id), onPressed, label: id, key: id)`
- **THEN** the node's `Key` is `id`, and every factory of `UI`, `ChartsUI` and `SpreadsheetsUI` that builds a node
  takes `key` as its last tail

#### Scenario: An app component's factory takes a key before its children

- **WHEN** an app declares `Shelf(string title, VisualNode[]? children = null)` and `Labelled(string key)`
- **THEN** the generator writes `Shelf(string title, string? key = null, VisualNode[]? children = null)` building
  `new Shelf(title, children) { Key = key }`, and `Labelled(string key)` mirroring the constructor's own key

#### Scenario: A keyed list reorders on the web

- **WHEN** a component rebuilds a column of three pressables keyed by their ids in a rotated order, and the first had
  the focus
- **THEN** each pressable keeps its element, and the focus stays on the one it was on; unkeyed, each element stays at
  its place and the focus lands on another item

#### Scenario: A keyed list reorders on Photon

- **WHEN** the same list is realized through `PhotonHost` and rebuilt in a rotated order
- **THEN** each item keeps its element, and unkeyed none does
