- **2026-12-15 · The pipeline keeps its agents' caches warm and their contexts short**: read back
  from Claude Code's transcripts, the pilot's subagents spent 18 to 59% of their tokens rebuilding
  prompt caches that expired while they waited ten minutes for a build behind the host's lock, a
  subagent's cache living five minutes, and 31 to 52% on calls above 150k of context. An hour
  of cache saves the builders 27 to 71% on those transcripts and nothing on the owner's, so it is a
  setting of the person who runs the pipeline and the shared agents keep theirs. Implementation runs in slices. `usage.py` measures every agent and
  says whether to resume one or start fresh. `state.py` writes the state in one command, so the
  orchestrator reads answers and paths only and never forks. The gate reads one review packet. `board.py --in-flight`
  lists the deliveries not done, and the board shows an idle teammate apart from the working ones
  (#1552) ([#2423](https://github.com/eQuantic/equantic-ui/issues/2423)).
  Proposed and archived through OpenSpec (`openspec/specs/session-pipelines`).
