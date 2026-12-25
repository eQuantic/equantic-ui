# Proposal

Closes #2623, a Bug.

## Why

The property panel answers what a construction says, and leaves out every parameter whose type is a node: a child is
structure, and a text box over a subtree invites replacing a screen with a typo. A component's contents became nodes so
that an app can put anything there, and a string converts to one, which is how most of them are written. The rule read
the declared type alone, so `Button("Add", onPressed: Add)` answered `variant`, `size` and `onPressed`, and not `"Add"`.
The label of a button, the most ordinary edit there is, could neither be seen nor changed in the panel.

## What Changes

- **A content written as a string is a property**, of type `string`, with what the file writes as its value. It holds for
  every expression whose own type is a string (a literal, an interpolation, a constant, a choice between two strings) and
  wherever a content is written: an argument, a member of an initializer, a member of a value the call carries.
- **What builds a node stays out**, as before, a choice between a string and a node included.
- **A content that is not written stays out.** The declared type says "a node", for a button's label and for a box's child
  alike, and nothing there says which one the author would write as a word.
- A property's options are asked with the type it is answered as, so an `IPropertyOptions` a host registered for strings
  reaches a content written as one.

## Impact

- `src/eQuantic.UI.Design/DesignSession.cs`: one rule, `EditedAs`, asked by the three places that list properties.
- `setProperty` changes nothing: it already wrote an argument by its name, whatever its type.
- `openspec/specs/design-engine`
- `extensions/vscode/src/preview.ts`: the panel draws a string property as a text box and reads the literal with
  `JSON.parse`, which throws on an escape only C# has (`\'`, `\U0001F600`) and left the panel without one property. A
  label is where those are written, so such a literal is edited as the C# it is, and `verify-webview.mjs` holds it.
