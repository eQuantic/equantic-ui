# Tasks

## 1. The procedure

- [x] 1.1 The skill, `.claude/skills/architecture-review/SKILL.md`: when it runs and who runs it, how
  the surface is gathered and read, the twelve questions, the order of the work, the report's shape
  and the docs guards it passes, and how the findings are filed
- [x] 1.2 A trial round of the 1.0 review ran the skill, and what it found wrong is fixed

## 2. The instruments

- [x] 2.1 `scripts/surface-inventory.cs` reads every contract assembly, refuses a stale one, and writes
  its reading to a file; proved against a Release build, each fix shown wrong before and right after
- [x] 2.2 `scripts/registration-probe.cs` calls every `IServiceCollection` extension of the contract
  assemblies once and twice, with a timeout on every step; proved against a Release build, where it
  reports the hang the trial round found
- [x] 2.3 What the two instruments share is one small library, `scripts/instruments`, and CI compiles
  both in the job that checks the packages' surface classes

## 3. The agreement and its documents

- [x] 3.1 The Workflow section of `CLAUDE.md` and `AGENTS.md`, alike, and `CLAUDE.md`'s Version
  Management: a stable major release is preceded by the review, and its tag waits while a contract
  finding is open; `WorkflowSectionTests` holds the two copies alike
- [x] 3.2 `docs/PRIOR-ART.md` lists the upstream files the review reads, by its question
- [x] 3.3 A ledger entry under `docs/ledger/` citing #2355
