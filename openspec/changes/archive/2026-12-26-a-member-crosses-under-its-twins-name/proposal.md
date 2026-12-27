# Proposal

Closes #2988 and #2990.

## Why

- **A member whose name starts with two capitals is `undefined` in the browser.** `ID`, `SKU` and `URLPrice` left the server
  as `id`, `sku` and `urlPrice`, `System.Text.Json`'s camel case, and their twins read `iD`, `sKU` and `uRLPrice`, eqc's. A
  `long` or a `decimal` was not revived either, since the map that revives it is written under the twin's names. The page
  the server drew was right, and changed as the browser took over.
- **So is one an app names for its own JSON.** `[JsonPropertyName("sku_code")]` says what the app's API calls a member,
  and the wire took the name too, which no twin reads.
- **A member `[JsonExtensionData]` marks left what is not JSON.** The wire's converter wrote its entries as an array in the
  middle of an object, `{"qty":2,[["x",1]]}`, and the browser could parse none of it.

## What Changes

- **Breaking.** On the wire a member is called what its twin is called, by the one rule eqc and the server share. A client
  written by hand that reads a Server Action's answer reads `iD` where it read `id`.
- A member and the one it overrides or hides cross as one, the value's own, and two only a case apart as two. An action's
  argument with two such members, which was refused, is read letter for letter.
- What `[JsonExtensionData]` marks crosses as a member of its own.
- An app's own JSON keeps its names. With `EqJson.Configure`, extension data in it is written as .NET writes it.

## Impact

- `eQuantic.UI.Server` (`MemberNames`, `ExtensionData`, `CaseApartArgumentConverter`, `EqJson`, `ServerActionsEndpoint`),
  `eQuantic.UI.Compiler` (`JsonContract`, `OwnState`, `HydrationSpec`, `WireMember`), the runtime's `twin-json.ts`.
- `openspec/specs/hydration-contract`, `openspec/specs/transpiler-records`.
