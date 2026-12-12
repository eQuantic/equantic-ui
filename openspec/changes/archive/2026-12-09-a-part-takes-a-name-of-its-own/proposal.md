## Why

Closes #1935, under the feature #1545. A leaf names itself (`Icon`, `Image`, `Drawing` and `Vector` each take a label),
a control is named by its own `Label`, a group by `Group`, and a part with words of its own is heard as one stop by
`MergeSemantics`. A composite with no words of its own has no way to take a name: a glyph and a decoration a
`crumbBuilder` draws for a breadcrumb's current crumb, a rating drawn as stars, a status drawn as a coloured shape. It
can only be merged, which names it by nothing, or excluded, which hides it. Flutter answers this with
`Semantics(label:)`.

The web is where the obvious answer fails: an `aria-label` on a generic element is read by no one, so the name needs a
role that takes it.

## What Changes

- **A node, `Semantics`.** A `SingleChildNode` of the vocabulary with a `Label`, and the factory
  `UI.Semantics(child, label)`. A part wrapped in it is ONE stop, a picture named by the label, and nothing it draws is
  heard besides. It draws nothing and adds no geometry. An empty label names nothing, and the part reads as its child.
- **The web.** The realizer and the browser's twin lower it to a semantics host with `role="img"` and the label as its
  `aria-label`, the role that makes an author's name heard and its children presentational. With no label, a host
  with no role.
- **Photon.** The semantics walk announces an image stop at the part's bounds and walks no further. The paint and the
  layout walk through it as through every other semantics wrapper, and an email reaches it as its child.
- **A merge reads it.** The web's merge reading walked into every element holding something hidden, so a part named by
  its author over a decorative glyph never became a part and its name was lost from the merged stop. An element named
  by its author is read by that name and never by what it holds, so only a control inside it makes it walked into now,
  in the realizer and in the twin. Photon's merge joins the image stop's label already.
- **Out of scope, and filed.** A control named by its content does not read a labelled graphic inside it alike on every
  target: the browser takes the graphic's name, Photon and the web harness do not. That is older than this node and
  holds for a labelled `Icon` too, so it is a Bug of its own, #2096. The node is documented for a part that stands
  outside any control.

## Capabilities

### Modified Capabilities

- `screen-reader-parity`: a part named by its author is one picture on every target.

## Impact

- The vocabulary gains one node and one visitor method, so every `IVisualNodeVisitor` answers it: the web realizer,
  Photon's semantics, paint and measure walks, and the email walk.
- The browser's twin gains the class, its wire shape, its lowering and the `NodeKind` union's member.
- The served runtime grows by what the twin costs, recorded in this change's budget delta.
- No existing member changes, so nothing breaks.
