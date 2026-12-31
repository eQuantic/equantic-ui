# A JSON node keeps its type and its members

Issues: #3330, #3331, #3399.

## Why

The browser holds a `JsonNode` as the JSON itself, and what .NET's node says beside the JSON was answered by JavaScript:

- a node made from an `int` was read as a `double` or a `byte`, where .NET throws;
- `node["constructor"]` found JavaScript's own member, and `node["__proto__"] = 5` added none;
- `a == b` of two nodes made from 5 was true, where .NET's are two nodes;
- a `JsonObject` counted `undefined` and could not be walked, and an array's text was `1,x`.

## Prior art

- **.NET** makes a node from a value as a `JsonValue<T>`, which answers a cast only for its own `T`, and one from JSON over the
  element it was read from, which answers any type that holds it. Measured on .NET 10, message by message.
- **Flutter** has no node: `jsonDecode` answers a `Map`, a `List` or a value, whose type Dart asks.
- **Blazor** runs .NET's own node in the browser.

A box for each node read out of the JSON would answer every row, and would cost each read of a page's JSON an object. So only a node
a page makes from a value is one, which is rare, and the JSON a server sends stays as it is.

## What changes

- `JsonNode n = 3` is a node of its own in the browser, with the name of the type it was made from.
- An indexer of a node goes through the runtime, which asks the JSON for a member of its own.
- The text of a node is .NET's, and a `JsonObject` counts and walks its members.
- The document writes a member called `__proto__` as a member. Its script is an object literal, where that name says what the object derives from,
  so a page that was loaded had lost the member and one a link led to had it.
- A comparison of two nodes that may hold a value is refused (EQ2004), and so is a `JsonObject` held as a dictionary.

## Impact

Breaking for a page that compares two nodes: it no longer builds, and the message says to compare what they hold.
