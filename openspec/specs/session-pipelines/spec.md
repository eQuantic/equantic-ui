# session-pipelines Specification

## Purpose
How a Claude Code session orchestrates a delivery in this repository when a person asks it to: the
pipeline of the change's kind, the agent, model and effort of each stage, the gate before the pull
request and what a delivery records about itself. What a delivery must satisfy stays in the
`working-agreement` capability.

## Requirements

### Requirement: A delivery follows the pipeline of its kind

A session that delivers a change through the `pipeline` skill SHALL run the stages of the pipeline
registered for the change's kind (`feature`, `bugfix`, `refactor`, `docs` or `review`), in order,
and SHALL take the duties of the area from what the diff touches, never from the pipeline's name.

#### Scenario: A bug in the transpiler

- **WHEN** the request is to fix a wrong translation
- **THEN** the session runs `bugfix`: a failing test, a proposal, the fix, the documentation and the gate
- **AND** the engineer is given the compiler's rules, and the proof is the conformance suite run on both sides

#### Scenario: A stage that does not apply

- **WHEN** a stage of the selected pipeline has nothing to do for this change
- **THEN** the delivery's state records it as not applicable with the reason, and no stage is skipped in silence

### Requirement: A change is proved by an agent that did not write it

The agent that proves a change SHALL NOT be the agent that wrote it, and SHALL be the only writer
in the tree while it runs. Agents that write SHALL run one at a time in the session's tree.

#### Scenario: The gate

- **WHEN** the reviewers have answered
- **THEN** the prover runs alone, takes the fix out by copying the file aside, sees the test fail, restores from the copy and touches the file
- **AND** the tree's status is what it was before it ran

### Requirement: A gate's findings are sorted as a review round's are

The gate SHALL sort each finding as a defect, as hardening or as wrong, in the Workflow's meaning
of each, SHALL stop the delivery for the person after two rounds with a defect standing, and SHALL
keep a security finding rated high out of every issue, pull request and commit message. A defect
found by the second round whose fix the finding states exactly, and that touches only the lines of
the previous round's own fix, is fixed and recorded instead, so it leaves no defect standing.

#### Scenario: A high security finding

- **WHEN** the security reviewer rates a finding high
- **THEN** it is written only in the delivery's report, and the session stops and asks the person to open a private advisory

### Requirement: A pipeline runs only when a person asks for it, and measures itself

While it is a pilot, the `pipeline` skill SHALL run only when a person invokes it, and a delivery
that runs through it SHALL record, as it happens, the time and the tokens of each stage, the
session's compactions and every defect found after its pull request opened.

#### Scenario: A request to fix a bug

- **WHEN** a person asks a session to fix a bug and does not invoke the skill
- **THEN** the session delivers as the Workflow says, without the pipeline

### Requirement: One agent of a delivery builds at a time

At most one build or test suite SHALL run on a host at any moment, whichever delivery and session it belongs to: every build and suite goes through the host's lock (`scripts/one-build-at-a-time.py`, or the person's own when named). Agents of one delivery that run in parallel SHALL only read. Waiting for the host's lock, builds and suites SHALL take it in the order they arrived, and a waiter that is gone SHALL keep no one waiting. The lock SHALL end with the command it was taken for: a process the command leaves running, such as a compiler server or a reusable build node, SHALL hold none of it.

#### Scenario: Three hypotheses about a defect

- **WHEN** three debuggers investigate in parallel
- **THEN** none of them builds or runs a test, and the reproduction is written and run afterwards by one, alone

#### Scenario: Two deliveries build at once

- **WHEN** two deliveries, in two worktrees, each start a test suite
- **THEN** the second waits on the host's lock until the first ends, and says that it waits

#### Scenario: Several wait

- **WHEN** five builds arrive one after another while the lock is held
- **THEN** they run in the order they arrived

#### Scenario: A waiter is killed

- **WHEN** a build waiting for the lock is killed, and another arrives after it
- **THEN** the next one runs as soon as the lock is free, and the killed one never runs

#### Scenario: A build leaves its servers running

- **WHEN** a build ends and leaves its compiler server or a reusable build node running
- **THEN** the next build takes the lock at once, and no server has to be stopped first

### Requirement: What the skill and the agents cite is there

The hook's self-test SHALL fail when the `pipeline` skill or an agent cites a path of this
repository that does not exist.

#### Scenario: A rules file is renamed

- **WHEN** a file an agent is told to read first is renamed and the agent is not changed
- **THEN** the self-test, which CI runs, fails naming the agent and the path

### Requirement: A delivery runs in a worktree of its own

Each delivery SHALL be developed in a worktree of its own, created at intake on its branch from
`origin/main`, where every agent of the delivery works and its state is kept. The clone's own
checkout SHALL NOT be switched by a delivery, and a delivery SHALL NOT work in another's worktree.
The worktree SHALL be removed once the pull request has merged.

#### Scenario: Two sessions deliver at once

- **WHEN** a second session starts a delivery while the first is mid-gate
- **THEN** each works in its own worktree, and neither one's branch, files or state moves under the other

### Requirement: A gate's fix is held to its finding

A fix made in a round of the gate SHALL change only what its finding names. A hardening or a nit that
would change behaviour, add a public member or reach a file the change did not touch SHALL become an
issue under the delivery's parent instead. Every round after the first SHALL review only the
previous round's delta.

#### Scenario: A hardening item that would change behaviour

- **WHEN** a reviewer suggests that a node with an empty label should render as its child
- **THEN** it is filed as an issue, and the round's fixes do not include it

### Requirement: A delivery's state names its session and its merge

The state of a delivery run through the `pipeline` skill SHALL record the id of the session running
it, written again when another session resumes it, and SHALL record the moment its pull request
merged.

#### Scenario: A delivery starts

- **WHEN** a person invokes the skill and the state is written before the first stage
- **THEN** its `session` is the name of the folder Claude Code writes that session's transcript in

#### Scenario: The pull request merges

- **WHEN** the session sees the pull request merged
- **THEN** `measures.merged` holds the moment, and the board draws Ship as completed

### Requirement: A board reads every delivery and writes nothing

`.claude/skills/pipeline/board/board.py` SHALL list the deliveries of every worktree of the
repository, SHALL give the tokens and the time of each step, stage and delivery by one rule over
`measures`, and SHALL write no file. A step is an object under `measures.stages.<stage>` carrying
`tokens` or `duration_ms`, named by its key path; an object with no step beneath it is a note; a
count is an integer or a string of digits, never a boolean.

#### Scenario: Tokens written as a string

- **WHEN** a stage carries `"tokens": "84430"` and no object
- **THEN** it is one step of 84,430 tokens, named after the stage

#### Scenario: Rounds

- **WHEN** a stage holds `round1: {preship: {tokens: 57254}, sorted: {defects: 3}}` and `prover: {tokens: 94392}`
- **THEN** its steps are `round1 › preship` and `prover`, its tokens 151,646, and `round1 › sorted` is a note

#### Scenario: A boolean is not a count

- **WHEN** a step carries `"tokens": true`
- **THEN** it adds nothing to its stage

#### Scenario: A stage the registry does not have

- **WHEN** `measures.stages` holds `Owner review fix` and `stages` does not
- **THEN** the board draws it after the registry's stages, before Ship, and counts it in the total

### Requirement: The board shows the agents working now

The board SHALL show an agent as working on a delivery when its `agent-<id>.meta.json` carries no
`finished`, its session is in Claude Code's session registry with a live process, and its id is in
the delivery's state or its transcript's last `gitBranch` is the delivery's branch. What it is doing
SHALL be the last tool its transcript records. An agent whose last user or assistant record is an
answer that ended its turn and called no tool, or the result of a `SubagentHandback` call that
succeeded, SHALL be shown as idle, apart from the agents working now, and SHALL NOT be counted among
them.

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

#### Scenario: An agent hands its report back with a tool

- **WHEN** an agent's transcript ends with the result of its `SubagentHandback` call
- **THEN** the board shows it idle, and a message sent to it after that shows it working again

### Requirement: The board answers the loopback, and only what it is asked by name

The board SHALL listen on `127.0.0.1` only, SHALL refuse a request whose `Host` is not the loopback
at its port, and SHALL serve a delivery's file only when the request names the delivery and a `.md`
file or `state.json` that the delivery's folder lists, whose real path is inside that folder.

#### Scenario: A path in the request

- **WHEN** `/api/report/<delivery>/..%2F..%2Fetc%2Fpasswd` is asked
- **THEN** the answer is 404 and no file outside the delivery's folder is read

#### Scenario: A link out of the folder

- **WHEN** the delivery's folder holds `leak.md`, a symbolic link to a file outside it
- **THEN** the answer is 404 and the file's content is in no answer

#### Scenario: A page of another site

- **WHEN** a request arrives with `Host: evil.example`
- **THEN** the answer is 403, whatever the path

#### Scenario: The registry's tokens

- **WHEN** Claude Code's session registry holds a `.key` file beside a session's `.json`
- **THEN** no answer of the board carries its content

### Requirement: The board's self-test runs in CI

`board.py --self-test` SHALL run the reader and the server over a fixture written to disk and SHALL
exit non-zero when a case fails, and CI's `roadmap` job SHALL run it.

#### Scenario: A rule broken

- **WHEN** the reader stops counting a token written as a string
- **THEN** `--self-test` exits 1 naming the case, and the `roadmap` job fails

### Requirement: What only the pipeline needs reaches no other session

The agents' definitions and the project's settings are shared with sessions that do not run the
pipeline, so they SHALL carry no cache lifetime, no compaction window and no hook that only the
pipeline needs, and what an agent's definition says of a slice, a review packet or a fix round SHALL
hold only when the agent is given one. The skill SHALL say how the person who runs it sets the cache
lifetime and the hook in their own `.claude/settings.local.json`. A resumed agent SHALL be given no
model or effort other than its first run's.

#### Scenario: An engineer outside the pipeline

- **WHEN** a session that never invoked the pipeline gives an engineer a change whole
- **THEN** the engineer runs with the session's own cache lifetime and compaction, and no rule of its definition expects a slice

#### Scenario: A session that never asked for the pipeline resumes

- **WHEN** a delivery is in flight and an unrelated session resumes, with no hook of its person's own
- **THEN** it is told nothing about the delivery

### Requirement: The implementation runs in slices

The implementation of a change SHALL be cut into slices of `tasks.md` that build on their own. Each
slice SHALL be given to a fresh engineer with the path of `slice-returns.md`, where every earlier
slice's return is kept, and SHALL end with the return of its own.

#### Scenario: A change of four task groups

- **WHEN** the design's `tasks.md` has four groups
- **THEN** they are implemented by more than one engineer, in order, each reading the returns of the slices before it, and none carrying another slice's context

### Requirement: An agent is resumed or replaced by measure

Before a fix or a question goes to an agent that already answered, the orchestrator SHALL measure
it with `.claude/skills/pipeline/usage.py`, over every session the delivery's state names, each read once; of two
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
but an object SHALL be refused, and a bare value SHALL be kept as text. A resumed agent answers more
than once under one name, and the state SHALL keep every answer.

#### Scenario: A stage is marked in progress twice

- **WHEN** a resumed session marks a stage in progress that already started
- **THEN** its recorded start is the first one

#### Scenario: A stage the registry did not copy

- **WHEN** the orchestrator marks a stage the state does not hold
- **THEN** the script refuses it and the state is unchanged

#### Scenario: A resumed agent answers again

- **WHEN** the step of `1-prover` is recorded a second time in one stage
- **THEN** the state holds both answers' tokens, the second as `1-prover (2)`

#### Scenario: A commit that reads as a number

- **WHEN** the orchestrator records the commit `1234e56` that the last CI run saw
- **THEN** the state holds the text `1234e56`, not a number

### Requirement: The deliveries in flight are listed on request

`board.py --in-flight` SHALL print every delivery whose state is not done: its key, its status, its
current stage, its pull request and the path of its state. A delivery whose state names another
session that is still running SHALL be printed as that session's. It SHALL exit 0 when it cannot read
a state, so a person's own `SessionStart` hook that runs it never stops a session.

#### Scenario: A session is compacted mid-gate

- **WHEN** the orchestrating session is compacted while a delivery is at its gate, and runs `--in-flight`
- **THEN** it reads that the delivery is running at the gate, and where its state is

#### Scenario: Another session is running a delivery

- **WHEN** session B runs `--in-flight` while session A, still running, orchestrates a delivery
- **THEN** B reads that the delivery is A's to continue

### Requirement: The build lock says what it was waited for

Every run through the host's build lock SHALL leave in a record the command, the folder it ran in, when it was asked
for, when it had the lock, when it ended, its exit code and how many waited before it, whatever becomes of the process
that asked for it. A summary SHALL say, from the record alone and over all of it or its last hours, how long the lock was held
and waited for and which runs the waits were spent behind, naming as unknown what was spent behind a run the record does
not hold. The record SHALL be readable by its owner alone, and a record that cannot be written SHALL NOT change what the
command answers.

#### Scenario: A run's caller is killed

- **WHEN** a session kills the process that asked for a build while the build holds the lock, and the build then ends with 3
- **THEN** the record holds that run with exit code 3 and the time it held the lock

#### Scenario: Two runs waited behind one

- **WHEN** a suite holds the lock for 300 seconds, and a build and a script wait 200 and 100 of them
- **THEN** the summary says 300 seconds were waited behind the suite

#### Scenario: The disk refuses the record

- **WHEN** the record cannot be written and the command exits with 5
- **THEN** the run says it was not recorded, and exits with 5
