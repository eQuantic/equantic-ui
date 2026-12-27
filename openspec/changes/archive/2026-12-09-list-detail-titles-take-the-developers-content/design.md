# Design

## Prior art

**Flutter** answers in two places. `AppBar.title` is a `Widget?`, typically a `Text`, which the bar wraps in
`Semantics(header: true)` and a `DefaultTextStyle`
([`app_bar.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/material/app_bar.dart)). Our
`AppBar` has done the same since #1611. The list beside a detail was `AdaptiveScaffold`, in the package
`flutter_adaptive_scaffold`, discontinued in May 2025: its `body` and `secondaryBody` are `WidgetBuilder?`, one per
breakpoint, and `SlotLayout` calls only the builder of the breakpoint that is active
([`adaptive_scaffold.dart`](https://github.com/flutter/packages/blob/8f4745973c/packages/flutter_adaptive_scaffold/lib/src/adaptive_scaffold.dart),
[`slot_layout.dart`](https://github.com/flutter/packages/blob/8f4745973c/packages/flutter_adaptive_scaffold/lib/src/slot_layout.dart)).
It has one app bar over both panes and no title per pane, so an app that wants one writes a bar inside each body. Its
builders exist to build one branch, not to protect an instance: a `Widget` is a configuration, and one placed twice
gets two `Element`s, each with a `State` of its own.

**Blazor** has no list-detail component. Its content parameter is `RenderFragment`, a delegate that writes the content
where it is called ([`RenderFragment.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/RenderFragment.cs)),
so a component that renders a fragment in two places gets two copies with nothing said about it. That is the shape
this design takes: content placed more than once is a function, called once per place.

**.NET MAUI** has two. `FlyoutPage` takes pages, and a page's title is a string: setting `Flyout` to a page with none
throws ([`FlyoutPage.cs`](https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/FlyoutPage/FlyoutPage.cs)), and
content of the app's own goes through an attached property, `NavigationPage.TitleView`. `TwoPaneView` takes two `View`s
and changes the widths of the grid that holds them
([`TwoPaneView.cs`](https://github.com/dotnet/maui/blob/main/src/Controls/Foldable/src/TwoPaneView.cs)), because a view
is an instance with one parent: adding it to a second one logs "is already a child of". It costs the app the freedom to
draw the two shapes differently, and it has no title at all.

**What this does.** Our node is an instance, like MAUI's, and our two shapes are two trees, like a fragment rendered in
two places, so the title is a function the pane calls. An app writes `listTitle: () => "Inbox"` and gets the bar, the
heading and the style in both shapes: Flutter leaves the bars to the app, and MAUI needs a second property for anything
but a string. The cost is the `() =>`, which the panes beside it already ask for.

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

**The titles are `Func<VisualNode?>?`, called by each pane.** The component instance holds its state and the web retains
it by path, so what is placed in both shapes must be built once per position (see Prior art for why Flutter does not
meet the question). The title takes the panes' door rather than a new one. It may return no node, as
`TableView.CellBuilder` may: an item can have no subject, and the wide shape builds the detail's title with nothing
chosen, so `() => open?.Title` is the ordinary title, and it compiles with no nullable warning.

- Considered: `VisualNode?`, as #2086 was first written. Rejected because the one node is handed to both shapes, which
  `NoNodeIsReachableByTwoPaths` refuses on `Title = "Inbox"` alone (proposal.md).
- Considered: narrowing the guard to stateful nodes, so a shared `Text` passes. Rejected: a guard does not narrow so a
  design can pass, and a stateful title would still be mounted twice.

**A string reads through the lambda.** `() => "Inbox"` converts on the lambda's return through `VisualNode`'s implicit
conversion, which crosses to the twin's `VisualNode.fromString`, so each call returns a new `Text` on both sides. No
overload or conversion is added for the bare string: one shape, as the preview rule asks.

## Risks / Trade-offs

- [A call site that wrote `Title = "Inbox"` stops compiling] → CS0029 names the line, and the Upgrading page carries
  the migration under 0.3.0-preview.2.
- [A lambda whose value is a string, such as `() => _openId = null` over a `string?` field, converts to a title's
  builder] → the titles come after `onBack` in the constructor, so an `onBack` passed by position is still the way
  back. A `style` passed by position lands on `listTitle` and does not compile, since a `ListTheme` is no builder. With
  the titles before `onBack`, which this change first had, that `onBack` became the list's title in silence.
- [The detail's title is built with nothing chosen, for the wide shape's pane] → a constant title over the placeholder
  is drawn as it was. The doc comment and the migration say so, with `() => open?.Title` as the example.
- [A builder that returns the same instance each call defeats the rule] → the doc comments say each call must return
  a new tree, as `List` and `Detail` already do, and `NoNodeIsReachableByTwoPaths` fails on it in a test.
