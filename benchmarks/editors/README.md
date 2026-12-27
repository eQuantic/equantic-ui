# The code editor, beside Monaco and CodeMirror 6

Three web pages, each holding one code editor with the same file open, driven by the same keys and the same wheel:

- **eQuantic.UI**: the SDK's `CodeEditor`, written in C# and compiled to JavaScript. It is a preview.
- **Monaco**: the editor of VS Code, in its web package.
- **CodeMirror 6**: with its own `basicSetup`.

`docs/CODE-EDITOR-PLAN.md` says what each of them can do. This says how each of them feels: how long a key takes to show,
whether a long file scrolls without a hole, what the page weighs before it takes a key.

> **Status: no run is published yet.** The rules below were committed before anything was measured, on purpose. `REPORT.md`
> and `REPORT.json` are written by the harness from a run's raw data, never by hand, and hold a placeholder in every value
> until then.

## What gets measured

- **Opening a file** of 1,000, 20,000 and 100,000 lines: from the navigation to the first line drawn, and to the first
  key that writes.
- **Bytes on the wire** until that key, cold and warm, with the encoding of every response. Warm is a second opening in the
  same browser, with what the server let it keep.
- **Typing**: from the key to the frame that shows it, median and p95, in the file of 1,000 lines and in the middle of the
  one of 20,000 and of 100,000. The main thread's time per key is beside it, because a frame is 16.7 ms wide and hides what
  happens inside it.
- **Scrolling** the file of 100,000 lines: how long each frame took, how many took longer than one refresh, and how many
  showed no code in the middle of the view.
- **Bulk edits**: every match replaced in 20,000 lines, 100 carets typing, and the undo of each. And the jump to the last
  line.
- **Memory**: the page's JS heap with the file open, and after the editor is closed.
- **Hard lines**: typing in a line of 9,900 characters, and in a file in Chinese.

## What is on in each

The main run turns on what the three have and turns off what one of them lacks.

| | eQuantic.UI | Monaco | CodeMirror 6 |
|---|---|---|---|
| Python's colours | on | on | on |
| Line numbers | on | on | on |
| The caret's line | on | on | on |
| Bracket matching | on | on | on |
| Folding, with its gutter | on | on | on |
| Completion as you type | on | on | on |
| Find and replace | on | on | on |
| Many carets | on | on | on |
| Minimap | has none | **off** | has none |
| Sticky scroll | **off** | **off** | has none |
| Line wrapping | has none | off | off |
| The other places of a name | **off** | **off** | **off** |

A second, labelled run leaves each editor as it ships (`--setup defaults`). It is never mixed into the main one.

## Fairness rules

1. Same document, same size, same type. The page of each shows the same lines at the same height, and the rivals take our
   type size and line height, since theirs are free to set. The harness checks that the file opens on
   the same first line, at the same line height, and that each shows as many whole lines as the others, give or take one.
2. Same behaviour, or nothing is measured. After every gesture each page says how many lines its text has, its length, a
   hash of it, where the caret is and how many carets there are, read through that editor's own API. One difference ends
   the run. Where the caret stands after every match was replaced is each editor's own choice, so after that and after its
   undo only the text is compared.
3. Each rival is built as its own documentation builds the smallest page for this job. Monaco is its editor, the features
   of the table above and Python's definition, each from the entry point its changelog documents since 0.56.0, without the
   language services this page never uses. CodeMirror is `basicSetup`, its search and its Python package. Both are
   bundled and minified with esbuild and served by ASP.NET Core's `MapStaticAssets`, which compresses at publish. Where a
   choice favours a side, it favours the rival.
4. Python, because there the three are alike: each has a grammar of its own for it and none brings a language service. In
   TypeScript, Monaco would load a compiler. In C#, CodeMirror has only its legacy mode.
5. The file comes in the page the server answers, for the three. eQuantic.UI can then draw its first lines on the server,
   which the other two do not do. That is what its model buys, and the report says so beside the figure.
6. The keys and the wheel are the browser's own input, sent through the DevTools protocol. A script that does not know which
   editor it is in watches the page. No editor is asked how fast it was. The same turn of the wheel takes one editor further
   than another, so the harness tries the wheel in each first, and turns it as much as takes the three the same distance,
   give or take a hundredth of it.
7. A gesture starts when the page's main thread has nothing left to do. Each editor goes on reading a long file after it shows
   it, in its own way, and no gesture is charged for that. The first key of an opening waits for nothing.
8. Where another editor wins, it goes in the main table, and it becomes an issue here. Monaco and CodeMirror have been in
   production for years and ours is a preview. That asymmetry is stated, not buried.
9. No inherited numbers. Only what the harness measured in a given run, with pinned versions and a date.
10. Everything here is open. If a rival's page looks unfair, open a pull request. The run is repeated and the report
   updated, with credit.
11. Same machine, same browser, same session, same proxy over HTTP/2, and the order shuffled in every round, as
    [the frameworks' benchmark](../README.md) does. The published run is on a GitHub-hosted runner.

## What a run cannot say

- It is Chromium, headless, on one machine.
- The heap is the page's. A worker has a heap of its own, which Monaco's page has one of, and this does not count it.
- The keys come 60 ms apart with no pause between words. A person pauses.
- A hole is read from the document when the frame begins, and the compositor can be ahead of it.
- Nothing here measures accessibility, input methods or a phone.

## Run it

```bash
./benchmarks/run.sh --editors            # the whole run, written to benchmarks/editors/results/<run>/
./benchmarks/run.sh --editors --quick    # two rounds, under benchmarks/.smoke/, never published
./benchmarks/run.sh --editors --setup defaults    # each editor as it ships, under benchmarks/.smoke/ too
```

It needs what the frameworks' run needs, and Node with npm for the two npm packages and their bundler. On GitHub it is the
`Benchmarks` workflow with its `editors` box ticked, and a whole run opens the pull request that publishes it.
