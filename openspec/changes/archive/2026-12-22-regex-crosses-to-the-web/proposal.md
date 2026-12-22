## Why

Closes #1131, a feature of the epic #157 (one vocabulary, one door per node), and the code editor's find with
regular expressions (#1120) waits for it.

`System.Text.RegularExpressions` does not cross. The build refuses most of it (EQ1004, EQ2004), and four members
pass the build and fail in the browser: the instance `IsMatch(string, int)`, the static `IsMatch(string, string)`
and the two collections' `Count`. JavaScript's engine cannot simply stand in: over 30 measured cases no setting of
either engine agrees with the other (Unicode `\w`, `\d` and `\s`, the carriage return, the anchors only .NET has,
the `u` flag, the culture's case).

## What Changes

- A client component, and anything a page reaches, may use `Regex`, `Match`, `Group`, `MatchCollection` and
  `GroupCollection`, and the answers are .NET's on both targets: the twin reads a pattern as .NET reads it and
  writes the JavaScript `RegExp` that matches the same.
- What the browser's engine cannot match as .NET does is refused when the pattern is built, with a
  `NotSupportedException` naming it, never matched differently: `RightToLeft`, `\G`, a conditional, a balancing
  group, a Unicode block by name, a group name or number two groups share, a backreference under `IgnoreCase` or
  to a group that may not have matched, a capture a loop may leave unset, and a loop whose body may match
  nothing. A pattern .NET cannot parse throws the `RegexParseException` .NET throws, at its offset, and
  `NonBacktracking` over a lookaround, an atomic group or a backreference throws what .NET throws.
- A page that never uses a regex downloads none of it: the twin is a module of the runtime's set of its own, which a
  page imports where it reaches it, and the core grows by 592 bytes gzip.
- `Group.Captures` and `Match.Captures`, the span members (`EnumerateMatches`, `IsMatch(ReadOnlySpan<char>)`) and
  `[GeneratedRegex]` stay refused by the build, each with its diagnostic.

## Capabilities

### New Capabilities

- `runtime-regex`: what a regular expression answers in the browser, and what is refused.

### Modified Capabilities

(none)

## Impact

- **eqc**: a strategy maps the constructors, the statics and the members to the runtime's twin, which the module
  imports through the runtime's manifest, and the BCL audit probes the five types.
- **The runtime**: a translator from .NET's pattern syntax to `RegExp` and the twins of the five types, in
  `utils/regex.ts`, and a list of the hand-written modules that are an entry of the runtime's set of their own
  (`standalone-modules.ts`), which `eqc runtime-set` builds an entry from and the core never reaches.
- **The public surface and the developer surface** do not move: what changes is which C# crosses.
