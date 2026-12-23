# Proposal

Closes #2731, a Bug.

## Why

A Server Action whose request body never arrived whole was answered `413 Request payload too large.`, and the log said
the body had exceeded the limit. In the case that showed it, a run of the benchmarks, the body was 251 bytes and the
limit 1 MB. Kestrel throws one exception for everything it refuses while a body is read, a body that ends early among
them, and says which in the exception's status. The endpoint caught the type and never read the status, so whoever read
the log looked for a large payload, and there was none.

The two requests that bind and release a topic of a page's events caught the same type and answered 400 to all of it. For
them the wrong answer is the other one: a body past their 8 KB that announces no length was answered 400, where the wiki
says 413. And where Kestrel's limit cannot be written, because a middleware read the body first, or is absent, nothing
held it to the 8 KB at all.

## What Changes

- **A Server Action's body past the limit** is answered 413 and logged as that, as before, whether Kestrel or the
  endpoint's own reading refuses it.
- **A body the server could not read whole** is answered with the status the server gives it: 400 for one cut short, 408
  for one that came too slowly. When a request that announced its length is cut short, the log says that the body ended
  before that many bytes. For the rest it says what the server said. Neither line names the limit. It does not say how
  many bytes came: Kestrel hands nothing of what arrives together with the end of the connection to whoever is reading,
  so a count taken there says 0 for a body that lost its last byte.
- **A topic's bind and release** answer with the same status, 413 for a body past their 8 KB, and read the body through
  the cap in every case, as an action's is.

## Prior art

ASP.NET Core's minimal APIs catch the same exception around the body they read and answer with its `StatusCode`, for the
same reason: the exception carries the answer.

## Impact

- `src/eQuantic.UI.Server/ServerActionsEndpoint.cs`, `ServerEvents/ServerEventsEndpoints.cs`, `BoundedReadStream.cs`
- `openspec/specs/server-actions`, `openspec/specs/server-events`
- No API, no setting and no wiki page changes: Security and Server Events already say what a body past the limit is
  answered, which was not true of a topic's.
