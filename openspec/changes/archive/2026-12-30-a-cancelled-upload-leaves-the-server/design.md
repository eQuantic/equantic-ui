## Prior art

**Flutter** has no upload of its own. The nearest first-party shape is Firebase Storage's `Task`, which `UploadTask`
extends. It implements `Future<TaskSnapshot>`, and its documentation says to await the task itself when the events on the
way do not matter. A cancel and a failure end that future with an error, so a page that awaits one writes a `try` around
an answer the person gave on purpose. Its pause does not end the future.

**Blazor** has no resumable upload: `IBrowserFile.OpenReadStream` is read inside the circuit or the page, and the read is
what the page awaits. **.NET MAUI** has none either: an app writes the transport with `HttpClient`, whose call is awaited.
.NET's own shape for awaiting something that goes on by itself is `Process.WaitForExitAsync(CancellationToken)`: the token
ends the wait and leaves the process alone, and a process that has exited answers whatever the token says.

**tus-js-client**, the protocol's reference client, asks again for a termination over the same `retryDelays` as a part, for
the same answers (a 409, a 423, a 5xx, no answer). Its `abort` aborts a creation in flight as any request, and what the
server made of it is left to expire. **tusd**, the reference server, lets a request that wants a lock ask the holder to
let it go, so a termination does not wait for the part it follows.

## Decisions

- **The wait answers, and does not throw, when the upload ends without a file.** An upload already says how it ended, in
  `State`, `Error` and `Refusal`, and a cancel is the person's own answer, as null from `PickFileAsync` is. Firebase's
  error on a cancel is what this does differently. Only the token throws, as everywhere in .NET.
- **The wait is a method with a token, named as `Process.WaitForExitAsync` is**, and not a property such as `Completion`:
  a component that goes away ends its waits with a token, and `Task.WaitAsync` is not in the browser's vocabulary.
- **`Task` and not `ValueTask`**: several uploads are awaited together with `Task.WhenAll`, and one may be awaited twice.
- **It is written in the base class**, over `State`, `Result` and `Subscribe`, and mirrored by the twin over the same three.
- **The browser asks again, rather than the server letting the lock go.** The lock is held until the part's body ends or
  its connection is seen to be gone. tusd's way needs a lock that tells its holder, and that holder is on another instance
  whenever a balancer is in front, where today's lock says nothing at all. Asking again covers the instance, the balancer
  and a server that is restarting with the one rule the client already has.
- **A creation is let end, rather than aborted and looked for later.** Its answer is the only name of what the server made.
  It carries no body, so what is let go on is a few hundred bytes. It is let go on for ten seconds, counted from the
  pause or the cancel: a connection that dropped without closing answers nothing and fails nothing for minutes, and the
  upload would keep its turn that long, the only one there is before a visitor's first answer.

## Risks / Trade-offs

- An upload paused or cancelled during its creation keeps its turn until the server answers it, or for ten seconds. The next file starts that
  much later, and until the first answer it must: the cookie that names a visitor's browser comes with it.
- A creation answered after its ten seconds is heard by nobody, and what the server made stays until it expires.
- Past nineteen seconds of a busy server, or when the page is closed before the removal is answered, the upload stays until
  it expires, as every upload nobody removes does.
