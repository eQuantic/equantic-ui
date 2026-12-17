- **2026-12-15 · The keyed-list guard counts the element engine's comparisons, on both engines**: a Bug under #2069
  ([#2072](https://github.com/eQuantic/equantic-ui/issues/2072)). #1505's guard against a keyed list replaced at n²
  cost timed its .NET half, the best of three replacements over the best of three builds under 20, and a ratio of two
  wall-clock times answers to the machine's load. The owner now counts every comparison it makes of an old node with a
  new one, `BuildOwner.Comparisons`, through the one method every match goes through. Both halves read it: 2,000 keyed
  members replaced, every key changed or every key kept with a member of another type, grow the count by at least 1,
  or 2,001 when the keys are kept, and never by more than 2,001. With #1505's walk put back, the count is 4,000,001 and
  4,002,001, and both halves fail. The transpiled half no longer replaces `Element.canUpdate` from its script. Proposed
  and archived through OpenSpec (`openspec/specs/element-tree`).
