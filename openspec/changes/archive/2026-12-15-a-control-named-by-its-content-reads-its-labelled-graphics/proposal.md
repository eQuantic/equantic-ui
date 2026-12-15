# Proposal

Closes #2096, a Bug under #2069, measured on #1935's branch and again on #2162's.

## Why

A control with no `Label` of its own is named by what it holds, and a `LabelPart` and a `DescriptionPart` name and
describe by the words they hold. A browser computes such a name from each child's own text alternative: a child named by
its author (`aria-label`, or an image's `alt`) gives that name and none of what it holds. The two readers this
repository checks against did not.

Measured on main, one tree per row, through `PhotonHost.Semantics()` and the web harness (`ComponentTester`):

- Both readers read a button holding a labelled `Icon`, `Image`, `Vector` or `Drawing` as nameless, one holding
  `Semantics(Text("x")) { Label = "Close" }` as "x", and one holding a labelled icon beside "Send" as "Send". They agreed,
  which is why the parity suites passed over it: with Photon's reader turned back alone 7 button cases fail, and with the
  harness's alone 6.
- Photon alone read a dialog whose `LabelPart` holds a labelled icon as nameless and one holding a named part as "x",
  with its `DescriptionPart` alike: the harness already took the referenced part's `aria-label`.
- Photon also read a button holding `Text("Save")` beside an `ExcludeSemantics` text as "Save hidden": the text a reader
  passes over leaked into the name, where the harness, like the browser, leaves it out. The issue took that as already
  right on both targets; it was right on the web only. The rule is the same one, so the same reader takes it.

## What Changes

- Photon's `SemanticsVisitor.TextWithin` takes, from a labelled `Icon`, `Vector`, `Image` or `Drawing` and from a
  `Semantics` with a label, that name and nothing under it, and nothing from an excluding `ExcludeSemantics`. It is the
  reader of a control's name from content and of a naming part's words (`NamedByParts`), so both change together.
- The web harness's `AnnouncedTree.TextOf` takes each child's `aria-label` or an `img`'s `alt` and none of what that
  child holds, as accname's step 2F computes each child.

For a developer: nothing to write. A button that holds `Icon(Icons.Close, label: "Close")` is "Close", and a dialog
whose title part holds a named part is named by that part's label, on every target. The `Semantics` node, its factory
and the wiki no longer ask to keep a named part out of a `LabelPart` or a `DescriptionPart`.

## Parts reached

- The native track: `SemanticsVisitor.Interaction.cs`.
- The test harness: `eQuantic.UI.Testing/AnnouncedTree.cs`.
- Documentation: the `Semantics` node's and the factory's XML documentation, and the wiki's Interaction page in five
  languages. No public signature moves.
