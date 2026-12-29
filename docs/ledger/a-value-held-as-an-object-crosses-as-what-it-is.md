- **2026-12-29 · A value held as an `object` crosses with what it is** (#3165): JSON holds no type, so what a page's state, a Server Action's answer or a topic's payload held in a
  member declared `object`, `IComparable` or by a generic component's own type parameter arrived as bare data: a `long` and a `DateOnly` as texts, an enum's
  member as its name, a pair as an array whose `Key` was `undefined`, a record with no class. The server writes the type beside such a value
  (`{ "$held": "System.DateOnly", "value": "2026-12-31" }`), and the browser makes of it what boxing the value there makes. A name crosses only where it is one of
  .NET's own values or a type the component's own code names, which eqc lists in `held-types.json`: any other stays on the server, the member is left out and the
  log says so. What a visitor typed is always inside a mark, so a dictionary whose key is `$held` is a dictionary. EQ2026 refuses at build a stream, a function or a
  `[ServerOnly]` type put in such a member. `ActionTypes.Values` is the one list of .NET's own values, for an action's arguments and for a held value.
