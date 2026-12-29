# Tasks

## 1. Load, then build

- [x] 1.1 A component that loads waits at its position, and builds once it was asked (`MarkupHost`, `ServerDataRounds`)
- [x] 1.2 A bridge of an escape-hatch page leaves one unbuilt until what it loaded can be put back
- [x] 1.3 Past the bound, what waits is built with its defaults, on a request and for a navigation
- [x] 1.4 A navigation's payload is read off the last round's instances
- [x] 1.5 What handed a position a fresh instance during the rounds is gone, from the engine and its twin

## 2. Proof

- [x] 2.1 Tests on a request, a navigation and the component tester that count the builds, failing without the change
- [x] 2.2 A page its layout leaves out says no title, description or status it would have loaded
- [x] 2.3 A component that loads, in every node of the vocabulary that takes a node, is drawn as with its data from the start
- [x] 2.4 The page the issue describes, served by a site: its HTML shows the file, and it hydrates; failing without the change

## 3. Documentation

- [x] 3.1 `IServerPrefetch`, and what EQ2117 says to write
- [x] 3.2 The wiki in five languages, and Upgrading in the two it is written in
- [x] 3.3 The ledger's entry
