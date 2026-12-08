- **2026-12-08 · A Photon stop is described as the web describes it, and a sortable item's and a block's say their
  keys**: #1916 gave Photon's semantics tree a `Description`, the `aria-describedby` of the tree, but no shell handed it
  to its platform, so VoiceOver and TalkBack said nothing of a field's helper or error, and the keys of a sortable item
  or of a zone's block, which the web appends to the focused control's description, were nowhere. The macOS bridge now
  sets it as the element's `accessibilityHelp`, where WebKit puts `aria-describedby`, iOS as its `accessibilityHint`,
  and Android as a text field's hint after its label and any other node's tooltip from API 28
  ([#1920](https://github.com/eQuantic/equantic-ui/issues/1920)). The semantics walk describes every keyboard stop
  inside an enabled `SortableItem` with its list's instructions, and inside an enabled `DragItem` of an enabled
  `DropZone` with its zone's, after what describes it already; a field keeps its own keys and is not described
  ([#1596](https://github.com/eQuantic/equantic-ui/issues/1596)). A first draft added a `SemanticNode.Hint` for the
  keys, and gave it up once `Description` landed: the web says the keys through the same channel. Proposed and
  archived through OpenSpec (`openspec/specs/screen-reader-parity`, `sortable-lists`, `drop-zones`).
