# Proposal

Closes #2856 and #2905, two Bugs.

## Why

A `MergeSemantics` makes its subtree one stop. Around a container a `LabelPart` names, the browser took the container for
an inner merge and removed its role, where the server kept it (#2856). Behind that difference were three defects both
sides shared, and one of Photon's (#2905):

- A merge hides the words it reads, so what a part names by them lost its NAME: a set of radios, and a dialog whose title
  is a merge, were heard with no name in Chromium and in Firefox.
- A container inside a merge was heard again after it, an empty group whose words the merge had hidden. Only a labelled
  group under a heading level was not.
- The label an author gave such a container was left out of the merged name.
- Photon read a merge without the parts of the frame, so a second control a part names had no name there.
- Words were heard twice: what a part inside the merge says of the merged control was read where it stands and again as the
  control's name or description, and on Photon a text's link was read after the text that says it.
- A dialog written inside a merge lost its words to the merge's name, and a table that held the merged control lost its
  cells' roles in the browser.

## Prior art

Flutter's `MergeSemantics` makes ONE node of its descendants: a container's boundary inside it is absorbed, its label is
joined to the others', and nothing of it is left to land on. Blazor and .NET MAUI have no such node: in MAUI, a layout
with a `SemanticProperties.Description` is one element on iOS, whose children VoiceOver no longer reaches. We keep Flutter's answer with
the one difference this SDK already made: a second control stays a stop of its own.

## What Changes

- **A container that holds no control is heard once, in the merge**, on both targets: on the web it is hidden with its
  words, and its label is part of the name. One that holds a control keeps its role and its name.
- **What a part names keeps its name across a merge**: it lists the ids of the words the merge hid.
- **Photon's merge is read with the frame's parts.**
- **Each word is said once**, where it stands: one account of what a merge read, by the ids the web lists and by the parts
  Photon walks. A part that gives the merge nothing to read takes no name away.
- **What stands over the page is no part of a merge around it.**
- **A component inside a part draws again with what the part names**, in the browser.

## Impact

- `src/eQuantic.UI.Web/MergedReading.cs` and `NamingParts.cs`, and their twins in the runtime
- `src/eQuantic.UI.Native.Components`: `SemanticsVisitor`, `NamedByParts` and `MergedParts`, which is new
- `openspec/specs/screen-reader-parity`
- No public API, and nothing an app writes changes.
