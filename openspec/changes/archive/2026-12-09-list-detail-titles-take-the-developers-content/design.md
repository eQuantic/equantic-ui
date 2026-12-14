# Design

## Context

`ListDetail` builds both of its shapes under one `AdaptiveNode`: the web emits both behind media queries, and Photon
lays out the one the width calls for. Its panes are builders since #366 because a node is one instance: handed to both
shapes it is reachable by two paths, which the web mounts twice. `ListDetailTests.NoNodeIsReachableByTwoPaths` pins
that on the built tree, in both states. Each pane draws its title through an `AppBar`, whose title is a node since
#1611, and each title is drawn in both shapes (proposal.md, "The decision it extends").

## Goals / Non-Goals

**Goals:**

- A pane's title is any node of the app's own, drawn by the bar as every bar title is.
- No node of the built tree is reachable by two paths, with the guard unchanged.

**Non-Goals:**

- A size-class property, letting one subtree mount once and only its chrome adapt. The vocabulary has none, and #366
  chose builders for the panes for that reason.
- Any change to `AppBar`, which already takes the node and hands it its look and its heading.

## Decisions

**The titles are `Func<VisualNode>?`, called by each pane.** Flutter does not meet the question: a `Widget` is a
configuration, and the same one placed twice gets two `Element`s, each with its own `State`. Here the component
instance holds its state and the web retains it by path, so the configuration must be built once per position, and a
builder is how Flutter's own adaptive layouts hand over what they place per branch (`AdaptiveScaffold`'s `body` and
`secondaryBody` are `WidgetBuilder`s). The title takes the panes' door rather than a new one.

- Considered: `VisualNode?`, as #2086 was first written. Rejected because the one node is handed to both shapes, which
  `NoNodeIsReachableByTwoPaths` refuses on `Title = "Inbox"` alone (proposal.md).
- Considered: narrowing the guard to stateful nodes, so a shared `Text` passes. Rejected: a guard does not narrow so a
  design can pass, and a stateful title would still be mounted twice.

**A string reads through the lambda.** `() => "Inbox"` converts on the lambda's return through `VisualNode`'s implicit
conversion, which crosses to the twin's `VisualNode.fromString`, so each call returns a new `Text` on both sides. No
overload or conversion is added for the bare string: one shape, as the preview rule asks.

## Risks / Trade-offs

- [A call site that wrote `Title = "Inbox"` stops compiling] → CS0029 names the line, and the Upgrading page carries
  the migration under 0.2.0-preview.81.
- [The constructor takes the titles after `detail`, so an `onBack` passed by position now lands on `listTitle`] → a
  lambda that returns nothing does not convert to `Func<VisualNode>`, so most such calls stop compiling. One does not:
  an expression lambda whose value is a string, such as `() => _openId = null` over a `string?` field, converts
  through the string's implicit conversion, with only a nullable warning. So the migration says to pass `onBack` and
  `style` by name, and a title builder that returns nothing draws no bar rather than a bar around nothing.
- [A builder that returns the same instance each call defeats the rule] → the doc comments say each call must return
  a new tree, as `List` and `Detail` already do, and `NoNodeIsReachableByTwoPaths` fails on it in a test.
