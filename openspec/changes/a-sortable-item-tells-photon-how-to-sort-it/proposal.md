## Why

Closes #1596, a task of #1534 (sortable lists and drag and drop), under the epic #1510 (the components eQuantic Space
needs), and #1920, under the same parity work as #1916. On the web a focused sortable item describes how to sort it: the
list's instructions ("Press Space to pick it up, the arrow keys to move it, and Space again to drop it.") are appended
to the focused control's `aria-describedby`, which a screen reader reads after its name. On Photon nothing describes the
keys. #1916 gave `SemanticNode` a `Description`, the `aria-describedby` of the tree, but no shell hands it to its
platform yet (#1920), so VoiceOver and TalkBack say nothing of a field's helper either. Both gaps close in one place:
the walk describes the stop, and the shells read what describes it.

## What Changes

- **A sortable item's stops are described.** The semantics walk describes every keyboard stop inside an enabled
  `SortableItem` (a pressable's, a link's, an adjustable's) with the instructions of the list the item belongs to, from
  the node's `Announcements` (#1564), after the words that describe it already, as the web appends them to the ids
  `aria-describedby` names. An app's own words reach it as the SDK's do. A field inside an item keeps its own keys and
  gets none, as on the web, and a list with no words gives none.
- **A drop zone's blocks are described the same way.** The web describes the focused control of a `DragItem` with its
  zone's instructions (#2117), and the wiki's scope note for it named #1596 as well. The walk describes the stops inside
  an enabled block of an enabled zone with the nearest zone's `Instructions`, by the same rule.
- **Each shell reads a stop's description in its platform's word (#1920).** macOS sets it as the element's
  `accessibilityHelp`, where WebKit puts `aria-describedby`; iOS as its `accessibilityHint`; Android as a text field's
  hint text, after the label it already carries, and as any other node's tooltip text from API 28, which TalkBack reads after
  the node. An element whose node is no longer described loses what it carried.

Parts reached: the Photon semantics walk, the macOS, iOS and Android accessibility bridges, and the documentation of
`SemanticNode.Description`. The vocabulary's shape does not change, the web does not change, and the developer surface
does not move.

Principles followed: 1 (nothing for the developer to write: the words are the list's and the parts'), 4 (one walk
decides the description and every shell only carries it), 11 (the item stays a wrapper: the description lands on the
stops inside it), and parity with the web, whose `aria-describedby` is the model for both halves.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `screen-reader-parity`: a stop's description is heard after its name on every shell, in its platform's word.
- `sortable-lists`: on Photon a sortable item's keyboard stops are described by the list's instructions, as on the web.
- `drop-zones`: on Photon a block's keyboard stops are described by its zone's instructions, as on the web.

## Impact

- `src/eQuantic.UI.Native.Components`: the semantics walk (`SemanticsVisitor`).
- `src/eQuantic.UI.Native.Shell.MacOS`, `.iOS`, `.Android`: each accessibility bridge.
- `src/eQuantic.UI.Primitives`: the documentation of `SemanticNode.Description`, which said no shell read it.
- Docs: the ledger, `docs/FLUTTER-PARITY.md`'s sortable row (its PARTIAL named #1596), the wiki's Sortable and
  DropZone sections and its `LabelPart` section.
