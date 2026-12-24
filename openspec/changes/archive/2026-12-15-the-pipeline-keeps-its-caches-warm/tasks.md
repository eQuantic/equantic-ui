# Tasks

## 1. The agents

- [x] 1.1 The shared definitions carry nothing only the pipeline needs; the skill says how a person
      keeps their subagents' cache an hour in their own settings, and what it cost where
- [x] 1.2 Every agent reads a long file by range; the engineer works a slice and returns it, and
      fixes only what a finding names; the reviewers read the review packet file by file and a
      later round's delta only; the prover reruns only its listed variants after a fix
- [x] 1.3 Check: `.claude/hooks/a-branch-is-named-for-its-change.py --self-test` still finds every
      path the skill and the agents cite

## 2. The scripts

- [x] 2.1 `usage.py`: a row per agent with its context, its peak, its cache's lifetime, its
      rebuilds and its input-equivalent; `--agent` resumes or starts fresh by the rule; a self-test
- [x] 2.2 `state.py`: `stage`, `step`, `set`, `add` and `show`, each write replacing the file whole;
      a self-test
- [x] 2.3 CI's `roadmap` job runs both self-tests
- [x] 2.4 Check: each self-test fails without the rule it holds (the five-minute lifetime, a
      streamed answer counted once, a start stamped once, a write replacing the file)

## 3. The board and the hook

- [x] 3.1 An agent whose turn ended with no tool call is idle, shown apart from the working ones,
      and the page's count of agents working now leaves it out
- [x] 3.2 `board.py --in-flight`, and the hook a person can add to their own settings
- [x] 3.3 Check: the board's self-test fails without the idle rule and without the in-flight
      filter; `--in-flight` run on this machine names the deliveries whose states are not done

## 4. The skill and the delivery

- [x] 4.1 The skill: context and cache, slices, resume by measure, the orchestrator's limits, the
      gate's packet and fix diffs, the code review in a fresh agent, the tokens measured at close
- [x] 4.2 The ledger entry
- [x] 4.3 `./scripts/check-openspec.sh` passes, and the change is archived into `session-pipelines`
