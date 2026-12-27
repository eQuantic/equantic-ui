# Tasks

## 1. The rules, before any number

- [ ] 1.1 `benchmarks/editors/README.md`: what is compared, the versions, what is on in each, the rules, the limits
- [ ] 1.2 `benchmarks/editors/CONTRACT.md`: the ids each page exposes and what each gesture does through each editor's API
- [ ] 1.3 Committed on its own, before the harness measures anything

## 2. The document and the three pages

- [ ] 2.1 The generated documents, seeded: Python of 1,000, 20,000 and 100,000 lines, one with a line of 10,000 characters and one in Chinese
- [ ] 2.2 The eQuantic.UI page, in C#
- [ ] 2.3 Monaco's and CodeMirror's pages, pinned by a lockfile, bundled and minified, served by one ASP.NET Core host
- [ ] 2.4 Proof: the three open side by side in a browser, with the same first and last line in view

## 3. The harness

- [ ] 3.1 The `editors` command: serving, the shuffled rounds, the raw JSON
- [ ] 3.2 Parity over every gesture, with a test page that differs and one that agrees
- [ ] 3.3 Opening, the first key that writes, and the bytes until it
- [ ] 3.4 Typing: to the frame that shows it, and the main thread's time per key, over a test page that answers late
- [ ] 3.5 Scrolling: the frames and the holes, over a test page whose lines arrive late
- [ ] 3.6 Replacing every match, 100 carets, the undo of each, the jump to the last line
- [ ] 3.7 The heap with the file open and after the editor closed
- [ ] 3.8 The report writer, its JSON and the pending files
- [ ] 3.9 Proof: a quick run on this machine writes a report with no placeholder and no failed cell

## 4. Running and publishing

- [ ] 4.1 `run.sh --editors`, and the workflow's input
- [ ] 4.2 `publish-run.sh` for the second report, with its self-test
- [ ] 4.3 Proof: the workflow runs whole on the runner

## 5. The first run

- [ ] 5.1 The run's pull request, read before it merges
- [ ] 5.2 An issue under #419 for each figure where eQuantic.UI loses
- [ ] 5.3 `docs/CODE-EDITOR-PLAN.md` links the report, and the ledger has its entry
- [ ] 5.4 The company site searched for what it says of the editor
