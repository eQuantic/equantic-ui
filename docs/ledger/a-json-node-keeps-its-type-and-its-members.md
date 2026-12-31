- **2026-12-31 · A JSON node keeps its type and its members (#3330, #3331, #3399).** The browser holds a `JsonNode` as the JSON itself, and
  JavaScript answered for the rest: a node made from an `int` was read as a `double`, `node["constructor"]` found a function, a
  `JsonObject` counted `undefined` and an array's text was `1,x`. A node a page makes from a value now keeps its type, a member is
  asked of the JSON alone, and the text is .NET's. Two nodes compared fail the build, since the JSON does not say whether they are one.
