## MODIFIED Requirements

### Requirement: The board shows the agents working now

The board SHALL show an agent as working on a delivery when its `agent-<id>.meta.json` carries no
`finished`, its session is in Claude Code's session registry with a live process, and its id is in
the delivery's state or its transcript's last `gitBranch` is the delivery's branch. What it is doing
SHALL be the last tool its transcript records. A file that tool was given SHALL be shown by its path in
the delivery's worktree, whether the path it was given is the worktree's real one or goes through a
symbolic link, and by its whole path when it is outside the worktree. A link in the worktree SHALL keep
the name it has there.

#### Scenario: A session that ended

- **WHEN** an agent's meta has no `finished` and no running process holds its session
- **THEN** the board shows it working on no delivery

#### Scenario: One session, two branches

- **WHEN** a live session holds two deliveries on two branches, and an agent of it that neither state names works on the second branch
- **THEN** it is shown under the second delivery only

#### Scenario: What it is doing

- **WHEN** a working agent's transcript ends with a `Bash` tool use described as `Run the reader's self-test`, after a line longer than 256 KiB
- **THEN** the board shows `Bash: Run the reader's self-test`, its context as the last usage's sum, and the time since its first record

#### Scenario: A repository opened through a link

- **WHEN** the worktree is `/private/var/two`, `/var` is a link to `/private/var`, and an agent reads `/var/two/src/a.py`
- **THEN** the board shows `Read: src/a.py`

#### Scenario: A file outside the worktree

- **WHEN** an agent of the same delivery reads `/var/two-more/a.py`
- **THEN** the board shows that whole path
