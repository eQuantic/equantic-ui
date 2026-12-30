- **2026-12-30 · A Guid keeps its type and its formats (#3339, #3382).** The browser holds a Guid as its text, and nothing said it was
  more: `id.ToString("N")` kept its hyphens, an `object` that held one was a `string`, and a dictionary of objects kept a Guid and its text
  under one key. It goes in the box a char goes in now, which knows the formats .NET writes one in.
