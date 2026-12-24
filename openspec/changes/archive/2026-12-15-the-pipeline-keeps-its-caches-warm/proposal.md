# The pipeline keeps its agents' caches warm and their contexts short

Closes #2423, a Task under #1504 (the pilot of the `pipeline` skill), and #1552, the board's idle
teammate, found by the same pilot. Nothing an app builds changes: this is the session's tooling.

## Why

The pilot's three sessions, read back from Claude Code's transcripts, show where a delivery's tokens
went:

| Session | Subagents' cost (input-equivalent) | Rebuilding an expired cache | Of it, after a wait of 9 minutes or more |
|---|---|---|---|
| #1517 | 8.0M | 59% | 4.2M of 4.7M |
| #1511–#1513 | 13.3M | 49% | 6.0M of 6.5M |
| the first three deliveries | 19.7M | 18% | 3.2M of 3.5M |

- **Caches expired while agents waited for builds.** A subagent's prompt cache lives five minutes
  by default, a subscription included, and a build or suite here waits behind the host's lock and
  runs for about ten. The next call after it wrote the agent's whole context again: 100 to 170k
  tokens each time, 32 and 37 times in the two recent sessions.
- **Agents lived too long.** 31 to 52% of the subagents' tokens went to calls above 150k of context.
  One engineer ended at 392k after 246 calls, another at 227k after 91.
- **The orchestrator did more than orchestrate.** In the first session it reached 604k of context
  and half the delivery's tokens, writing its state with inline scripts and polling CI in its own
  turns. The gate's reviews ran in forks, which start with the orchestrator's whole context (272k
  and 280k).
- **A fix went to its author whatever its cache.** The rule resumed the author unless it was above
  200k, so an author idle for an hour was resumed at the price of its whole context.
- **The board counted idle teammates as working** (#1552): nine agents shown working, one was.

## What Changes

- **A longer cache is the person's own setting.** On the pilot's transcripts an hour saves the
  builders 27 to 71% and costs the readers 23 to 50% more, and on another machine's it saves nothing.
  The agents are shared with sessions outside the pipeline, so their definitions carry no lifetime
  and no compaction window: the skill says what to put in `.claude/settings.local.json`, and when.
- **Implementation in slices.** One fresh engineer per slice of `tasks.md`, under about 100 calls,
  each one reading what the earlier slices returned in `slice-returns.md`.
- **Resume or start fresh, by measure.** `.claude/skills/pipeline/usage.py` reads every agent of a
  session from its transcript, weighs its tokens, counts its rebuilt caches, and for one agent says
  whether to resume it: under 150k, with its cache still warm.
- **The orchestrator orchestrates.** `.claude/skills/pipeline/state.py` writes and shows the
  state in one short command. The orchestrator reads answers and paths, never source code, a diff
  or a log. It never forks. The code review runs in a fresh agent that writes its findings to a
  file. Waits run in the background.
- **The gate reads one packet.** `review-packet.md` is written once for every reviewer, who reads
  the diff file by file. A later round's delta goes to `fix-round<N>.diff`, handed unread to a fresh
  reviewer.
- **Every agent reads by range.** `grep -n`, then `sed -n`, never a long file whole.
- **What is in flight is one command.** `board.py --in-flight` prints every delivery not done and
  where its state is. The person who runs the pipeline can hook it to their own sessions; the
  repository does not.
- **The board shows an idle agent apart** from the working ones: one whose last answer ended its
  turn and called no tool, or handed its report back with `SubagentHandback`.
- **A delivery's tokens are measured at close** with `usage.py`, into `usage.txt`, and posted with
  its measures.

## Capabilities

### Modified Capabilities

- `session-pipelines`: the board's agents working now, plus five new requirements: what only
  the pipeline needs reaches no other session, implementation runs in slices, resume by measure, the state is written by its
  script, the deliveries in flight are listed on request.

## Impact

`.claude/agents/`, `.claude/skills/pipeline/` (the skill, the board, and the new `usage.py` and
`state.py`), and CI's
`roadmap` job, which runs the two new self-tests. No assembly, package, setting, template or public
surface moves.

## Principles

PRINCIPLES 2, an instrument that fails: each script's self-test fails without the rule it holds.
This was checked by taking each rule out. PROVING 3: every number here was measured on the
transcripts before it became a rule.
