# Design

## Prior art

**Flutter** keeps its benchmarks in the framework's repository (`dev/benchmarks`), as apps a driver runs through a gesture
while it records the frames. `timeline_summary.dart` turns the recording into a median, percentiles, the worst frame and
the count of frames over a 16 ms budget. Its own comment asks a reader to prefer the percentiles to that count, because
the budget is a number written in the code and not the device's frame rate. We take the shape: a real gesture, frames
recorded while it runs, percentiles first and the missed frames beside them. We differ in what is compared. Flutter's
apps measure Flutter against its last commit, and here three editors answer the same gesture on the same machine.

**Blazor** has `src/Components/benchmarkapps/Wasm.Performance`: a test app, and a driver that opens it in a browser with
Playwright and reports in Crank's format. It measures the framework against itself too. What we take is already in
`benchmarks/`: the page is driven from outside, by a program that owns the browser.

**.NET MAUI** has `src/Core/tests/Benchmarks`, BenchmarkDotNet over the framework's own classes. A class timed alone says
nothing about a key reaching the screen, so nothing of it applies here.

**The editors themselves.** VS Code measures a key with marks inside the editor
(`src/vs/base/browser/performance.ts`, `inputLatency`): from `keydown` to the end of the frame that renders after it. The
interval is the right one and we take it. The marks are not: they are VS Code's own calls in VS Code's own code, and a
measurement that needs one editor's cooperation can't be put beside another's. Ours watches from the page, with nothing
in it that knows which editor is there. CodeMirror publishes its bundle sizes in its bundling example and measures
nothing else in the open.

What none of the three does is compare editors, so what decides the design is what makes a comparison fair.

## Decisions

### 1. A second set of pages in `benchmarks/`, and a second report

`benchmarks/editors/` sits beside `benchmarks/apps/` and shares the harness, the proxy, the shuffled rounds, the raw JSON
and the way a run is published. The report is its own (`benchmarks/editors/REPORT.md` and `REPORT.json`).

One report for both was the alternative. BenchBoard's report answers "which framework" and this one "which editor". A
reader of one has no use for the other's tables, and `REPORT.json` is a contract the site reads.

### 2. Each rival is built the way its own documentation builds its smallest page for this job

Monaco is imported as its `browser-esm-webpack-small` sample does: the editor's features and Python's grammar, and no
language service. CodeMirror is its `basicSetup` with `@codemirror/lang-python`. Both go through one bundler, esbuild,
which Monaco has an official sample for, minified, with the syntax split out of the first script where the library splits
it. ASP.NET Core serves them with `MapStaticAssets`, which compresses at publish.

Monaco's whole package was the alternative. It is several times the size, and choosing it would win a row by handicapping
the rival. Where a choice favours one side, it favours the rival.

### 3. Python, because it is where the three are alike

Monaco colours Python with its tokenizer and ships no language service for it, CodeMirror has a first-party grammar, and
`CodeLanguages` has Python too. In TypeScript, Monaco brings a compiler in a worker. In C#, CodeMirror has only its legacy
mode. Either would measure the language and not the editor.

### 4. The document is in the page the server answers

A real app sends the file with the page or fetches it. Sent with the page there is one round trip fewer for everyone, so
the three get it that way: `IServerPrefetch` in ours, and a JSON script element in the rivals' page. The harness then
measures to the first line drawn, which ours may write on the server. That is an advantage of the model and not of the
measurement, and the report says so beside the figure.

### 5. Real keys and a real wheel, watched from the page

Keys and the wheel are sent through the DevTools protocol, so they are trusted input, which is the only kind Monaco's and
CodeMirror's own input handling accepts. A script installed before the page's own takes the key's `timeStamp`, waits for the
editor's drawn text to hold what was typed, and reads the clock after the next frame. The figure is from the key to the
frame that shows it, with no protocol round trip in it.

A frame is 16.7 ms wide, so two editors that both answer within one frame read alike. The main thread's time per key,
from the browser's own `TaskDuration`, is reported beside it and is not rounded to a frame.

### 6. Parity is the text, the caret and the count of carets

After each gesture every page writes a line made of the document's lines, its length, a hash of its text, the caret and how
many carets there are, each read through that editor's own API. A difference fails the run before anything is measured.
Without that, a replace that replaced fewer matches would win.

### 7. Features are matched in the main run, and each one's defaults are a labelled variant

The main run turns on in the three what the three have, and turns off what one of them lacks: Monaco's minimap and its
sticky scroll are off. The `defaults` variant leaves each editor as it ships. `benchmarks/README.md`'s third rule already
asks for non-default variants to be separate and labelled, and the table of what is on is written in the README.

### 8. The scroll is judged by frames and by holes

An editor that draws only the lines in view can keep every frame on time and show an empty screen. So each frame of a
scroll is read twice: how long it took, and whether the middle of the view held a line. The report gives both.

## What a run cannot say

- Chromium only, headless, on one machine, as `benchmarks/README.md` states for the frameworks.
- The heap is the page's. Monaco's worker has a heap of its own that this figure does not count.
- A person's typing has pauses these keys do not. The keys come 60 ms apart, about 200 words a minute.
- The hole in a frame is what the document held when the frame began, which a scroll on the compositor can be ahead of.

## Risks

- **A rival's page is written badly.** Everything is open, the lockfile pins the versions, and the README asks for a pull
  request with the credit in the report, as the frameworks' rules do.
- **The numbers are bad for eQuantic.UI.** They are published in the main table, and each becomes an issue.
- **The runner's clock is noisy.** Fifteen counted rounds, shuffled, medians and p95, and the raw data kept.
