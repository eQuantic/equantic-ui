- **2026-12-30 · A loop over numbers runs in the browser as fast as one written by hand**: the C# of an engine's sound took 2.7 to
  3.9 times the JavaScript by hand, for the shape of what eqc wrote and not for what the loop does (found by
  [#3213](https://github.com/eQuantic/equantic-ui/issues/3213), fixed by
  [#3249](https://github.com/eQuantic/equantic-ui/issues/3249)). `array[i] += v` made and called a function for each element and is
  now a constant of a block. A field of a number was declared with no value, so Chrome stored an object for each number, and is
  declared with the value it starts at. A run of shifts and xors on a `uint` settled at each step and settles once, at its end. An
  element of an array of numbers has its position checked where the write stands. The sound now takes 1.00 times the hand's in
  Chrome, 1.09 in Firefox and 1.15 in WebKit, and most of what is left in Firefox is C#'s check of a position, which the hand does
  not make. No answer changed: the conformance suite runs every shape on both sides. The review found two that did before the pull
  request opened, a number left unsettled through `Next().Seed = …` and a null array refused in the engine's words. Two of the
  suite's own cases proved nothing at first, since their seed gave a number whose top bit was clear, and the wrong change they were
  written for passed them. Proposed and archived through OpenSpec (`openspec/specs/transpiler-statements`,
  `openspec/specs/transpiler-classes`, `openspec/specs/transpiler-expressions`).
