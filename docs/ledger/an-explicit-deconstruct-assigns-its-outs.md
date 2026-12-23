- **2026-12-21 · Outs and generic groups the browser never saw**: `pair.Deconstruct(out var a, out var b)` over a record
  named a method the record's twin does not have, since the C# compiler writes it, or the record's own overload of the
  name, and left the variables with no value. It reads the record's members now, as `var (a, b) = pair` does. Measuring it
  found the wider half: a method of the SDK's with outs, called from an app (`SheetReference.TryParse`,
  `CodeDocument.Replace`), answered the object its twin hands back, always true, with nothing assigned.
  And an out or a ref into a field of a struct or of a tuple changed every name that shared the value: the variable
  takes its own copy first ([#2561](https://github.com/eQuantic/equantic-ui/issues/2561)). And a generic method's group written bare,
  `Func<int, int> pick = Pick<int>`, was read as a type's name and written `Pick`, which no module declares: it is the
  group its plain name is ([#2563](https://github.com/eQuantic/equantic-ui/issues/2563)).
