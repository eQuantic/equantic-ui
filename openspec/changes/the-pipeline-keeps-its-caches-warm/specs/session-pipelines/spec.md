## MODIFIED Requirements

### Requirement: The board shows the agents working now

The board SHALL show an agent as working on a delivery when its `agent-<id>.meta.json` carries no
`finished`, its session is in Claude Code's session registry with a live process, and its id is in
the delivery's state or its transcript's last `gitBranch` is the delivery's branch. What it is doing
SHALL be the last tool its transcript records. An agent whose last user or assistant record is an
answer that ended its turn and called no tool SHALL be shown as idle, apart from the agents working
now, and SHALL NOT be counted among them.

#### Scenario: A session that ended

- **WHEN** an agent's meta has no `finished` and no running process holds its session
- **THEN** the board shows it working on no delivery

#### Scenario: One session, two branches

- **WHEN** a live session holds two deliveries on two branches, and an agent of it that neither state names works on the second branch
- **THEN** it is shown under the second delivery only

#### Scenario: What it is doing

- **WHEN** a working agent's transcript ends with a `Bash` tool use described as `Run the reader's self-test`, after a line longer than 256 KiB
- **THEN** the board shows `Bash: Run the reader's self-test`, its context as the last usage's sum, and the time since its first record

#### Scenario: A teammate waits in its mailbox

- **WHEN** an agent's transcript ends with an answer whose `stop_reason` is `end_turn` and that called no tool, followed only by a hook's record
- **THEN** the board shows it idle, apart from the agents working now, and the agents calling a tool are not idle

## ADDED Requirements

### Requirement: The agents that wait for builds keep their cache an hour

The agents that build or run suites behind the host's lock (the engineer, the prover, the docs
writer and the debugger) SHALL keep their prompt cache for an hour, and they and the architect SHALL
compact at 200k tokens. The agents that only read SHALL keep the default lifetime. A resumed agent
SHALL be given no model or effort other than its first run's.

#### Scenario: An engineer waits ten minutes for a suite

- **WHEN** an engineer's suite waits behind the host's lock and runs for ten minutes
- **THEN** its next call reads its context from the cache instead of writing it again

### Requirement: The implementation runs in slices

The implementation of a change SHALL be cut into slices of `tasks.md` that build on their own. Each
slice SHALL be given to a fresh engineer with the path of `slice-returns.md`, where every earlier
slice's return is kept, and SHALL end with the return of its own.

#### Scenario: A change of four task groups

- **WHEN** the design's `tasks.md` has four groups
- **THEN** they are implemented by more than one engineer, in order, each reading the returns of the slices before it, and none carrying another slice's context

### Requirement: An agent is resumed or replaced by measure

Before a fix or a question goes to an agent that already answered, the orchestrator SHALL measure
it with `.claude/skills/pipeline/usage.py`, over every session the delivery's state names; of two
agents of one name, the one that answered last. It SHALL resume the agent only when its context is under
150k tokens and its idle time is under the lifetime its last cache write bought. Otherwise it SHALL
give the work to a fresh agent of the same type, with the report's path and the finding's
`file:line`.

#### Scenario: An author idle past its cache

- **WHEN** a finding names code an engineer wrote, and that engineer, at 90k of context, last wrote a five-minute cache twenty minutes ago
- **THEN** `usage.py --agent` answers `fresh`, and a new engineer fixes the finding

#### Scenario: An author whose cache is warm

- **WHEN** the same engineer last wrote a one-hour cache twenty minutes ago
- **THEN** `usage.py --agent` answers `resume`

### Requirement: The state is written by its script

After its first write, a delivery's state SHALL be written and read only through
`.claude/skills/pipeline/state.py`. Each write SHALL replace the file whole. A stage's start SHALL
be stamped the first time the stage is marked in progress and never again, and a stage run again
SHALL lose its old end. A stage that is not in the state, a path through a key that holds anything
but an object, and an agent's step already recorded SHALL be refused, and a bare value SHALL be kept
as text.

#### Scenario: A stage is marked in progress twice

- **WHEN** a resumed session marks a stage in progress that already started
- **THEN** its recorded start is the first one

#### Scenario: A stage the registry did not copy

- **WHEN** the orchestrator marks a stage the state does not hold
- **THEN** the script refuses it and the state is unchanged

#### Scenario: A commit that reads as a number

- **WHEN** the orchestrator records the commit `1234e56` that the last CI run saw
- **THEN** the state holds the text `1234e56`, not a number

### Requirement: A resumed or compacted session is told what is in flight

A session of this repository that resumes or is compacted SHALL be told, by a `SessionStart` hook,
every delivery whose state is not done: its key, its status, its current stage, its pull request and
the path of its state. A delivery whose state names another session that is still running SHALL be
told as that session's. A hook that cannot read a state SHALL still let the session start.

#### Scenario: A session is compacted mid-gate

- **WHEN** the orchestrating session is compacted while a delivery is at its gate
- **THEN** the new context is told the delivery is running at the gate, and where its state is

#### Scenario: Another session is running a delivery

- **WHEN** session B is compacted while session A, still running, orchestrates a delivery
- **THEN** B is told the delivery is A's to continue
