# A value crosses without what its twin computes

## Why

The server writes every public property of a value it sends to the browser, the computed ones included. The
browser rebuilds the value on its twin, whose getter computes such a property from the members that did arrive, so
`adoptMember` skips what the wire brought for it. On the benchmark's `/grid`, each of the 1,000 rows carries `total`,
which `Total => Qty * Price` computes again: 1,000 numbers downloaded to be thrown away.

It was split from #2293, whose half is the table's cells.

## What Changes

- A member the twin computes is left out of what the server writes, wherever the browser rebuilds the value on that
  twin: a page's state, a Server Action's result and a topic's payload.
- Wherever the browser reads the value as the JSON it arrived as, it keeps every member: a value held as `object`,
  one inside a plain class, one of a package's type, one in a pair or in a dictionary the browser has no class of, one a
  generic component declares by its own type parameter.
- eqc writes which members those are beside the bundle, from the twins it wrote. A server with no such file writes
  everything, as today.

- A derived record's twin reads its base's members back as their types too: a `long`, a `decimal`, a date or a record
  declared on the base arrived as the text the wire carries it in (#2980).

## Capabilities

### Modified Capabilities

- `hydration-contract`: what a value brings with it when it crosses.

## Impact

- `src/eQuantic.UI.Compiler`: the build says what each twin computes and writes the file, and a derived twin's map names
  its base's members.
- `src/eQuantic.UI.Server`: the three writers choose, by the value's declared type, between the wire as it is and the
  wire without those members.
- Nothing an app writes changes. A client that is not the browser and reads a topic's stream or an action's answer
  loses the computed members of the app's own records.
