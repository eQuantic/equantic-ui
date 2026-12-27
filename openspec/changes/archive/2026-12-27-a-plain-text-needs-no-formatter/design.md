# Design

## Prior art

- **Flutter** writes `'$count'` as `count.toString()`, and a number formatter is a class of the `intl` package an app imports when it
  wants one (`NumberFormat.currency()`). The plain text and the format are two libraries.
- **Blazor** and **.NET MAUI** run .NET, where `$"{count}"` calls `ISpanFormattable.TryFormat` with an empty format: one method that
  reads the format first and leaves for the digits at once. The code of the pictures is in the assembly all the same, since .NET
  ships it whole.

We take Flutter's split, with .NET's text: what `intl` has no word on, the culture's minus sign on a plain `-5`, is .NET's, and stays.

## Decisions

### 1. The compiler decides, because it knows

Whether a format is given is in the syntax. A helper that looked at a `null` format could not leave the formatter out of the module it is in.

A format held in a variable that turns out to be null is `format`'s, which hands it to the same plain text, so the two never differ.

### 2. A float's and a double's own digits are plain text too

The plan of #2339 left them to the formatter. Their shortest digits and .NET's notation (`1E+21`) are 90 lines that import nothing
(`utils/real-text.ts`), so the plain text writes every number, and what is left to the formatter is what a format asks for. A decimal
answers for itself, from its own module, as it does since #3044.

### 3. An alignment is not a format

`{name,5}` pads a text. It went through the formatter only because the formatter held the padding, which is a function of its own now.
