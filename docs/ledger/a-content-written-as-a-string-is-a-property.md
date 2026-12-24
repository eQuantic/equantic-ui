- **2026-12-24 · The property panel shows a content written as a string**: the design engine's `inspect` left out every
  parameter declared as a node, so `Button("Add")` answered its variant, its size and its handler, and not its label.
  Contents became nodes so that an app can put anything there, and most are still written as a string, which C# converts.
  What is written decides now: an expression whose own type is a string is a property of type `string`, in an argument, in
  an initializer and in a value the call carries, and what builds a node, or is not written, stays on the canvas
  ([#2623](https://github.com/eQuantic/equantic-ui/issues/2623)). The VS Code
  panel read such a literal with `JSON.parse`, which throws on an escape only C# has, so a label with one would have
  emptied it: it is edited as C# there. Proposed and archived through OpenSpec
  (`openspec/specs/design-engine`).
