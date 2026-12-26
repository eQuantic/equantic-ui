# The code editor — an IDE's editor, written once

## Why a plan, and why now

`eQuantic.Code` (`../equantic-code`) is a native IDE built on the SDK, and its editor is ours:
`CodeBlock` to read code, `CodeEditor` to write it, one engine under both. The IDE can only be as
good as that component, and the bar is stated: **the editor an IDE is built on — IntelliSense,
completion, signature help, hover, diagnostics, go-to-definition and the jumps between places —
at the level of VS Code and past it where the architecture lets us go further**.

Before anything was added, the existing editor was driven for real: in a browser (the dashboard's
`/code` screen) and through the Photon host in tests. It is a good model with a thin, duplicated
shell around it, and the shell is where it breaks — eighteen defects found below, most of them
in code that exists twice, once per host. So the plan starts with the structure that removes the
copies, then fixes what is broken on top of it, and only then builds the intelligence.

Two decisions taken with Edgar (2026-09-23) shape everything else:

- **The engine gets an assembly of its own**, `eQuantic.UI.Code`, between `Primitives` and
  `Components`. `CodeSurface` stays in the vocabulary and depends only on an interface that a
  realizer reads and drives. This closes the question `ARCHITECTURE-AUDIT.md` §4 left open (27% of
  the vocabulary assembly was two editors' models) for the code editor.
- **C# intelligence comes from Roslyn, in an opt-in package**, `eQuantic.UI.Code.CSharp`. The IDE
  and the playground consume the same one; the SDK core only defines the contracts.

## What it has to beat — the parity bar

The union of what VS Code (Monaco) and JetBrains Rider offer in the editor itself, against the
slice that delivers it. "Further" is where the design is meant to be better, not merely equal.

| capability | VS Code | Rider | slice | further |
|---|---|---|---|---|
| Typing, IME, dead keys, emoji, paste, AltGr | ✓ | ✓ | 1 | |
| Selection by click, double/triple click, drag, shift-click | ✓ | ✓ | 0 | one pointer map for every host |
| Keyboard conventions per platform (⌥/⌘ on Apple, Ctrl elsewhere) | ✓ | ✓ | 1 | |
| Custom key bindings, commands callable from menus and palettes | ✓ | ✓ | 2 | the keymap is data, typed |
| Tabs, wide characters, grapheme-safe caret | ✓ | ✓ | 1 | |
| Line operations (move, copy, delete, join, insert above/below) | ✓ | ✓ | 2 | and two sorts, the same order on both targets |
| Multiple cursors, add next occurrence, column selection | ✓ | ✓ | 2 | the primary is the caret placed last, as Rider's |
| Snippets with tab stops, placeholders, choices, mirrors | ✓ | ✓ | 2 | mirrors are carets and the active stop grows, as VS Code's |
| Find / replace — case, whole word, regex, in selection | ✓ | ✓ | 1 (find) / 6 (regex) | a pattern is .NET's on both targets; in selection waits for an app to ask |
| Completion — triggers, fuzzy filter, ranking, details, docs | ✓ | ✓ | 3 | frecency + expected type + provider rank, filtered locally per keystroke |
| Signature help — overloads, active parameter | ✓ | ✓ | 4 | |
| Hover — signature, documentation, diagnostics | ✓ | ✓ | 4 | |
| Diagnostics — squiggles, gutter, problems navigation | ✓ | ✓ | 4 | ranges travel with edits until the provider answers again |
| Go to definition / declaration / type / implementation, ⌘-click | ✓ | ✓ | 5 | the link shows with ⌘ pressed and the pointer at rest, on both targets |
| Find references, peek | ✓ | ✓ | 5 | F4 walks the last list whether it shows or not, its places carried through every edit |
| Navigation history (back/forward), go to line, go to symbol | ✓ | ✓ | 5 | a jump list with meaning: only significant moves are recorded, and its places are carried through every edit, as Rider's are and VS Code's are not |
| Document highlights, rename | ✓ | ✓ | 6 | with no language service, the same words of the text are washed |
| Code actions, formatting | ✓ | ✓ | 6 | |
| Semantic highlighting, inlay hints | ✓ | ✓ | 6 | |
| Folding, indent guides, bracket pair colours, sticky scroll | ✓ | ✓ | 6 | |
| Inline (ghost text) suggestions, partial accept | ✓ | ✓ | 8 | the same session as completion, so the two never fight |
| Diff — side by side and inline, word-level changes, collapsed unchanged regions, change navigation | ✓ | ✓ | 2b | the same engine and highlighter as the editor, so a diff pane IS an editor: its modified side edits, and every language colours in it |
| C# intelligence | extension, out of process | in process | 7 | in process on native: no JSON-RPC hop between a keystroke and Roslyn |
| One editor on the web and in a native window | — | — | all | write-once, the same engine and the same tests on both |

## What is broken today — measured (2026-09-23)

Lines 1–14 were reproduced before they were written down, and 16–18 were found while proving slice 0 in the browser: in Chromium through the dashboard's
`/code` screen, or through `PhotonHost` in a test. Line 15 was found by reading the model; its slice
reproduces each one in a test before fixing it. The slice is where it is fixed.

| # | defect | where | evidence | slice |
|---|---|---|---|---|
| 1 | Text that arrives as input rather than as a key — a dead key (´ + a), an IME, an emoji picker, dictation, autocorrect — never reaches the document | web | the surface only listens to `keydown`; `beforeinput`/`insertText` events arrive and nothing handles them | 1a |
| 2 | Typing `{ [ @` with AltGr on a European layout on Windows is dropped | web | `event.key.length === 1 && !event.ctrlKey` — AltGr is Ctrl+Alt | 1a |
| 3 | Pasting from outside the editor is impossible | web | ⌘V is claimed and `preventDefault`ed, so the browser never fires `paste`; the clipboard read is the editor's own buffer | 1a |
| 4 | `MaxHeight` does not scroll: the wheel does nothing, the line window never narrows | web | the vertical `ScrollView` grew to 2827px inside the 520px box (`height:100%` of an indefinite height); only `scrollIntoView` moved the clipped box. Photon honours the cap — a realizer disagreement. Closed by slice 1c: a box with a height cap and no decided height lays its child out as a column on the web, as the layout engine does, and the scroller takes the capped height (520px of 2827 in Chromium, the window narrowing as it scrolls) | 1c |
| 5 | No drag selection, no shift-click | web; shift-click on Photon too | no `pointermove` handler; both hosts set the caret and ignore Shift | 0 |
| 6 | Escape does not release the Tab trap | web | the handoff says Esc releases it; the web surface does not claim Escape and keeps focus | 1a |
| 7 | The caret leaves the viewport under the arrows and nothing follows it | Photon | 40 × ArrowDown in a 200dp editor: caret at y=732, viewport 0–200, offset unchanged | 1a |
| 8 | ⌘F kills the editor: the find field never gets focus, typing goes nowhere | Photon | opening find wraps the surface in a `Stack`, so its PATH changes; the host's `_textPath` points at nothing, and autofocus is refused because something is "already focused". Closed by slice 1c: the code is the first layer of a Stack that is always there, and a field that asks for the keyboard gets it when it appears, from whatever held it | 1c |
| 9 | Opening find resets the scroll; Escape does not close it; "next" does not scroll to the match and does not raise `OnSelectionChanged` | both | the same tree-shape change remounts the surface; the bar has no Escape; `Step` sets `Selection` inside `SetState` only. Closed by slice 1c: a stable tree, an Escape that closes the bar wherever the keyboard is and gives it back to the code, a step that selects the match (which reveals it) and tells the app, and Enter that walks the matches with the keyboard staying in the field | 1c |
| 10 | `CodeEditor.Caption` never appears | both | it is handed to a non-standalone `CodeBlock`, which draws the caption only when standalone. Closed by slice 1c: the editor draws the caption in the same corner the block does, a layer as wide as what it holds | 1c |
| 11 | Without `MaxHeight` — how the IDE uses it — every keystroke builds every line | both | 3000-line file on Photon: 100–213 ms per keystroke, against 1–3 ms with a window. Closed by slice 1c: `Height` (Fill, or a fixed height) bounds the editor, which scrolls the code inside it and builds only the lines in view; in a parent with no bound Fill is as tall as the code, the layout rule on both targets | 1c |
| 12 | A tab or a wide character puts the caret beside the wrong glyph; Backspace on an emoji leaves half of it | both | the model counts one column per UTF-16 unit, the browser draws a tab to the next 8-column stop; `DeleteBackward` removes one code unit. Closed by slice 1b: `CodeLineCells` maps a column to its cell for the caret, the bands, the click and the drawing, and the document steps by text element | 1b |
| 13 | On Windows and Linux, Ctrl+← goes to the start of the line | both | the keymap is Apple's: `Command` (= Ctrl there) + ← is `LineBoundary` | 1a |
| 14 | The server renders nothing where a code editor goes | web SSR | `WebLoweringVisitor.Visit(CodeSurface) => null` — `ARCHITECTURE-AUDIT.md` §2. Writing the surface is not enough, measured in slice 1a: the server has no text measurer, so `MeasureText` answers 0 there, and hydration keeps the server's markup, so a written surface kept a 12px gutter and zero-width columns after the client took over. A standalone `CodeBlock` already shows it on main (the fenced code on `/markdown`). A component that measured text without a measurer has to be redrawn by the client instead of adopted. Closed by the SSR slice: the server's measurer answers 0 and counts the questions, the component that asked is marked (`data-eq-unmeasured`), and hydration draws that subtree instead of adopting it | SSR |
| 15 | Model defects: Tab over several lines restores the wrong selection; ⌘/ drops the selection; `}` never outdents although `OutdentOn` says it does; a whole-line copy pastes mid-line (fixed in 1a); C# raw strings (`"""`) are not coloured; typing over a selection takes two undos, the replacement and then the rest of the run | both | read in `CodeEditorController` and the C# tokenizer; the undo split measured in Chromium while driving slice 1a (`CodeHistory` joins only an edit that removed nothing, so the first character over a selection starts a step of its own) | 1a, 1b |
| 16 | A double or triple click never selected the word or the line | web | Chrome reports `detail: 0` on every `pointerdown`; the click count exists only on `mousedown` | 0 |
| 17 | A press in the editor scrolled the page, so the second click of a double click landed on another line | web | `focus()` scrolls the focused element into view by default: 78px measured on the first click | 0 |
| 18 | The selection and the caret vanish whenever the code carries a decoration — which bracket matching, on by default, adds as soon as the caret touches a bracket, so the caret was missing at the end of every line ending in `)`, `{` or `}` | web; Photon too | the block wraps its lines in a `Stack` whose layer takes `z-index: 2`, painting over the surface's marks (measured on the band over `Invoice(`); Photon drew the marks BEFORE the child, under the active line's opaque wash, so its caret was covered on every line (its golden had captured it). Fixed in slice 0: the surface's child keeps its layers in a stacking context of its own, and Photon paints the marks after the child, each pinned by the paint order. Slice 1a moved the selection under the text, into the code's own mark layer, where the active line's wash can no longer cover it | 0, 1a |
| 19 | The pointer stays an arrow over the code | both | Photon derives the pointer from a frame's regions and never asked the code's; the web shows a beam only over text it can select, and the surface's text stopped being selectable when it took the drag | 0 |
| 20 | The app cannot put the keyboard in the code, a field that asks for it is honoured once per path for the life of a window, and a code surface's own `Autofocus` is never honoured | Photon; the first on both | an IDE has nothing to call after a file opens; `AdoptAutofocus` remembered each path forever and refused a field while anything else was being typed in, so ⌘F in the editor opened a bar that typing never reached, and opened a second time it came up with no caret; it read `TextRegions` only | 1c |
| 21 | Enter submits a field and LEAVES it on Photon, and stays on the web | Photon | the second Enter in the find bar went nowhere; one tree, two behaviours | 1c |
| 22 | The app hears `OnChanged` for a caret move, and nothing when the find bar moves the selection | both | the surface's seam raised both events for anything it did | 1c |
| 23 | A key an app's `Shortcut` took still reaches the editor on the web | web | the shortcut listener runs in the capture phase and the textarea's own after it, so Escape closing find also released the editor's Tab. Photon asks the shortcuts first and stops there | 1c |
| 24 | A match the find bar brought into view slides back out of it | web | the browser's scroll anchoring moves the offset when the line window swaps the rows above what is on screen: one step in five on `/code`, none with anchoring off | 1c |
| 25 | A code block's corner (caption, copy) lies over its whole first line | web | a row as wide as the slab with a spacer pushing its two items to the end: the presses and the text selection under it were its | 1c |

## The shape, decided

### 1. Three assemblies, and one protocol between the engine and the hosts

```
eQuantic.UI.Primitives   CodeSurface + ICodeSurfaceModel — what a realizer reads and drives
        ▲
eQuantic.UI.Code         the ENGINE: document, selections, history, languages, highlighter,
        ▲                keymap and commands, pointer map, view model, intelligence sessions
eQuantic.UI.Components   CodeBlock, CodeEditor, and the widgets over them (completion, hover…)

eQuantic.UI.Code.CSharp  (opt-in) Roslyn behind the engine's provider contracts
```

*How does Flutter solve it?* `EditableText` (widgets) owns the editing protocol, `RenderEditable`
(rendering) paints what it is told, and `TextInputClient` is the narrow door the platform talks
through. Ours takes the same road: the vocabulary node depends on `ICodeSurfaceModel`, and a realizer
may do exactly two things with it — hand it what the platform said (a key, text, a composition, a
pointer, focus) and paint what it answers (caret and selection rectangles, in the surface's own
coordinates, plus a reveal request). **No host does column arithmetic or decides what a click
means.** Today each host carries its own copy of both — `lowering/` and `PhotonHost` each turn
(line, column) into pixels and each decide what a double click selects — which is why defects 5, 7,
12 and 13 exist on one side and not the other.

The engine is transpiled into the runtime like the rest of the shared model, so the web and the
window run the same C#. The node is still a leaf of the vocabulary; the engine is a library that
knows nothing about any host.

### 2. Keys are commands, and the keymap is data

A key resolves to a COMMAND (`CodeCommand`), and the command is what runs. The keymap is a table
from chords to commands, with one layout per keyboard convention — Apple (⌥ words, ⌘ line ends) and
Standard (Ctrl words, Home/End line ends) — which is what defect 13 needs. The same commands are
what an IDE's menu, command palette or its own key bindings call; rebinding a key is replacing an
entry, never re-implementing a behaviour. Commands that need UI (find, go to line, rename) are
raised to the component, which owns the widgets; commands that need a language (go to definition)
go to the provider.

### 3. The view model: a document position is not a screen column

Column 7 of a line is not the seventh cell on screen once a tab, a wide character or a folded region
is involved. The engine keeps the mapping — document position ↔ visual (row, cell) — in one place:
tabs expand to the next stop, East Asian wide and emoji characters take two cells, combining marks
and surrogate halves take none and are never split by the caret. Folds (hidden rows) and inlay hints
(injected cells) are the same mapping with more inputs, which is why they are designed in now and
built later. The block draws the display text this mapping produces, so both realizers draw the same
cells, and hit-testing is the inverse of the same function.

### 4. Text arrives through the platform's own door

On the web the surface keeps a hidden `textarea` at the caret and reads TEXT from it —
`beforeinput`, the composition events, `paste`, `copy` and `cut` — and reads only COMMANDS from
`keydown`. That is how Monaco and CodeMirror take a dead key, an IME candidate, AltGr, a mobile
soft keyboard and a screen reader's view of the current line, and it is the only way to get all of
them. Photon already receives text as text (`TextInput`, `SetMarkedText`); what it lacks is the
composition drawn inline, which the engine now owns (the marked text is injected into the display).

### 5. Intelligence: one contract per capability, sessions in the engine

Each capability is its own provider interface, shaped after the Language Server Protocol so an LSP
client is an adapter and nothing more, and typed where LSP is stringly: completion (+ resolve),
signature help, hover, definition/declaration/type definition/implementation, references, document
highlights, rename, code actions, formatting, semantic tokens, inlay hints, document symbols,
folding ranges, diagnostics. The STATE of each interaction — the open completion list, the active
signature, the pending hover — is a session in the engine, so it is driven by keystroke sequences in
a test with no screen, and so the keymap can route ↑/↓/Enter/Tab/Escape to whichever session is
open.

### 6. Latency is the design constraint

A provider answers asynchronously and possibly slowly; the list must not wait for it. A session
asks once at its trigger (a trigger character, an identifier's first letter, ⌃Space), then filters
and re-ranks LOCALLY on every keystroke, re-asking only when the provider said its answer was
incomplete or the word left the range it answered for. Stale answers are dropped by generation, not
by hoping cancellation arrived. On native the C# provider runs in the same process as the editor,
which is the hop VS Code cannot remove.

### 7. Overlays live in the code's own coordinate space

The completion list, the signature panel, the hover card and the find widget are components,
positioned from the engine's geometry inside the same scrolling layer as the code — so they move
with it, frame for frame, and are clamped (flipped above the caret, shifted left) against the visible
viewport the editor already tracks. The vocabulary's `Anchored` cannot do this on the web (it does
not escape an `overflow:hidden` scroller); nothing here needs it to.

### 8. The net

- The engine's behaviour is tested headless, as sequences of commands and input — no host.
- Each host is tested through its real input path: `PhotonHost` events in xUnit, DOM events against
  the real lowering in vitest.
- The transpiled engine is pinned byte for byte (`SharedComponentTranspilationTests`) and executed by
  the runtime suite, so the web half is the same code, not a promise of it.
- A running page and a running window are the proof of anything visual; a screenshot goes with every
  slice that changes what is drawn.

### 9. A row is not a line

Slice 2b draws two documents side by side with their changes level, and the side that is shorter
at a change needs rows of nothing to stay level with the other. A run of unchanged lines folds into
one row that says how many it hides. An inline diff shows the lines a change removed between the
lines of the text that replaced them: drawn, and part of no document. Folding (slice 6) is the same
thing again.

So the grid maps a LINE to a ROW before it maps anything to a point. `CodeRows` is the map: runs of
the document's lines, rows of filler (empty, or carrying lines that belong to no document, like the
removed lines of an inline diff), and folds (a range of lines drawn as one row). `CodeGrid` carries
it. A caret is placed on its line's row, a click on a filler lands on the nearest line and a click
on a fold opens it, the block builds rows instead of lines (its window, its spacers and its gutter
numbers are counted in rows), and a reveal scrolls to a row. With no map a row is a line, and
nothing that exists changes.

*How does Flutter solve it?* It has no code editor. VS Code's are view zones (rows of content that
belong to no line) and a view model that maps the model's lines to view lines through hidden areas,
and both of its diff editors are built on them. The map here is that pair in one immutable value the
engine owns, so the hosts, which paint the rectangles the engine answers, need nothing new.

The diff view (`CodeDiff`) is then: one `CodeDiffer.Compare` per pair of documents; the two maps it
implies (the shorter side of each change padded, unchanged runs longer than twice the context
folded); a wash for each line removed or added, and a stronger one for the words that changed; both
sides in ONE vertical scroll view, so they cannot drift apart, each with its own sideways scroll and
gutter; the modified side a `CodeSurface` over an editor controller, compared again as it is edited;
and the next and previous change as commands over the changes.

## Slices

| slice | what lands | proof |
|---|---|---|
| **0** | `eQuantic.UI.Code`: the engine moves out of `Primitives`, one type per file. `ICodeSurfaceModel` replaces the concrete controller on `CodeSurface`; the pointer map and the mark geometry move from the two hosts into the engine | the transpiled twins identical but for imports and the protocol; drag and shift-click on the web by construction (defect 5) |
| **1a** | The platform's input: the textarea input path (text as input, the clipboard's own events, the composition drawn inline, [#305](https://github.com/eQuantic/equantic-ui/issues/305)); keyboard conventions and Escape releasing Tab; reveal on Photon; the selection drawn by the component, under the text | defects 1–3, 6, 7, 13, the whole-line paste of 15, and the rest of 18, each with the test that failed first |
| **SSR** | A component that measured text with no measurer is redrawn by the client after hydration instead of adopted; then the server writes `CodeSurface` | defect 14, and the standalone `CodeBlock`'s gutter on a server-rendered page |
| **1b** | The model: one map from a document column to the cell it is drawn on (tabs to their stops, wide characters across two cells, every text element whole), shared by the caret, the selection, the click, the arrows, Backspace and the drawing; the rest of the model defects; C# raw strings | defect 12 and the rest of 15 |
| **1c** | The component: `Height = Fill` with the line window; the web `MaxHeight` scroll; the find widget rebuilt (stable tree, focus, Escape, reveal, events, its close button named in the interface's language); the caption | defects 4 and 8–11 |
| **2** | Editing power: the command set and custom keymaps, line operations, multiple cursors, snippets | command sequences in the engine tests |
| **2b** | The diff: a line diff (Myers) and a word diff within changed lines, in the engine; `CodeDiff` in Components — side by side with aligned rows and filler, or inline; collapsed unchanged regions; next/previous change; both gutters' numbers; an editable modified side; from two texts or from a unified diff | the diff is pinned against `git diff`'s own output on real files |
| **3** | IntelliSense core: the provider contracts, the completion session and scorer, the component that draws the list, and built-in providers (document words, language keywords; snippets arrive with slice 2's snippet engine, [#601](https://github.com/eQuantic/equantic-ui/issues/601)) so an editor with no language service still completes ([#296](https://github.com/eQuantic/equantic-ui/issues/296), [#297](https://github.com/eQuantic/equantic-ui/issues/297)) | keystroke sequences; a recorded Roslyn answer round-trips |
| **4** | Signature help, hover (pointer hover through the protocol), diagnostics that travel with edits, wavy squiggles, problem navigation ([#298](https://github.com/eQuantic/equantic-ui/issues/298), [#299](https://github.com/eQuantic/equantic-ui/issues/299)) | |
| **5** | Navigation: definitions and ⌘-click, references, the jump list, go to line, go to symbol | |
| **6** | Semantic richness: highlights, rename, code actions, formatting, semantic tokens, inlay hints, folding, indent guides, bracket colours, sticky scroll, regex find and replace | |
| **7** | `eQuantic.UI.Code.CSharp`: Roslyn behind every contract ([#604](https://github.com/eQuantic/equantic-ui/issues/604)) | the IDE and the playground on the same package |
| **8** | Inline suggestions: ghost text, partial accept, composed with the completion preview | |

## Where the slices stand

The track is [#295](https://github.com/eQuantic/equantic-ui/issues/295) on the board; each slice
closes the stories named beside it above.

| slice | state |
|---|---|
| 0 | delivered by [#359](https://github.com/eQuantic/equantic-ui/pull/359): the engine in `eQuantic.UI.Code`, one type per file; `ICodeSurfaceModel`; the pointer map and the mark geometry in the engine; on the web, drag selection, shift-click, double and triple click, a press that no longer scrolls the page, and a drag that no longer starts the browser's own selection over the bands (defects 5, 16, 17); the caret drawn over everything the code paints, beside a bracket and on the active line, and the beam over the code (defects 18, 19). The transpiler gaps it exposed are fixed where they live: a plain class's unassigned field took no default, `bool \| bool` emitted a number and its compound forms stored one, a struct began `null` instead of its zero, a record's module missed the app types its body names, a type pattern over the transpiled namespaces was a presence check, and a comparer handed to a collection's constructor was dropped in silence (now EQ2007) |
| 1a | delivered by [#368](https://github.com/eQuantic/equantic-ui/pull/368): text through a textarea (a `beforeinput` for text, the composition events for an input method, whose text lives in the document underlined and commits as one edit, and the clipboard's own events), the keyboard's two traditions (`KeyboardConvention`), Escape releasing Tab, the caret revealed on Photon, a whole-line copy pasted as a line, and the selection drawn by the component under the text (defects 1–3, 6, 7, 13, part of 15, the rest of 18). Writing the surface on the server was built and withdrawn: the server measures text as 0 and hydration keeps its markup, so the adopted editor stayed broken (the SSR slice). A nullable field with no initializer began 0, false or unassigned in the twin, and starts null now. With no caption, the editor's accessible name was English in every language, and reads `SdkStrings.CodeEditor` now |
| SSR | delivered by [#370](https://github.com/eQuantic/equantic-ui/pull/370): the server writes `CodeSurface` (the code, its carets and its input), and what it could not measure the client draws. `WebRealizer` hands components a measurer with no fonts (`FontlessMeasurer`), which answers 0 and counts, the component whose own `Build` asked is marked `data-eq-unmeasured`, and hydration draws a marked subtree instead of adopting it. Measured in Chromium: the fenced code on `/markdown` has a 26px gutter where it had 12, and `/code` hydrates whole where one missing child sent it to a full re-render (defect 14) |
| 1b | delivered by [#371](https://github.com/eQuantic/equantic-ui/pull/371): the view model, `CodeLineCells` (a tab to its stop, a wide character across two cells, every text element whole) behind the caret, the bands, the click, the arrows, Backspace and the drawing, with `StringInfo` crossing to the web over `Intl.Segmenter`; Tab, Shift+Tab and ⌘/ keep the selection they edit; a closing brace steps back to its block; typing over a selection is one undo and a paste is its own; C# raw strings are one string across lines. Found on the way in eqc: `char.IsLetter(s, i)` and its siblings tested the whole string, and a code point read from a string reached tsc as `number | undefined` |
| 1c | delivered by [#375](https://github.com/eQuantic/equantic-ui/pull/375): the component. `Height` (Fill or fixed) bounds the editor and windows its lines; on the web a capped box bounds its child and a scroll view anchors nothing; the find bar is a layer over code that keeps its place, whose field takes the keyboard when it appears, Enter walking the matches, Escape closing it and giving the keyboard back through `CodeEditorController.RequestFocus` (the model's `FocusVersion`, honoured by both hosts); the app hears an edit as an edit and a move as a move; the caption is drawn; the close and copy buttons speak the interface's language; and a build draws and measures the lines in view only: the marks, the selection's bands, the matches (found once per search) and the widest line (once per document), where a select-all with a search on built 8001 boxes a frame over 4000 lines and a scroll step over 50,000 cost 81 ms (it costs 3). An editor that stops being bounded builds every line again, a capped Fill editor is capped whole, and on the web a viewport is measured once the render is written and again whenever it resizes (defects 4, 8–11, 20–25). Found on the way: seven tests whose assertion sat behind a null check, and could not fail for want of the thing they named, now guarded by a Roslyn test |
| 2b, the engine | delivered by [#386](https://github.com/eQuantic/equantic-ui/pull/386): `CodeDiffer` answers what differs between two texts, by lines (Myers' shortest edit script, the one `git diff --minimal` computes, over what is left once the common head and tail are trimmed) and, inside each change, by words (runs of word characters and of whitespace, any other character alone, a surrogate pair whole, the break between two lines); past 2,000 rounds two ranges are a rewrite, marked whole, at the same round on .NET and on the web. Pinned by hand, against a longest common subsequence on 500 random pairs, against `git diff --minimal --numstat` on five files of this history, and against its twin change by change. Found on the way: eqc named a method by its name alone, so two overloads reached a twin as one and every emitter lost one of them in silence; the build now refuses the second (EQ1007); and white space is .NET's on the web, which the twin's tokenizer was not (U+0085 in, U+FEFF out), with the `Trim` family, `IsNullOrWhiteSpace` and a bare `Split()` |
| 2b, the view | delivered by [#412](https://github.com/eQuantic/equantic-ui/pull/412): `CodeDiff`, side by side or inline, over two texts or one file of a patch (§9): the sides level at every change, a changed line washed and its words marked, unchanged runs folded into a row that opens on a press, F7, Shift+F7 and the toolbar stepping through the changes both ways, each side numbered as its file, and the modified side editing and compared again after every edit. Under it the engine maps a view's lines to rows (`CodeRows`, `CodeFiller`, `CodeCollapse`), `CodeDiffLayout` lays out each side, `CodePatch` reads a unified diff, and `CodeBlock` draws rows. Found on the way: four shapes eqc crossed wrong (an array of a union, a tuple return, a local starting null, a function-typed parameter; a negative declared default was #409's to settle), an extended property pattern that read `changes.Count`, a button inside a code surface that never heard its click on the web, a page-wide `Shortcut` answering for the last diff mounted (`Shortcut.FocusScoped` makes a chord the subtree's own, and the editor's ⌘F uses it), and a Mac's function keys reaching the host as the characters they type. The author's review found six more, each fixed (a local annotated in plain JavaScript, a zero-context patch's gaps, F7 past a removed end, the focus a fold's press dropped on the web, a patch line's bare carriage return, a tuple's enum), and the find bar's page-wide Escape is [#457](https://github.com/eQuantic/equantic-ui/issues/457) |
| 3, the engine | delivered by [#618](https://github.com/eQuantic/equantic-ui/pull/618): `CodeCompletion`, the completion of an editor, a session on its controller (§5). It asks its providers once when a word starts (a provider's trigger character, a word started outside a comment or a string, ⌃Space), filters and ranks what they answered on every keystroke with `CodeFuzzyMatch`, asks again only a provider that called its answer incomplete, and drops an answer whose word was left or that a newer request replaced, by its generation, while the request is cancelled (§6); an answer from another thread is posted to the UI thread. The keymap routes the list's keys (the arrows and page keys walk it, Tab accepts, Enter accepts only what changes the text, Escape closes the list alone, ⌃Space asks); accepting writes over the word or the provider's range, as one undo step. The contracts are LSP's, typed (`CodeCompletionContext`, `CodeCompletionList`, resolve, filter text, commit characters, preselection, every kind), and `CodeKeywordCompletionProvider` and `CodeWordCompletionProvider` offer the language's words (`ICodeLanguage.Keywords`) and the document's, read nearest the caret and no more than 50,000 characters of it, since the answer is given before the keystroke returns. An editor starts with no provider, so nothing takes a key until the view, [#297](https://github.com/eQuantic/equantic-ui/issues/297), draws a list. Held by keystroke sequences, Roslyn's answer in the playground recorded as a fixture, and the twin against .NET in the embedded Bun. Found on the way: eqc called a method named `Invoke` as a delegate, named an exception, an interface, an enum and a delegate by their C# names in annotations (one rule, `TsStandIn`, on every path now), and knew nothing of the cancellation trio, now the runtime's; and the shared library's twins were transpiled with three of the SDK's seven implicit usings |
| 3, the view | delivered by [#653](https://github.com/eQuantic/equantic-ui/pull/653): the list an editor draws at the word it completes, drawn by the code surface in the code's own coordinates (§7). It stands one line under the word with its labels lined up with it, or over the line when a page fits only there, and shows as many rows as fit when neither side holds a page, inside the viewport the editor tracks, now sideways as well. Its rows are the code's own lines: a page that follows the selection, a mark that says where the page is in the whole, and on each row the entry's kind as a letter in the colour the code gives what it names, the label with what the word matched in the accent colour, and the detail muted; the selected entry's documentation shows on the side away from the line once its provider resolved it. A press on a row accepts it while the code keeps the keyboard (`Pressable.CanRequestFocus`, Flutter's `canRequestFocus`), and the list is the code input's listbox (`aria-autocomplete`, `aria-controls`, `aria-activedescendant`), its rows options after the code field on Photon. `CodeEditor.Completions` says what an editor completes from: null is the language's words and the document's, an empty list nothing, and a read-only editor nothing whatever it was given. The vocabulary grew `CodeSurface.Options`, `OptionsOrigin` and `HighlightedOption`. Found on the way: a bounded editor's code was as tall as the file, so a press under it landed nowhere ([#599](https://github.com/eQuantic/equantic-ui/issues/599)) and a short file left a list no room; eqc wrote an enum member named `Value` as a read of an object nothing defines ([#631](https://github.com/eQuantic/equantic-ui/issues/631)), and a helper class that takes the build context named a type its module could not import ([#632](https://github.com/eQuantic/equantic-ui/issues/632)). Reported and fenced: Photon lays a bordered box's child over its border ([#629](https://github.com/eQuantic/equantic-ui/issues/629)) and gives a dense row's presses to the row below it, 13dp of a row under a finger and 3dp under a pointer ([#630](https://github.com/eQuantic/equantic-ui/issues/630)), and a null-conditional read is `undefined` in the browser ([#633](https://github.com/eQuantic/equantic-ui/issues/633)) |
| 4, problems and hover | delivered by [#1008](https://github.com/eQuantic/equantic-ui/pull/1008): two sessions on the controller (§5), `CodeDiagnostics` and `CodeHoverSession`. The problems are what the app reports (`CodeEditor.Diagnostics`) and what its providers answer (`ICodeDiagnosticProvider`), asked once typing pauses with one request out at a time and a late answer dropped by its generation (§6), carried through every edit until whoever reported them reports again (`CodeEdit.Carry`, and undo and redo raise the edit they make), and drawn under their range as a wave in their severity's colour or three dots for a hint, the worst error or warning of a line marked in the gutter; F8 and Shift+F8 walk them. The card waits for a pointer to rest (300 ms) or answers ⌘K ⌘I and F8 at once, holds the problems there and then what the hover providers answered, stands over the line it explains, below it when the view has no room, inside the view however far the code slides, and is a polite live region when a key brought it up. It is a note of the code surface (`CodeSurface.Notes`), drawn in the code's own coordinates (§7), and both hosts report a pointer at rest to the model, never while a press is held. Found on the way: `Task.Delay` in the browser ignored its token and read a `TimeSpan` as no delay; an answer that found the same problems asked a parent that builds on them for a build without end; the three new properties never reached the editor a position keeps (a guard for every component's `AdoptConfig` is a task of its own); and on the web the card F8 brought up stood where the view had been before the code slid to the caret. Signature help ([#298](https://github.com/eQuantic/equantic-ui/issues/298)) is the rest of the slice |
| 4, signature help | delivered by [#1009](https://github.com/eQuantic/equantic-ui/pull/1009): the third session on the controller (§5), `CodeSignatureHelpSession`. The panel opens on a provider's trigger character or ⇧⌘Space, asks again while it shows (after 120 ms, at once on a retrigger character), shows the first answer in the order of `Providers` that holds a signature (§6), and leaves the provider to say which signature applies, which argument the caret is on and, by answering none, that it closes. ↑ and ↓ walk the overloads, ⌥↑ and ⌥↓ beside a list, and the arrows are the caret's while a card hides the panel. It is a note of the code surface over the caret's line (§7), on the other side of a completion list, the argument marked in the accent colour, a polite live region. The completion applies each provider's answer as it arrives ([#620](https://github.com/eQuantic/equantic-ui/issues/620)). Found on the way: an app's provider read its default trigger characters as undefined in the browser, and a note exactly as wide as a fractional measure ended its widest line with an ellipsis. Slice 4 is delivered |
| 2, the keymap | delivered by [#1027](https://github.com/eQuantic/equantic-ui/pull/1027): every action a key ran is a `CodeCommand`, and the keymap a table of `CodeKeyBinding`s, the SDK's `KeyChord` to a command, one for each keyboard convention (`CodeKeymap.Defaults`, §2). A chord may name several commands, tried in order until one runs (↓ walks a list, then the panel's overloads, then moves the caret), and a chord of two keys waits for its second half only while its command could run. `CodeEditorController.Execute` runs a command with no key and `CanExecute` says whether it would, for a menu or a palette, and `KeyBindings` (on the controller and on `CodeEditor`) puts an app's bindings over the defaults, a chord bound to `None` going back to the host. A chord names its modifiers exactly, so the combinations the hand-written keymap claimed by accident are the host's. Held by `CodeKeymapBehaviourTests`: every key under every combination of the modifiers, in both conventions, from ten states, pinned first by the hand-written keymap, so the tables changed three chords and only on purpose ([#1010](https://github.com/eQuantic/equantic-ui/issues/1010)) |
| 2, line operations | delivered by [#1033](https://github.com/eQuantic/equantic-ui/pull/1033): ⌥↑ ⌥↓ move the lines the selection takes, the selection with them, ⇧⌥↑ ⇧⌥↓ copy them, ⇧⌘K deletes them, ⌃J joins them as VS Code's `JoinLinesAction` does (every line the selection touches, the next line's leading spaces and tabs gone, one space joining the text, and a no-break space kept as text), ⌘↩ ⇧⌘↩ open a line below and above from anywhere on the caret's, and `SortLinesAscending` and `SortLinesDescending`, which no key runs, order them case aside and then by code unit, the same on both targets where a culture's collation is not. Each is one replacement and one undo step, and `Edit` records the selection it leaves, so redo selects the lines again; the lines a move, a copy, a delete and a sort take are Tab's and ⌘/'s, a selection ending at column 0 leaving that line out. Held by `CodeLinesTests` and, against the twin, `CodeLinesTwinTests`: the joins of the white space .NET and JavaScript disagree on, the sorts of lines whose order only case decides, and seeded sessions over a real file. A move is the line it passes written on the block's other side and deleted where it was, two replacements in one undo step, so a problem on a moved line travels with it ([#1031](https://github.com/eQuantic/equantic-ui/issues/1031)) ([#1011](https://github.com/eQuantic/equantic-ui/issues/1011)) |
| 2, multiple cursors | delivered by [#1068](https://github.com/eQuantic/equantic-ui/pull/1068): `Selections` holds every caret, the primary the one placed last as Rider's is, and the carets that meet are made one as VS Code merges its cursors. ⌥⌘↑ ⌥⌘↓ add a caret above or below every caret, ⌘D the next whole occurrence of the word, ⇧⌘L every one, ⌥ and a press adds or takes away a caret, and ⇧⌥ and a drag select a column; Escape takes the others away before it releases Tab. Every command runs at every caret as one undo step, from the last caret to the first, the carets placed in one pass linear in their number (§5); the line operations run once for each block of carets, Tab, ⇧Tab and ⌘/ are an edit a line, a paste spreads a line to each caret, a completion goes in at every one, and undo puts back every caret through the history's `CodeStep`. An input method composes at the primary; what it commits is typed at every caret. Held by `CodeCursorsTests`, a seeded test among them of every command at carets on lines of their own against the command at one caret alone, by `CodeCursorsTwinTests` against the twin over seeded sessions, by the web surface's keydown, and in a browser. Typing at thousands of carets still copies the document once per caret ([#1067](https://github.com/eQuantic/equantic-ui/issues/1067)) ([#1012](https://github.com/eQuantic/equantic-ui/issues/1012)) |
| 2, snippets | delivered by [#1079](https://github.com/eQuantic/equantic-ui/pull/1079): `CodeSnippet.Parse` reads the Language Server Protocol's snippet syntax as VS Code reads it, never failing, and `CodeCompletionItem.Snippet`, `InsertSnippet` and `CodeSnippetCompletionProvider` insert one at every caret as one undo step. The session, `editor.Snippet`, walks the stops with Tab and ⇧Tab, every place a stop is written selected with it, so a mirror is a caret (#1068's); the active stop grows at its edges and the others are carried as marks, a placeholder typed over takes its nested stops, a choice is the completion's list, and the final stop, Escape (after the panel, before the carets) and a caret that leaves end it. A snippet takes its line's indentation, and its placeholders are washed on both targets. Held by `CodeSnippetsTests`, keystroke sequences of every scenario, and by `CodeSnippetsTwinTests` against the twin over seeded sessions. Transformations are read and dropped ([#1013](https://github.com/eQuantic/equantic-ui/issues/1013)) |
| 5, going to and back | delivered by [#1091](https://github.com/eQuantic/equantic-ui/pull/1091): a session on the controller (§5), `CodeGoTo`, that ⌃G opens on a line and ⇧⌘O on the document's symbols, its text keeping VS Code's `:` and `@`. A line is read as VS Code's "Go to Line" reads it, a visible column after it; the symbols come from `ICodeSymbolProvider` (LSP's `documentSymbol`, through `editor.Symbols`), flattened as VS Code's outline is and filtered by the completion's matcher, the first word against the name and the others against the container. The code is centred on what is read and washed while the caret stays, Enter goes there, Escape gives the view back exactly, a press in the code closes the field where the view stands, and what reaches the code before the field has the keyboard is the field's. `CodeJumpList` hears every move by the rules of VS Code's navigation history, ⌃- and ⌃⇧- walk it, and its places are carried through edits. `RevealInCenter` centres a position in the view the controller now knows, through `ScrollView.Request`, which lets any component scroll its own view after its first frame. Held by `CodeNavigationTests`, `CodeGoToViewTests` on Photon, and `CodeNavigationTwinTests` against the twin over seeded sessions with Roslyn's outline of a real file. Found on the way: an anchored listbox spoke from the field's shell instead of its focused input, an autofocused field put its caret at the start on the web, and eqc left an empty `[]` in a typed local untyped ([#1086](https://github.com/eQuantic/equantic-ui/issues/1086)). Definitions and references are [#1084](https://github.com/eQuantic/equantic-ui/issues/1084) ([#1083](https://github.com/eQuantic/equantic-ui/issues/1083)) |
| 5, definitions and references | delivered by [#1114](https://github.com/eQuantic/equantic-ui/pull/1114): F12, ⌘F12 and ⇧F12 ask `ICodeDefinitionProvider` (LSP's `definition`, `declaration`, `typeDefinition` and `implementation`, one method told which by `CodeDefinitionKind`) and `ICodeReferenceProvider` (`references`) at the caret, through `editor.Definitions` and `editor.References`, every provider at once, the places joined in the document's order, and a request dropped when the caret moves or the text changes. As VS Code's `SymbolNavigationAction`, one place is gone to, its start selected, near the top of the view (`RevealNearTopIfOutsideView`, a fifth of the view above it and five lines at the least) and recorded as a jump; several are listed in the go-to field (#1083's), each row its line with the name marked, the nearest selected, previewed and filtered by what is typed; none is said in a card at the caret; and on the definition itself the references are found instead. F4 and ⇧F4 walk the last list, shown or not. ⌘ over a name is VS Code's `ClickLinkGesture`: the definitions asked at once, the word underlined in the accent colour and the pointer a hand (`ICodeSurfaceModel.CursorAt`), a press and its release on the line going there. A place in another document raises `OpenRequested`. The hosts hand a code surface the modifiers a pointer passes with, read as its keys are, and a hover again when they change at rest; the macOS shell's press read only ⇧ and ⌘, so ⌥ and a press (#1068's) added no caret in a macOS window. Held by `CodeDefinitionsTests`, `CodeDefinitionsViewTests` on Photon, and `CodeDefinitionsTwinTests` against the twin over seeded sessions with Roslyn's semantic model of the engine's own project answering for `CodeGoTo.cs` ([#1084](https://github.com/eQuantic/equantic-ui/issues/1084)) |
| 6, folding | delivered by [#1130](https://github.com/eQuantic/equantic-ui/pull/1130): a session on the controller (§5), `CodeFolding`, that asks `ICodeFoldProvider` (LSP's `foldingRange`, now asynchronous) once the text rests, or the indentation's provider when there is none, and joins the answers as VS Code's `sanitizeAndMerge` does, a late answer and one in which a provider failed changing nothing. The gutter keeps a column of chevrons, buttons named by their lines that leave the keyboard with the code, a folded header shows `⋯`, and the hidden lines take no row (§9's collapse with no placeholder). VS Code's seven keys fold and unfold in both conventions, and a fold never hides what is worked on: the regions are carried through every edit, an edit or a caret reaching a hidden line unfolds it, a fold over a caret moves it to the header's end, and an answer never folds over a caret. A grid with rows of its own, a diff's side, hides no fold. The twin is compared over sixty sessions on a file Roslyn braces ([#1119](https://github.com/eQuantic/equantic-ui/issues/1119)) |
| 6, find and replace | delivered by [#2649](https://github.com/eQuantic/equantic-ui/pull/2649): a session on the controller (§5), `CodeFind`, that holds what is looked for (`CodeSearch`: the text, the case, the whole word, the regular expression), its matches kept by document and search, and the replacement. The bar (`CodeFindBar`) draws it and keeps nothing, and its commands are the keymap's (§2), VS Code's keys in both conventions, so a chord an app rebinds answers in the code and in the bar alike. A pattern is .NET's `Regex` on both targets, which [#1131](https://github.com/eQuantic/equantic-ui/issues/1131) made possible: run over each line by itself, or over the whole text when it can match a line break, and one that cannot be searched says why under the field. Replacing writes over the match the selection is on and goes to the next; replacing all is one undo step, an edit a match while they are few and one edit over the stretch they span when they are thousands. `Shortcut.Convention` is what keeps ⌥⌘F a Mac's and Ctrl+H everyone else's. Held by `CodeFindTests`, `CodeFindBarTests`, `code-find.spec.ts` and 150 seeded sessions run on both sides (`CodeFindTwinTests`) |
| 6, occurrences and rename | delivered by [#1121](https://github.com/eQuantic/equantic-ui/issues/1121): two sessions on the controller (§5). `CodeOccurrences` asks `ICodeOccurrenceProvider` (LSP's `documentHighlight`) once a caret moved by itself has rested on a name for VS Code's 50 ms, one provider at a time and the text's own words last, drops what it shows at an edit and asks nothing while the caret goes from one place shown to another. `CodeRename` is F2: `ICodeRenameProvider` says where the name is and what the new one changes (LSP's `prepareRename` and `rename`), the field stands under the name, Enter writes the document's edits as one undo step, and those of other documents are handed to the app in one call, since the editor holds one. A refusal is said in a card at the caret. Edits that overlap or leave the document write nothing. `CodeTextEdit` is the edit every service answers with from here on, and the find's replacements are made of it. The two washes are the theme's, as weak as they can be seen, since names are read through them. |
| 6, code actions and formatting | delivered by [#1122](https://github.com/eQuantic/equantic-ui/issues/1122): two sessions on the controller (§5). `CodeActions` asks every `ICodeActionProvider` (LSP's `codeAction`) once the caret has rested for VS Code's 250 ms, the problems under it handed over, and joins the answers, the fixes first. What it finds lights a bulb by the line, in its indent or on the empty line beside it and never over the code. A press on it or ⌘. (Ctrl+.) lists the actions in the completion's own list, one that cannot run dimmed with its reason, and one with no edits is completed when it is chosen (`codeAction/resolve`). Its edits are written as a rename's are, the document's as one undo step and those of other documents handed to the app, and then what the app gave it runs. `CodeFormatting` is ⇧⌥F over the document and ⌘K ⌘F over the selections: `ICodeFormattingProvider` (`formatting` and `rangeFormatting`), the first that answers. An answer with the whole text in it is narrowed to the lines and columns that differ, by the diff engine, so the carets, the folds and the view stay on their code. |
| 7, completion | delivered with [#2933](https://github.com/eQuantic/equantic-ui/issues/2933): `eQuantic.UI.Code.CSharp`, whose `CSharpProject` holds a project's files and whose `CSharpFile` is what an editor is handed, a provider of every contract it can answer and of `ICodeCompletionProvider` first. The document comes with the question, and Roslyn is given only the lines that differ. An entry is resolved when it is selected, for its signature, its documentation and the whole of what it writes, so `override` writes a method as a snippet. The types a file does not import are left out until an entry can carry a second edit ([#2947](https://github.com/eQuantic/equantic-ui/issues/2947)). The rest of the slice is [#2935](https://github.com/eQuantic/equantic-ui/issues/2935) to [#2937](https://github.com/eQuantic/equantic-ui/issues/2937) |
| 7, reading | delivered with [#2934](https://github.com/eQuantic/equantic-ui/issues/2934): the same `CSharpFile` answers the hover, the signature help, the definitions, the references, the symbols and the folds. The hover and the places come from Roslyn's public services. The signatures, the symbols and the folds have none, so they are written here, the last two over the syntax alone, and a file that does not compile has both. A parameter says where it stands in its signature (`CodeSignatureParameter.Start`), which a method returning a tuple needs. Where a name occurs in its file waits for the editor's occurrences ([#1121](https://github.com/eQuantic/equantic-ui/issues/1121)) and is [#2935](https://github.com/eQuantic/equantic-ui/issues/2935)'s |

## Fenced, on purpose

- **Proportional fonts.** The code editor's grid is monospaced, and that is what makes every caret,
  selection and decoration arithmetic instead of measurement. A component that wants a proportional face
  is a different component on the same engine: since the spreadsheet's slice 1
  ([#983](https://github.com/eQuantic/equantic-ui/issues/983)) a `CodeGrid` may carry a measurer, and then
  a caret, a band, a press and the place a vertical move aims at are read through the measured width of
  the line's text, which is how the cell's editor, the formula bar and the name box draw an entry in the
  sheet's own type. The code editor carries none.
- **Word wrap** is designed into the view model (a document line may become several visual rows)
  and deliberately not built in the first slices: a wrapped line of code has lost what its
  indentation was saying, and every IDE ships it off.
- **An LSP client in the SDK.** The contracts are LSP-shaped so the adapter is mechanical, but
  spawning and speaking to language servers is the IDE's business, not the component's.
