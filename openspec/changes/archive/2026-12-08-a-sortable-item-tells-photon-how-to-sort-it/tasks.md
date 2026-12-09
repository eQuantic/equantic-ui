## 1. The walk

- [x] 1.1 `SemanticsVisitor`: `Visit(Sortable)` carries the list's words to its children, `Visit(SortableItem)` opens
  the instructions for an enabled item, and the pressable, link and adjustable stops append them to their description.
- [x] 1.2 Check: `SortableItemDescriptionTests` read the description off the semantics tree for an item's stop, in the
  SDK's words and in an app's own, after a part's, and none outside an item, on a field, for a disabled item or for a
  list with no words. Each fails without its rule.
- [x] 1.3 `Visit(DropZone)` carries the zone to its children and `Visit(DragItem)` opens its instructions for an enabled
  block of an enabled zone. Check: `DragItemDescriptionTests`, each rule failing without it.
- [x] 1.4 A merge and a table cell read their subtree from `Within`, and the list's and the zone's instructions are
  two channels. Check: a merged row, a cell's button and a block inside an item in `SortableItemDescriptionTests`.

## 2. The shells

- [x] 2.1 macOS sets `accessibilityHelp`, iOS `AccessibilityHint`, Android a text field's `HintText` after its label
  and any other node's `TooltipText` from API 28.
- [x] 2.2 Check: `AppKitAccessibilityTests` reads the help back through the real dispatch, and takes it away when the
  node is no longer described. The iOS and Android shells build.

## 3. Records

- [x] 3.1 `SemanticNode.Description`'s documentation names what each shell does with it; the ledger entry;
  `docs/FLUTTER-PARITY.md`'s sortable row loses #1596.
- [x] 3.2 The wiki's Sortable and DropZone sections lose the #1596 scope note, and its `LabelPart` section says the
  shells read the description, in five languages.
- [x] 3.3 Check: the affected suites, `check-openspec.sh`.
