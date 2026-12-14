# Design

## Context

A code surface already reads as one field holding its text on every target (`ICodeSurfaceModel.Reading`,
#1333). Photon's `SemanticNode` already carries `Invalid` (#2004) and `Description` (#2132), and each shell
says them: AppKit's `AXInvalid` and help, Android's content-invalid flag and hint text, UIKit's hint (UIKit has
no invalid state, so the field's message is announced by its live region), and UI Automation's
`IsDataValidForForm` and help text. A `TextEntry` reaches all of it through its own `Invalid` and
`Description`, and on the web through `aria-invalid` and a hidden description twin. A `CodeSurface` has
neither member, and `SheetNameBox.Invalid` reaches nothing but the `NameBox` component's red border.

## Goals / Non-Goals

**Goals:**

- A code surface says it is invalid, and why, exactly as a text entry does, on both lowerings of the web and on
  Photon.
- A failed Go To is seen and heard: a message under the name box, its words the box's description, announced
  once.

**Non-Goals:**

- Where the caret stands inside a field on Photon: a selection on `SemanticNode` reaches every shell (on
  Windows it is UI Automation's text pattern), and is its own issue.
- Making a code surface a nameable control that a `LabelPart` or a `DescriptionPart` reaches: no component
  needs it yet, and the name box cannot use it (decision 2).

## Decisions

### 1. `Invalid` and `Description` on the node, as a text entry carries them

*How Flutter solves it:* a `TextField` reads its decoration's error text with the field, and its semantics say
the field is invalid; the field itself carries both, not something beside it. Here the vocabulary already made
that choice for `TextEntry`, and a code surface is the same kind of field: it gains the same two members, with
the same meaning, and every producer writes them as it writes a text entry's.

- **Web.** The door carries `aria-invalid="true"` while invalid. The surface's host holds a hidden twin
  (`span.eq-desc`, `hidden`), present from the first paint and empty with no description, so the host's shape
  never flips and the door never loses its focus; with a description its id is the text's FNV hash (the
  atomizer's identity rule, the same on the server and in the browser) and the door's `aria-describedby` names
  it. This is the text entry's twin, line for line.
- **Photon.** `Visit(CodeSurface)` passes `Invalid` and `Description` to the code field's node; the shells need
  nothing.

*Alternatives:* the description as a `DescriptionPart` beside the surface is the newer idiom for a field's
message, but it cannot reach the name box (decision 2), and a code surface is not a nameable control yet.

### 2. The name box draws its message in an anchored panel that is always open

The name box stands in a row above the grid, so a message drawn in that row would lie under the grid, which
paints after it. An anchored panel is the vocabulary's way to draw over what comes later: the web lifts it
above the page (`.eq-anchor-panel`, z-index 1050) and Photon draws it in the overlay pass. So `NameBox` wraps
its box in an `Anchored` whose panel opens under the box's start.

The panel is OPEN ALWAYS, and holds a polite `LiveRegion`: while the box is invalid the region holds the
balloon (the message in the caption role, on the destructive variant's subtle background, in its text color);
otherwise it holds nothing, and the panel draws nothing and takes no room. The region must exist before its
words do: a live region added to the page already holding text is announced by some readers and not by others
(the reason `lowerLiveRegion` states its role and its live value both), which is why a text input's message
line is always there too (#1332). Photon's announcer then hears a region it has known since the first frame
change its text, and says it once.

The panel is no dialog, so a part inside it reaches nothing (`LabelPart`'s scope rule). The box's description
is therefore the surface's own `Description`, set to the same words while it is invalid.

*Alternatives:* a panel opened only while invalid adds its live region already holding the message, which the
web announces unreliably; a line always reserved under the box makes the row taller for good; Excel's modal
alert moves the focus out of the box the user is correcting.

### 3. The words are the SDK's

`SdkStrings.InvalidReference` in the default, Portuguese (`pt`, `pt-BR`) and Spanish resources, and its
generated TypeScript twin. `SheetNameBox` keeps deciding when the box is invalid; the component only says it.

## Risks / Trade-offs

- [The always-open panel is a layer more on every frame of a page with a name box.] → It holds an empty region,
  draws nothing and is hit by nothing; the spreadsheet bench is run with it.
- [The message is read twice by a reader who walks to the balloon after hearing the field's description.] →
  The same is true of a text input's message line, which is its field's description and is read where it
  stands; the announcement is once.
- [VoiceOver on macOS may not say "invalid" for a custom element.] → `AXInvalid` is #2004's, already measured;
  the description is read either way.

## Migration Plan

Additions only. No developer-surface line moves.
