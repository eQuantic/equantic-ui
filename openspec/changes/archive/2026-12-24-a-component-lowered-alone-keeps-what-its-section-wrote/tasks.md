## 1. A rule is asked again of the new root (#2309)

- [x] 1.1 `writeByRule` writes by a rule and keeps it with every component whose root the element is, and `replay` asks the
  rules of the root a lowering alone makes, each in its place among the differences
- [x] 1.2 A direction, a sorted and a dragged item's Tab stop, a named list's and a named zone's group, every replaced style
  and a bookmark's class go through it

## 2. What leaves its section keeps what it says (#2821)

- [x] 2.1 `keepSectionValues`, asked of a layer before it leaves its place, and of an item for its copy
- [x] 2.2 The wrong forms fail: asked after the layer left, not asked, no direction, one direction for every section,
  and the `dir` attribute alone where the browser decided the direction

## 3. Proof, documentation and the suites

- [x] 3.1 Every place changed both ways, alone, through a component that shares its root, and with the change in the outer
  of the two: the DOM is a whole lowering's, and one component is lowered
- [x] 3.2 Each wrong form fails: the page lowered whole, the rule forgotten after one change, the difference done again
  beside the rule, the rule kept by the innermost component alone, a replaced style that is no rule, the rules asked
  after every difference, and a bookmark's class that is no rule
- [x] 3.3 In chromium and in firefox: text in a right-to-left section stays right to left, and an item that stops being a
  button is picked up by the pointer and by the keyboard, and a dialog closes in its section's direction
- [x] 3.4 Two ledger entries under `docs/ledger/`
- [x] 3.5 The runtime's whole suite here and the author's review of the whole diff, closed. The other suites are the pull
  request's CI
