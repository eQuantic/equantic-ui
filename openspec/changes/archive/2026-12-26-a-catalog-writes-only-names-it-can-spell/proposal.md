## Why

The typed catalogs an app's files become, `Vectors` and `Fonts`, are generated C#. A file's name goes into a
`///` comment and, for a font, into a literal of each. The catalogs should write a name only where what is
written holds it whole.

## What Changes

- eqicon reads each file's name through one type, `WrittenPath`, which writes it as the text of a `///` line and as
  a C# string literal, and refuses a name it cannot write: one holding a control character, U+2028, U+2029, or a
  backslash that is not the system's own separator.
- A refused file gets no member of `Vectors` or `Fonts`, and the build says so on one line.
- Every line eqicon writes with a file's path stays one line.
- A vector drawing's name in its comment is written as text where it holds `&` or angle brackets.

An app that has such a file sees its member gone, and renames the file.

## Capabilities

### Modified Capabilities

- `vector-catalog`: which files have a member.
- `font-faces`: which files the font catalog carries.

## Impact

eqicon (`eQuantic.UI.Native.Build`), which both SDKs run. No public surface and no developer surface moves.
