# Tasks

## 1. Measured on main

- [x] 1.1 Ten trees, each read on both targets on its own: nine fail on main. Photon misreads seven buttons and both
      dialogs, the harness six buttons

## 2. The fix

- [x] 2.1 Photon's `TextWithin` takes a named part's name and nothing under it, and nothing from what a reader passes over
- [x] 2.2 The harness's `TextOf` takes each child's `aria-label` or `alt` and nothing under it

## 3. Held

- [x] 3.1 `AControlNamedByItsContentReadsItsPicturesTests`: 10 of 10 with both readers fixed, and failing with each
      reader turned back alone
- [x] 3.2 The `Semantics` node, its factory and the wiki say a named part is read among the words that name
