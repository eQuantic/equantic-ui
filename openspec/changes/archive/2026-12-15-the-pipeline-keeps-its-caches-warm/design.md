# Design

## Prior art

- **Anthropic, "How we built our multi-agent research system".** An orchestrator delegates to
  subagents, each given an objective, an output format and boundaries. A subagent writes a large
  output to a file and hands back a reference, so the lead's context stays small. The lead saves
  its plan outside the window before that window fills. The same post warns that agents spend
  about fifteen times the tokens of a chat, and that coding work, with its shared context and
  dependencies, gains less from parallel agents than research does. This design keeps the
  parallelism for reading and runs the writers in sequence.
- **Anthropic, "Effective context engineering for AI agents".** The smallest set of high-signal
  tokens. Retrieval just in time, by identifiers, rather than preloading. Condensed summaries from
  subagents, structured notes kept outside the window, and compaction as the last resort. That is
  why this design hands paths, reads files by range and keeps the state in a file.
- **Claude Code's documentation, "Subagents" and "Prompt caching".** A subagent's cache lives five
  minutes by default, even on a subscription. Its definition can ask for an hour
  (`experimental.cacheTtl`) and a lower compaction window (`autoCompactWindow`). A resumed agent
  keeps its whole history, and a model or effort change empties its cache. A one-hour write costs
  2× the base input, a five-minute one 1.25×, and a read 0.1× or less. The lifetime can also be
  a setting (`subagentPromptCacheTtl`), a person's own `settings.local.json` included.
- **Another pipeline the maintainers run, measured the same way.** It cut implementation into
  slices with one fresh builder each, gave the gate one review packet and re-reviewed a fix's diff
  only, and chose between resuming an agent and starting fresh by its context and its cache. Its
  input-equivalent fell against its own baseline, and its gate stayed as strict. Its record of
  what went wrong is also why a fix round here stays held to its finding.

## An hour of cache is the person's choice

A one-hour write costs 2× and a five-minute one 1.25×, so an hour pays only for an agent that would
otherwise rebuild. The simulation replays each transcript's calls under both lifetimes. Under an
hour, a write that followed a pause of five to sixty minutes becomes a read of the old prefix plus a
write of the new part, and every other write costs 2×.

| Agent | Change under one hour, across the two recent sessions |
|---|---|
| engineer | −59%, −71% |
| prover | −41%, −68% |
| docs-writer | −69%, −19% |
| debugger | −27% |
| architect | +23%, +33% |
| preship-reviewer | +44%, +50% |
| security-reviewer | +39% |

The builders are exactly the agents that wait behind the host's lock. The first version of this
change put the hour in their definitions, with a compaction window of 200k. The review replayed the
owner's transcripts the same way: engineer −2%, prover +6%, docs-writer +10%, since those agents
rarely stop between five and sixty minutes, and 85% of those engineers pass 200k of context, so they
would have compacted mid-work. The definitions are shared with sessions that never run the pipeline,
so both fields left them.

Agents of the pipeline's own, copies of four definitions with two more fields, were rejected: each
rule would be written twice and drift. `subagentPromptCacheTtl` in the person's
`.claude/settings.local.json` is what remains. It charges the readers too, so the skill gives both
measures and says to read `usage.py` first. The compaction window is not replaced: slices are what
keep an engineer's context short.

## Resume or start fresh

Resuming an agent reads its whole context again: from the cache while it is warm, at full write
price once it is cold. A fresh agent starts at the cost of its definition and its brief (about 30k
here), plus whatever it must read again. The rule is therefore two facts that `usage.py` reads from
the agent's transcript. The context must be under 150k, above which the pilot measured a fix of a
few lines costing 400k against 60k fresh. The idle time must be under the lifetime the agent's last
write bought, read from `ephemeral_1h_input_tokens`. A rule written as "resume unless above 200k"
could not see the cache, and it is replaced.

## The orchestrator's own context

The state is written through `state.py`, so a transition is one short command whose output is
nothing. Before, each transition was an inline script, 61 of them in the first session. The
orchestrator reads answers, never artifacts. A wait runs in the background. The code review runs
in a fresh agent rather than in the orchestrator, where its reviewers' output would land, or in a
fork, which copies the orchestrator's context into the reviewer. Past about 250k, a session that
holds deliveries in parallel tells the person to compact or start anew. `board.py --in-flight`
then tells the new context what is in flight, from the same states as the board. A `SessionStart`
hook in the project's settings was rejected in review: it told a session that never asked for the
pipeline about a delivery as something to act on. It is offered for the person's own settings.

## Agent memory, considered and not taken

A subagent's `memory` field keeps a `MEMORY.md` per agent, injected into its prompt, up to 25KB.
It was not taken. A lesson an agent learns is a rule, and a rule here is reviewed in a pull request,
in the agent's definition, where the next reader sees it. A memory file would grow every agent's
prompt with notes nobody reviewed. The skill says to put the lesson in the definition instead.

## Idle on the board

Claude Code keeps a named teammate in its mailbox after it answers, so a finding can go back to its
author. Its transcript then ends with an assistant answer whose `stop_reason` is `end_turn` and that
called no tool, followed only by a hook's records. The board reads the last user or assistant record:
that shape is idle, and anything else (a tool call, a tool's result, a new prompt) is working. One
result is not: in auto mode an agent hands its report back with the `SubagentHandback` tool, and its
transcript ends with that call's result. The board finds the call the last result answers, and a
handback that succeeded is idle too.
