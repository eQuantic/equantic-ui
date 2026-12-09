## Context

The vocabulary had four ways to shape what a reader hears, and none named a composite that has no words: a leaf's own
label, a control's `Label`, a `Group`'s, and `MergeSemantics`, which names a stop by what its subtree says. #1916 added
the parts that name a nameable FROM beside it. This is the other direction: a part that is itself named.

## Goals / Non-Goals

**Goals:** a composite part takes a name of its author's, heard alike on the web and on Photon, held by the parity
fixture and by tests that fail when the name is dropped on either target.

**Non-Goals:** Flutter's other `Semantics` flags (`button`, `header`, `value`, `hint`…), which the vocabulary already
says through its own nodes and roles; a control named by its content reading a labelled graphic inside it, #2096.

## Decisions

### A node named `Semantics`, with a `Label`

Flutter's widget is the answer to the question, and its name is the word. The node takes the label alone, as an
init member like `Group.Label`, so a part named in one state and not in another keeps its shape. The alternative, a
`Label` on `MergeSemantics`, was refused: a merge is named by what it says and its stop becomes the first control, and a
label over that would mean two readings for one node.

### The stop is a picture

On the web a name must ride a role that takes one. `role="group"` would announce a group and then walk into nothing,
and a role chosen by what the part draws is a guess the realizer cannot make. `role="img"` is ARIA's name for a
composite that is one picture, named by its author, its children presentational. Photon says the same with
`SemanticRole.Image`, the role a labelled `Icon` already has, at the part's bounds. Flutter's equivalent for this
reading is `Semantics(label:, image: true, excludeSemantics: true)`.

### What the part holds is passed over

The name is the author's, so what the part draws is not heard besides it: on the web ARIA makes an `img`'s children
presentational, and Photon's walk announces the stop and consumes the subtree. A control inside would still take a
press and a Tab, as inside `ExcludeSemantics`, so the node is documented for a part with no control in it.

### An empty label names nothing

The part then reads as its child: no role on the web host, no stop on Photon. The tree keeps its shape either way.

### A merge takes the part as one of its words

The web's merge reading cuts its subtree into parts, and walked into any element that held something hidden, so a
hidden part's name could not take in what a reader passes over. That rule is about a name read from CONTENT. An element
named by its author (`aria-label`, `alt`) is read by that name and never by what it holds, so hidden content inside it
cannot reach the name, and only a control inside it still makes it walked into. Without this, `MergeSemantics(Row[
Semantics(Row[Icon, dot]) { Label = "Warning" }, Text("Disk almost full")])` was read "Disk almost full" on the web and
"Warning Disk almost full" on Photon.

## Risks / Trade-offs

- A part inside a control: the browser names the control by the part's label, while Photon and the web harness read
  the text the part holds, the same gap a labelled `Icon` inside a control has. It is filed as #2096 rather than fixed
  here, because the fix changes how every control named by its content is read on two readers.
