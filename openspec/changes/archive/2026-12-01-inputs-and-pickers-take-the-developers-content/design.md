## Context

#1580 decided how every family of the catalog takes the developer's content, builders and style, and left the
families to slices. #1608 gave this family its style and builders. This slice is the content: the inputs and
pickers still take their label, helper, error, hint and invitation as strings. Two mechanisms it needs exist or
are being built: #1577's content look (`BoxStyle.Content`, a string as a node), on main, and #1916's part that
names or describes the nearest nameable, which subsection 2 builds for the dialogs (#1613) and widens to fields.

## How Flutter solves it

`InputDecoration` takes `label`, `helper`, `error`, `prefix` and `suffix` as nodes of the app's own beside their
`*Text` string forms, and `DropdownButton` takes `hint` as one. The decorator draws each in the theme's style for that part
(`labelStyle`, `helperStyle`, `errorStyle`) through a `DefaultTextStyle`, so a bare `Text` looks like the
decorator's own text. The text field's semantics node takes its label from the decoration, merged under the
field. This slice takes the content as nodes, the per-part look (#1577 is our `DefaultTextStyle`) and the label naming the
field, with two differences decision 1 and 2 already settled: the names (`title`, not `label`) and one parameter
per part, since a string converts to a node and no `*Text` twin is needed.

## Decisions

### 1. The names follow decision 1

`Label` is the accessible name in this vocabulary, so content never takes it: a field's label becomes `title`, the
date picker's `dateLabel` becomes `dateTitle`, and `LabelHidden` becomes `TitleHidden`. The accessible name that is
not drawn is decision 5's `semanticLabel`.
`helper`, `error` and `hint` are Flutter's names and carry no other meaning here, so they stay and take a node.
A select's `placeholder` becomes `hint`, since a placeholder in this vocabulary is the entry's own text, drawn by
the entry, while a select's is content drawn in the field's place.

### 2. Each part states its look on the box around the content

Where the component drew `new Text(Label, TypeRole.Label, theme.TextSecondary)`, it now wraps the developer's node
in a box whose style states `Content = new ContentStyle { Role = TypeRole.Label }` and
`Foreground = theme.TextSecondary`, so a bare `Text` or a `string` is drawn exactly as before, and a node that names
its own look keeps it. The pins with a plain string are the proof: the text is drawn in the same role, colour and
place, and what moves is the box around it and the parts' hosts.

### 3. The names come from #1916's part, never from a string the component gathers

A field's entry needs a name and a description that are strings today (`TextEntry.Label`, `.Description`). With
the title a node, the component cannot read the words out of it at its build: a title that is a component of the
developer's own is built later, and its words would be lost without a sound. #1916's part marks the title as
naming, and the helper or error as describing, the nearest nameable around it, and the realizers resolve it after
the tree is built: an id and `aria-labelledby` or `aria-describedby` on the web, several in reading order, and the
text gathered under the part on Photon. The prefix and suffix are read where they stand (decision 7).

Rejected: a helper that gathers the text under a node at the component's build (`VisualNode.TextOf`). It misses a
component handed as the title, which is the case the change exists for.

### 4. Delivered in the order its dependencies land

The parts that need no naming go first: `Select`'s hint (the field's name is its content, as today), `FileUpload`'s
title and hint (the area is no control; its button names itself), and `MoneyInput`'s and `NumberInput`'s style.
The titles, helpers and errors follow on #1916's part, in the same pull request.

### 5. A name that is not drawn is `semanticLabel`, a string

A form that draws its labels in a cell of its own, a grid of labels beside a grid of fields, cannot name a field by
a part: the part beside the field stands in the grid, which holds every field of the form, and #1916 refuses a part
that reaches two controls. That form already holds the words as a string, since it draws them itself. So the fields
and the pickers take `semanticLabel`, a string never drawn, Flutter's own word for it (`Icon.semanticLabel`,
`Image.semanticLabel`): the vocabulary's split, where `Label` names a `Pressable` or a `Group` and is never drawn.

- The field's name is `semanticLabel` when it is given, and otherwise the title's words through the title part.
  Beside a `semanticLabel` the title is drawn as a plain box, so no part competes with the string.
- `TitleHidden` draws nothing in the title's place. A hidden title with no `semanticLabel` would leave the field named
  by nothing, in silence for a screen reader, so the field refuses it at its build, saying what to write.
- The parameter is not `label`: a call that named `label:` would compile and lose its drawn label in silence. With
  `label` gone from the fields, such a call fails and points at `title:`.

Rejected: a hidden naming part, content that names but is neither drawn nor read in place, on the three producers.
It is a new behaviour of #1916's vocabulary that nothing else needs, for words the form holds as a string.

### 6. The title, the box and the line below are one column's children

#1916 settles each part as the walk unwinds: the first node holding exactly one control no nearer part reached hands
it every part past its mark, and claims it. A part that passes a claimed control names only a container from then on.
So the title part and the description part reach the entry only if they stand in the one node that first holds it:
the field draws the title, the box and the line below as one column's children, with the gaps as the title's and the
line's own padding. The line is the field's live region (#1332), itself a nameable container, so the description part
wraps the region rather than standing inside it, where it would describe the region.

### 7. The affixes are read where they stand beside a title

A part for the prefix or the suffix would stand in the box's row, the first node holding the entry, and claim it
there before the title one level out reached it: the title and the line below would then name and describe the dialog
around the field. So beside a title the affixes are text read where they stand, after the title and before the entry.
After a `semanticLabel` they name the field in parentheses, as they do today (`Price (€)`).

### 8. A picker's title is drawn and does not name it yet

A `TimePicker` is a combobox, a `Pressable` named by its label, and #1916's parts reach a `TextEntry`, a checkbox, a
radio and a switch, not a combobox. Its `label` was never drawn, so it becomes `semanticLabel`, and the picker takes a
`title` drawn above it as a field's is, a plain box: a part beside the combobox would reach no control and climb to
name the dialog around it. A picker with a title and no `semanticLabel` is still named by the SDK's word for choosing
a time, a spoken name that differs from the visible one, so the documentation asks the app for a `semanticLabel` with
the title's words until #2061 widens the parts to the combobox.

### 9. A name and a description are two channels

#1916 claimed a control that carries a label of its own against every part, so a field named by its `semanticLabel`
could not be described by its own helper: the description part climbed past it to describe the dialog around the
field, and in the grid form the validation error was read only by the live region, never on focus. The claim is now
narrower, the same on the three producers: a label of its own claims a control against the parts that name it, and a
description part still reaches such a control when it is the only control its node holds and no nearer part reached
it. A label part never reaches a self-named control.

It moves one case, pinned as intended: a dialog's description standing in the one node with a field that names itself
now describes the field. A description beside the field's own node stays the dialog's, and a description beside two
fields that name themselves stays the dialog's rather than being refused.

Rejected: a description part reaching any control no description reached. It would move a dialog's description onto a
field a label part beside it already named, and refuse a description beside two self-named fields, neither of which
anything asked for.

## Open questions

- **#2061**: a picker named by its drawn title through its part, once #1916's nameables include the combobox. Until
  then the pickers' documentation and the Upgrading page ask for `semanticLabel` with the title's words.

## Risks / Trade-offs

- **A title whose node carries no text** (an icon alone) names nothing. The developer gives the icon its own
  label, as an icon anywhere takes one; the guard of #1916 reports a nameable with no name where it can.
- **Every call site that named a renamed parameter moves at once**, in the samples, the tests and the wiki's five
  languages, in this pull request: a preview break, with one migration line per name.
