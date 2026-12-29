## Context

The editor's sessions ask providers through the engine's contracts: a document, a position, and a `CancellationToken` that the next
key cancels. `CSharpFile` answers seven of those contracts where .NET runs. What is missing is an object that answers them in a
browser by asking a server that has one that can.

When #2937 was written a server action could not be cancelled by who called it. Since #3013 it can, and the server's token follows
the page's. What a server action still does not give an editor is everything around the question: the text, the list, the entry,
the memory and the limits.

## Prior art

- **Flutter** has no code editor. DartPad, its playground, runs Dart's analysis server in a worker beside the page and speaks the
  Language Server Protocol to it (`dartpad_editor/lib/src/lsp/language_server_client.dart`). Nothing crosses a network. Roslyn
  would need WebAssembly, which this SDK does not ship.
- **Blazor** has none either. What it has is the question of what a server keeps for a page, and its answer is a bound and a time:
  `CircuitOptions` keeps at most 100 disconnected circuits, for three minutes. QuickGrid's `GridItemsProviderRequest` hands the
  provider a `CancellationToken` that a newer request cancels. **.NET MAUI** runs where .NET does and asks nobody.
- **MirrorSharp**, the .NET editor behind SharpLab, holds a WebSocket for each editor. An edit is `start:length:cursor:reason:text`,
  the server keeps the text, the caret and the open list, and commands run one after another. When the socket opens again the page
  sends the whole text. The whole list is sent when it opens, and the page filters it. Each connection has a workspace of its own.
- **The Language Server Protocol** numbers each version of a document, sends the ranges that changed, cancels a request by its id,
  and lets a list say it is incomplete, to be asked again as the word grows.

Taken from them: the edits and not the text (all three), the version (LSP), the incomplete list (LSP), the bound and the time
(Blazor). Done differently: no connection is held open, the editor says what it wants to know instead of the server guessing it from
the keys, and a newer question ends the older one's work instead of waiting behind it.

## What was measured

Over `eQuantic.UI.Code.CSharp` as it stands, .NET 10, a Mac with other builds running:

| A list | Entries | JSON | Compressed |
|---|---|---|---|
| A word of one letter | 547 | 202 KB | 8.0 KB |
| Its first 50 | 50 | 18 KB | 1.1 KB |
| After a dot, on a `string` | 118 | 49 KB | 2.1 KB |

| What a server keeps, after one question each | Memory |
|---|---|
| Ten projects with one file | 173 MB |
| One project with ten files | 15.5 MB |

The references are what weighs. A project for each person is not affordable, and one for all of them would let each read what the
others type.

## Decisions

**A question is a request.** `POST /api/_equantic/code`, JSON, one for each question. It passes wherever the app's server actions
pass, a proxy and a load balancer included. The user's cookie travels with each one, so a person signed out is refused at the next
key, and not when a socket ends. Aborting it is the cancellation, which ASP.NET Core already tells the endpoint
(`RequestAborted`). A WebSocket saves the headers and costs an ordering, a reconnection, an authorization that is decided once, and
a server the page must come back to.

**The text is a revision, and a question says which.** The page numbers each text it asks about. A question carries the revision it
is about, the last one the server is known to hold, and the lines that differ between them, found from both ends as
`DocumentChange` finds them. The server keeps the last few revisions of an editor, so two questions about one key (a list and a
signature) each say the same edit and the second finds it done. Lines are shared between documents, so a revision kept costs its
edit.

**A server that lost the text says so, once.** It answers 409 with the last revision it holds, or none, and the page asks again from
there. An instance restarted, an editor let go of after a rest, and a second instance behind a balancer are the same case, and none
of them is an error a person sees. The page says how many lines and characters the text has, and a result that differs is a lost
text too: a wrong place is worse than a second question.

**The list is cut where it is made.** The endpoint matches each entry against the word with the engine's own `CodeFuzzyMatch`, the
one the page would use, and sends the best `MaxItems`. All of them fit: the answer is complete, and the rest of the word asks
nothing. More matched: it is incomplete, and the editor asks again at the next letter, as it does for any provider that says so. A
second letter usually settles it.

**An entry is known by its place in a list.** The page keeps which list and which index each entry came from, beside the entry and
not in it, and resolving sends the two. The server keeps the list of the last question. An entry of a list it let go of resolves to
itself, with no documentation, which the contract allows.

**One object, asked through the contracts it has.** `Serve` takes `Func<CodeServerEditor, object>`. The endpoint asks it as
`ICodeCompletionProvider`, `ICodeHoverProvider` and the others, and an object without a contract has nothing to say to that
question. `IServedCode` in the page has them all. A table of kinds, one entry for each contract, is the only place either side lists
them, and a test holds the two tables to each other and to the contracts `CSharpFile` has.

**A project for each editor, that costs its own files.** `CSharpProject.Fork()` starts from the immutable solution the other holds:
the references, the settings and the files as they stand. What is typed in one is in no other. `Serve` calls the app's function once
for each editor that asks, and lets go of the object, disposed when it is disposable, when the editor is forgotten.

**An editor belongs to who opened it.** Its id is 128 random bits from the browser, and the server keeps it beside the user who
asked first. The same id from another user is an editor the server does not know. A completion says words of the text it is about,
so an id alone must not open one.

**Who may ask is said, or the app does not start.** `rule` takes `AllowAnonymous()`, `RequireAuthorization(policies)`, as a topic of
the server's events does, and saying neither throws at startup. The request is refused when it comes from another site, by the same
check a server action has.

**What it may cost is bounded, with a default for each.** `Eq:CodeServer`: `MaxEditors` (200, the longest idle let go of first),
`IdleTimeout` (five minutes), `MaxDocumentLength` (1,000,000 characters, 413 past it), `MaxItems` (50), `QuestionTimeout` (ten
seconds) and `MaxConcurrentQuestions` (twice the processors, 429 past it, which the page takes for no answer). A rate for each
client is .NET's own limiter, through `ConfigureEndpoints`, as for the server's events.

**Refused is said once.** A 401, a 403 or a 404 stops the page from asking until it is loaded again, and reaches the session's
`Failed` and the console once. A person who types would otherwise refuse themselves at every key.

**The capability, and not a class to build.** `ICodeServer` comes from the context, as `IUploads` and `IServerEvents` do. It is null
where there is no server to ask, on Photon and while the server renders, and an editor with no provider still completes from its
words.

## What it does not do

- It sends nothing before the first question. Opening is free, and a page that opens an editor nobody types in costs the server
  nothing.
- It runs no code of the text. Roslyn's services read it, and no analyzer or source generator of the project runs.

## Risks

- A served project is readable by whoever may ask: its names, its signatures and its documentation. The wiki's page says so beside
  the rule.
- A round trip for each letter of a word whose list is incomplete. Task 4 measures the time from a key to its list in a browser,
  with a network's delay, and `MaxItems` moves if the number says so.
