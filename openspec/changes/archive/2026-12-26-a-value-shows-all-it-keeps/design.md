## Prior art

- **Flutter** has no wire between a server and a client. Where it saves a value to make it again,
  [`RestorableProperty`](https://api.flutter.dev/flutter/widgets/RestorableProperty-class.html), the property writes itself
  (`toPrimitives`) and reads itself back (`fromPrimitives`), and answers for the whole value. Nothing is lost unless its
  author leaves it out, and its author writes both halves.
- **Blazor** persists a prerendered component's state with System.Text.Json and its default settings
  ([prerendered state persistence](https://learn.microsoft.com/en-us/aspnet/core/blazor/state-management/prerendered-state-persistence)).
  The same `SheetValue` would come back `Empty`, whatever its kind: a struct with no public constructor is made by its zero, and
  its get-only properties stay as they are.
- **.NET MAUI** has no such boundary.
- **System.Text.Json** takes a value with a private setter or constructor only where the type opts in
  ([immutable types](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/immutability)).

Here the app writes neither half, so the type has to be one the browser can fill, and a test has to say when it is not.

## Decisions

- **The store is the property's own (`field`), with a private setter.** The browser writes each name of the wire through the
  twin's setter, and leaves alone a member that only has a getter, since most of those are computed. The alternative was an
  automatic `string Text { get; }`, whose `default` answers null where the type says there is none.
- **The setter keeps no characters as none.** The wire writes `""` for a number, whose text the browser's own value keeps as
  none. Taken as it is, a 5 that crossed would not equal a 5 made there.
- **The guard reads stores, not behaviour.** It asks of each what the browser asks: whether a public property is held as it is,
  or takes what it is given. A field of the author's own says neither, so the types that have one are listed with what brings
  it back: a setter that checks first, the colour token's converter, a constructor's stops, a twin that holds what the wire
  writes. Two are never loaded by a page: the scope one build opens, and a formula's function, which is code.
- **A value sent back to the server is not part of this.** It has a cause of its own, and an issue of its own.
