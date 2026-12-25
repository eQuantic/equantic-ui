# Proposal

Closes #2770, a Bug under #2736.

## Why

A navigation moves the address first and brings the next page's data after. A layout that builds in between, because a
menu in it closes for example, already makes the next item's component, while the browser still holds the data of the
page before. That component stood where the last one had, so it was handed the last one's data, its constructor's
argument included, and kept it: with a stateful bar keyed by its item, the page at `/item/two` went on showing item one
until it was loaded again.

#2677 changed whose the data is: an element that did not take an entry is handed one only when it was loaded for what
the element is handed. That answers this case, and nothing held it. This change does.

## Prior art

The one #2677 read, for Flutter and for Blazor: a new key is a new element, with nothing of the one before it. No
mechanism is added here.

## What Changes

- **A component a layout creates while a navigation is on its way** shows its own defaults, and takes its data when the
  navigation brings it.
- **With no `Key`**, a stateless component a layout builds again is the one that stood there with a new argument, so it
  shows what was loaded for the last item beside the next one until its own arrives. It is #2677's rule for an argument
  the page changed, which nothing tells from this, and the wiki says to give such a component a `Key`.

## Capabilities

### Modified Capabilities

- `hydration-contract`: a component created during a navigation waits for its own data.
