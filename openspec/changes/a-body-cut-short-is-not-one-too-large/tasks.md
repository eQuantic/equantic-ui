# Tasks

## 1. The answers

- [x] 1.1 A Server Action's body past the limit keeps its 413 and its log line; any other body the server refuses takes
  the status the server gives it, and a log line of its own
- [x] 1.2 A topic's bind and release answer with that status, and read their body through the cap

## 2. Proof

- [x] 2.1 On a real Kestrel, over a socket: a body shorter than the length it announces, a chunked one that never ends,
  one that comes too slowly, one past the limit, and the first and the last for a topic
- [x] 2.2 A topic's body past the cap where the server has no limit of its own to write
- [x] 2.3 The tests against the endpoints as they were, and against the most plausible wrong versions

## 3. Documentation

- [x] 3.1 One entry under `docs/ledger/`
