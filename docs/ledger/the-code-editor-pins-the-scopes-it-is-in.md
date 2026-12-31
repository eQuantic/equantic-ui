- **2026-12-22 · The code editor says where you are in a long file**: the lines that open the scopes the top of the view is
  inside, the class and the method in it, stay over the code as it scrolls, and the end of a scope pushes its line away.
  They come from the symbols Go to symbol asks, by the line a name is on, since a fold in C# starts at the brace and a
  pinned `{` says nothing. `CodePinnedScopes` keeps the scopes as ranges that every edit moves, and a scroll only reads
  them. The lines are nodes in a `Pinned` inside the scroll view, with no height, so the wheel over them scrolls the code
  and the code stands where it did. What took care is what must not end up behind them: the caret going up is the
  browser's and Photon's to reveal, so `CodeSurface.ScrollPadding` came from Flutter's `EditableText.scrollPadding`, and
  the light bulb takes the view under the lines, and a list or a card leaves with a line that goes behind them. A real browser found that a press placed by a `Positioned`
  stood off its place by a line of text, which was its own repair ([#2763](https://github.com/eQuantic/equantic-ui/issues/2763)), and Photon that a
  wheel over wide code goes sideways first ([#2761](https://github.com/eQuantic/equantic-ui/issues/2761)). 200 seeded
  sessions of edits and scrolls pinned the same lines on both sides
  ([#1126](https://github.com/eQuantic/equantic-ui/issues/1126)). Proposed and archived through OpenSpec
  (`openspec/specs/code-pinned-scopes`).
