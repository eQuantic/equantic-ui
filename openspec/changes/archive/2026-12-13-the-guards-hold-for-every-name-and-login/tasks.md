# Tasks

## 1. Commit messages

- [x] 1.1 A fixture whose co-authorship line names a model with an n in it. Verify: with `[^\n]*` the self-test fails on it ("should be refused and matched nothing"); with `[^@]*` it passes, and a human co-author with an n in the name is still accepted

## 2. The owner's approvals

- [x] 2.1 Compare logins with `IN`. Verify: with jq, `edgar`, `equantic` and `web` are refused and `edgarmesquita`, `equantictech` and `web-flow` accepted; `inside()` accepted `edgar` and `web`
- [x] 2.2 Read the approvals already given with `--paginate`, and approve through the API with `commit_id` pinned to `HEAD_SHA`

## 3. Creating an issue

- [x] 3.1 `board.gql` takes `tries`; `new-issue.py` sends `createIssue` with `tries=1`. Verify: `scripts/new_issue_test.py` asserts one try for the creation and three for a read against a gh that never answers; on main's code both fail
- [x] 3.2 An answer that is not JSON is a server error, retried. Verify: a gh that answers a gateway's HTML is tried three times; on main's code it raised JSONDecodeError at the first

## 4. Documentation

- [x] 4.1 One ledger entry, as a file of its own under docs/ledger/, citing #2325
