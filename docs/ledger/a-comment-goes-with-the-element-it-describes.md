- **2026-12-24 · A comment goes with the element it describes, in the visual editor**: removing a child took the text up
  to the next one, and C# hangs the comment that ends a line on the comma and the one above an element on that element, so
  the next child's comment went and the removed child's own stayed, over whatever came next. A move to another container
  took the same bite, and a move within a list left every comment with the place. A list as the file writes it is one
  class of the design engine now (`WrittenList`), and every edit asks it what goes with an element: the lines directly
  above it, one beside it, and the one that ends its line. A comment a blank line sets apart, one a shared line has and
  one on the bracket's line stay, and a directive is never taken. An edit's new lines end as the file's do, where they
  were always `\n` ([#2831](https://github.com/eQuantic/equantic-ui/issues/2831)). Dart's analysis server settles the same
  question the same way for a removal, and its move leaves the comments behind. Proposed and archived through OpenSpec
  (`openspec/specs/design-engine`).
