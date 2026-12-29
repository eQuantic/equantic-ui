# Proposal

Closes #3280 and #3312, two Bugs.

## Why

`Console.WriteLine("{0} of {1}", done, total)` prints `{0} of {1} 3 7` in the browser. The call became `console.log` with its
arguments handed on one by one, so a format was printed with its holes, an alignment and a specifier with it. A value alone was
shown as JavaScript holds it: `true` for `True`, a date and a decimal as the objects they are there, a null as `null`.

## What Changes

- **The overloads that take a format go through `string.Format`'s one lowering**, with its diagnostics, and its refusal of a
  format that asks for a value the call does not pass. A null array of values writes each hole as nothing, as .NET's console does.
- **A format is read by .NET's grammar**, in the runtime's one reader of it. A hole written with a space (`{0, -5}`) was text, and a
  malformed format was printed as it was, where .NET throws a `FormatException` that says where it stopped.
- **The overloads that take one value print its text**, by the conversion a concatenation uses. A value typed as a list prints its
  type's name, as in .NET, and no longer the list.
- **An exception goes as it is**, or as the text its class writes of its own. .NET prints its stack too, which the browser's tools
  show of the exception itself.
- **The array of chars, a part of one and a span print their chars**, and a line of nothing is a line.
- `WriteLine(…)` through a `using static System.Console;` is the same call. The requirement of `using static` still said that a bare
  spelling was refused where the qualified one translates, which stopped being true with #556.
- **A conditional or a switch whose arms share no type is written as the object it is handed as** by every call that writes a text:
  a `StringBuilder`'s `Append`, a concatenation and `Convert.ToString` with a culture wrote `true` for `True`.
- **A null of a class of the app's that C#'s flow does not see is no text**, as a null text already was: an array's place nothing
  filled was written `null`.

The browser's console has no line that is left open, so each `Console.Write` is still a line of its own there.

## Impact

- Affected specs: `transpiler-bcl`.
- Affected code: `ConsoleStrategy`, `StringConversion`, `StringStaticStrategy`, and the runtime's `format`, `exceptions` and `list`.
