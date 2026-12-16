# Proposal

Closes #2325, a Bug under #160.

## Why

Four guards of the working agreement let through what they exist to stop. The secondary review of
eQuantic/equantic-os#25, which ported them from here, found them, and each was measured here:

- `scripts/check-commit-messages.sh` accepts a co-authorship line that names an assistant when the
  name holds an n: in `NAMED`, `[^\n]` inside a POSIX bracket means "not a backslash and not an n".
  Measured: a line naming a Sonnet model with the noreply address passes the guard.
- `.github/workflows/approve-owner-pull-requests.yml` compares logins with jq's `inside()`, which
  matches strings by substring: `edgar`, `equantic` or `web` count as the owner's account.
- The same workflow approves with `gh pr review --approve`, which approves the head current when the
  call lands, not the head the check read: a commit pushed in between is approved unchecked.
- `scripts/new-issue.py` sends `createIssue` through `board.gql`'s three tries, and a request that
  timed out may have created the issue, so a retry makes a second one. Beside it, `gql` could not read
  a gateway's HTML answer, so the retry meant for it never ran.

## What Changes

- `NAMED` takes `[^@]*` where it had `[^\n]*`, and the self-test gains a fixture naming a model whose
  name holds an n.
- The workflow compares whole logins with `IN`, reads the approvals already given across every page,
  and approves through the API with `commit_id` pinned to the head it checked.
- `board.gql` takes `tries`, three by default; `new-issue.py` sends `createIssue` once. An answer that
  is not JSON is taken as a server error and retried.

Nothing changes for a developer using the SDK; the working agreement's behaviour is the one already
written, now held.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: each fix restores what the `working-agreement` spec already requires, so this change sets
`skip_specs`.)

## Impact

- **Scripts**: `scripts/check-commit-messages.sh`, `scripts/new-issue.py`, `scripts/roadmap_board.py`,
  and their tests (`--self-test`, `scripts/new_issue_test.py`).
- **CI**: `.github/workflows/approve-owner-pull-requests.yml`, which runs from `main` once this merges.
- **Public surface**: none. The developer surface does not move.
