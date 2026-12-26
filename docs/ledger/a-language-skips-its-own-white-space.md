- **2026-12-26 · A language skips its own white space**: the code editor's JSON, XML and Python skipped whatever
  `char.IsWhiteSpace` accepts, which is C#'s set, so a line their own parsers refuse was coloured as right: with a
  no-break space before the colon a JSON string was still a key, and in Python, where pasted code brings one, a name
  before `(` was still a call. Each lexer asks for its own language's characters now, the four of RFC 8259 and of
  XML 1.0, and Python's, with form feed. C# and TypeScript keep `char.IsWhiteSpace`, measured against Roslyn and tsc,
  which add to it only characters of no width
  ([#3035](https://github.com/eQuantic/equantic-ui/issues/3035)).
