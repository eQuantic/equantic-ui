# What each pull request added to the served runtime

The runtime the Server embeds and every page loads first, measured before and after each merge on
`main` since its budget was recorded with #1219 (since #2260 that runtime is the core, `runtime.js` and the chunks it
imports statically: [the last section](#measured-again-after-2196-2240) measured every step again), the way `ServedRuntimeBudgetTests` measures it. Written
for #1357, when `main` went over that budget and no merge had been stopped by it.

## How it was measured

At every first-parent commit of `main` from #1219 (2966e8208) to 0.2.0-preview.68 (0efe00df1), 45 in
all, the bundle was built as the Server's `BundleRuntime` target builds it, from
`src/eQuantic.UI.Server`, with the embedded bun of this repository (1.4.3, which no commit of the range
changed):

```bash
bun build ../eQuantic.UI.Sdk/Resources/boot.ts --outdir <dir> --entry-naming 'runtime.[ext]' \
  --sourcemap=external --minify-syntax --minify-whitespace
```

Each `runtime.js` was then compressed with .NET's `GZipStream` at `CompressionLevel.SmallestSize`, the
test's own measure. The method reproduces the test: at 0efe00df1 it gives 324,551 bytes, which is what
the test measured on `main` and what #1365 recorded. At #1219 it gives 320,825, one byte under the
320,826 that #1219 recorded. The runtime has no package dependency, so nothing outside the tree entered a
bundle. The bundles were built on macOS (arm64).

A merge that changed no byte of the bundle is listed only when it touched a source of it (a file under
`src/eQuantic.UI.Runtime/src` other than a test or a fixture, or `boot.ts`). The other 27 merges of the
range changed nothing in it.

## The table

Sizes are gzip bytes, as the budget counts them. Raw is the minified bundle's growth.

| Pull request | Merge | Before | After | Gzip | Raw | What it delivered | In proportion |
|---|---|---:|---:|---:|---:|---|---|
| #1229 | 060d4fb25 | 320,825 | 321,004 | +179 | +333 | an embedded document is handed what its page may use | yes |
| #1235 | 4b2129118 | 321,004 | 321,600 | +596 | +1,555 | a string search says its comparison, and text is written as .NET writes it | yes |
| #1255 | 2d97110f1 | 321,600 | 322,529 | +929 | +4,608 | `GetType()` comparisons, and the twelve argument guards with .NET's own messages | yes |
| #1251 | 7877e6388 | 322,529 | 322,529 | 0 | 0 | an app's icon declared once | yes |
| #1316 | 2a4319589 | 322,529 | 322,529 | 0 | 0 | a Server Action authorized by a page's rule | yes |
| #1184 | 65c386dd0 | 322,529 | 322,529 | 0 | 0 | the runtime's test tooling past eleven advisories | yes |
| #1248 | afb053599 | 322,529 | 322,850 | +321 | +1,034 | an enum held at its underlying type's width, a 64-bit one as a BigInt | yes |
| #1257 | c17410bde | 322,850 | 322,867 | +17 | +63 | a Photon field keeps what was typed | yes |
| #1282 | 8d157899a | 322,867 | 322,905 | +38 | +455 | a pressed fill as its surface's Pressed diff, across 22 transpiled components | yes |
| #1233 | 39684a3d4 | 322,905 | 323,072 | +167 | +697 | a container sees through a component to what only it can place | yes |
| #1348 | 4de634269 | 323,072 | 323,072 | 0 | 0 | a twin says the type C# declared (types only) | yes |
| #1350 | c5c8c3669 | 323,072 | 323,072 | 0 | 0 | a class's twin passes the type check (types only) | yes |
| #1283 | 010543f29 | 323,072 | 323,442 | +370 | +1,601 | a hot reload hydrates the page when the server took the edit | **no**: dev-only code in every production page, #1359 |
| #1325 | d88e19a44 | 323,442 | 323,496 | +54 | +191 | the Content-Security-Policy as a builder setting | yes |
| #1341 | 70d8dfb27 | 323,496 | 323,994 | +498 | +1,601 | a page offers a file it made for the person to save | yes |
| #1338 | 11ee6d152 | 323,994 | 324,277 | +283 | +864 | a link's scheme allowed by a list, and a style element's text kept inside it | yes |
| #1345 | 9014ee883 | 324,277 | 324,551 | +274 | +1,344 | the same screens draw alike on the web and on Photon | yes |
| **all** | | **320,825** | **324,551** | **+3,726** | **+14,346** | | |

#1338 took `main` over the ceiling the test allows, floor(320,826 × 1.01) = 324,034, and #1345 took it
further. Neither growth is out of line with what its pull request did: the runtime crossed its ceiling
by the sum of eleven growths, every one but #1283's in line with what it delivered, and no test job
gated a merge at the time (#1357 says why).

## The one growth out of proportion

#1283's 370 bytes are code a production page never runs. `boot.ts` imports the dev loop statically
(`dev/error-overlay`, `dev/hot-reload-state` and what they pull in) and decides at run time whether to
use it, so every growth of the dev loop is paid by every page an app serves. bun's metafile of the same
build puts the dev modules at 29,920 of the bundle's 1,296,538 bytes, about 7 KB of gzip, before the
boot's own hot-reload half. That is #1359, a Bug under #1174, whose fix serves the dev loop as a module
of its own that the boot imports only when the server says it is on.

## What a change costs from here

The runtime is one bundle, so a feature added to it is paid by every page of every app, whether the app
uses it or not. #1341's file saver is the plainest case: in proportion with what it delivered, and loaded
by pages that never offer a file. That is the design, not a defect of any one pull request, and the
budget is what makes each such cost a decision. Since #1489 a change records a delta of its own,
`Budgets/served-runtime/<branch>.json` with `deltaBytes` and `bought`, beside the base the last release
folded, and the test holds the runtime to the base and every delta: two changes that each crossed the
ceiling used to rewrite the one number and conflict on it, as the sections below show. Since #1922 every
change that grows the runtime records one, however small, and so does one that shrinks it, and what it records
is the bytes it moved it by against the commit it is measured from, built there as BundleRuntime builds it: growth under the 1% margin
passed unrecorded, and the first change past it was handed everyone's bytes, as the section since #1852
shows. The 1% stays as the margin for measurement noise. A release folds the deltas into the base
(`./scripts/fold-runtime-budget.sh`) and writes each as a row of this page, under its version, with the pull
request that added it.

## Since the record of #1405

#1405 recorded 328,530 bytes, measured on a `main` that did not have #1482 yet; its own merge
(28a4f7fb0), over a `main` that did, measures 329,095. #1482 grew the bundle by 577 bytes (322,053 to
322,630), which accounts for the gap. From that merge, the bundle was measured as above at every
first-parent commit of `main` that touched a source of it, and #1458 over `main` at 1973005e6, the
state that crossed the ceiling, floor(328,530 × 1.01) = 331,815. #1499 touched no source of it.

| Pull request | Merge | Before | After | Gzip | Raw | What it delivered | In proportion |
|---|---|---:|---:|---:|---:|---|---|
| #1497 | f297815d4 | 329,095 | 329,524 | +429 | +963 | a gesture on the web reads the space its surface's offset moves in | yes |
| #1408 | 1973005e6 | 329,524 | 331,014 | +1,490 | +5,842 | a theme slot reaches a component in order, crosses to the browser, and the Button and the control ladder read theirs | yes |
| #1458 | | 331,014 | 331,839 | +825 | +2,595 | a table takes what is left of its scroller, measured on both targets | yes |
| **all** | | **329,095** | **331,839** | **+2,744** | **+9,400** | | |

#1458 took the bundle 24 bytes over that ceiling and did not record it: #1472, about to merge, was
recording the budget again over all of the above.

## Since the record of #1472

#1472 recorded 332,993 bytes before it merged; its merge (4b82ea5c9) measures 333,519. From that merge,
the bundle was measured as above at every first-parent commit of `main` that touched a source of it, up to
#1501's record. #1433 recorded the budget again at 337,565 bytes, also before it merged; its merge
(92b0af2a8) measures 339,508, under that record's ceiling, floor(337,565 × 1.01) = 340,940.

| Pull request | Merge | Before | After | Gzip | Raw | What it delivered | In proportion |
|---|---|---:|---:|---:|---:|---|---|
| #1502 | 651a0567f | 333,519 | 334,283 | +764 | +3,646 | a value held as object keeps the type its answers depend on (the runtime's type marks) | yes |
| #1428 | 4cd212fba | 334,283 | 336,243 | +1,960 | +8,337 | the surfaces, menus, notices, progress and cards read their theme slots | yes |
| #1384 | 64cd02bf2 | 336,243 | 336,251 | +8 | +42 | contrast levels resolve beside the theme mode, from the system's own setting | yes |
| #1433 | 92b0af2a8 | 336,251 | 339,508 | +3,257 | +12,772 | navigation and collections read their theme slots, and the document's style becomes one | yes |
| #1520 | fbde35b8a | 339,508 | 339,521 | +13 | +44 | a new key is made without a pass over the old list | yes |
| #1521 | be8b33109 | 339,521 | 340,025 | +504 | +2,484 | a Select groups its options, on the web and on Photon | yes |
| #1501 | 621f63310 | 340,025 | 341,447 | +1,422 | +4,392 | the browser builds through the element engine, and server data is keyed by a component's position | yes |
| **all** | | **333,519** | **341,447** | **+7,928** | **+31,717** | | |

The theme slots (#1428 and #1433) are the largest share since #1472: a feature every page with a themed
surface uses. #1501 took the bundle 507 bytes over #1433's ceiling and recorded the budget again.

## Since the record of #1501

#1501 recorded 341,447 bytes, and its merge (621f63310) measures exactly that. From that merge, the
bundle was measured as above at every first-parent commit of `main` that touched a source of it, up to
#1500's record.

| Pull request | Merge | Before | After | Gzip | Raw | What it delivered | In proportion |
|---|---|---:|---:|---:|---:|---|---|
| #1495 | 1b41cdc80 | 341,447 | 342,575 | +1,128 | +3,922 | the browser keeps a node's state on its position | yes |
| #1515 | 72ec4a5d9 | 342,575 | 343,496 | +921 | +2,984 | an app's layout stays mounted across client navigations | yes |
| #1500 | ac5a0975c | 343,496 | 346,041 | +2,545 | +9,518 | a dirty element in the browser lowers its own subtree | yes |
| **all** | | **341,447** | **346,041** | **+4,594** | **+16,424** | | |

#1500 took the bundle over #1501's ceiling, floor(341,447 × 1.01) = 344,861, and recorded the budget
again.

## Since the record of #1500

#1500 recorded 345,013 bytes before it merged; its merge (ac5a0975c) measures 346,041, under that
record's ceiling, floor(345,013 × 1.01) = 348,463. #1458 was measured over `main` at ac5a0975c.

| Pull request | Merge | Before | After | Gzip | Raw | What it delivered | In proportion |
|---|---|---:|---:|---:|---:|---|---|
| #1458 | | 346,041 | 346,847 | +806 | +2,595 | a table takes what is left of its scroller, measured on both targets | yes |

#1458 stays inside #1500's ceiling, 1,616 bytes under it, and records nothing. Its 806 bytes are the
table's fit, the same 2,595 raw bytes it added over 1973005e6 above, which gzip packs a little
differently beside different neighbours.

## Since the base of #1489

From #1489 the budget is the base the last release folded, 357,702 bytes, and a delta per change. `main`
at 62e5680d2 measures 357,984, inside that base's 1%.

| Pull request | Merge | Before | After | Gzip | Raw | What it delivered | In proportion |
|---|---|---:|---:|---:|---:|---|---|
| #1584 | | 357,984 | 361,698 | +3,714 | +29,011 | a LINQ query runs when it is walked, and a list changed while it is walked throws, as .NET's do | yes |
| #1620 | | 370,922 | 372,479 | +1,557 | +5,069 | a date is written and read in the calendar of its culture, th-TH's Thai Buddhist years, fa-IR's Persian calendar and ar-SA's Um Al Qura, as .NET counts them | yes |

It records a delta of 3,996 bytes, measured against the base rather than against `main`, which had grown
282 bytes past it. It is the largest single growth the runtime has had, so it answers the three
questions a reader asks of it.

**What the bytes buy.** An app observes two things it did not before. A query's callbacks run when the
query is walked, one element at a time and only as far as its answer: a `Where` then a `Select`
interleave, `Any`, `First` and `Take` stop where they answer, and a query made before an `Add` reads the
added element (#685). And a list changed while a `foreach`, a query or `List.ForEach` walks it throws
.NET's `InvalidOperationException`, where the walk went on, and a loop that added as it went never ended
(#863).

**Where they go.** The LINQ walker, `utils/query.ts`, is about 1.9 KB of the 3,714 (1,990 gzipped on its
own). `List<T>`'s version is the rest, about 1.8 KB: its module, `utils/list-version.ts` (757 on its own),
and the 754 call sites the runtime's transpiled components now write through it (398 `listAdd`, 146
`listWalk`, 105 `sequenceWalk`, 64 `listClear` and 41 `listSet`), which cost 1,076 bytes against the inline
forms they replaced, measured by writing them back and bundling again.

**Why not smaller.** Three cheaper shapes were weighed, and none keeps .NET's semantics for less:

- *The version paid only by the lists that are enumerated.* Only the writes can move. A walk is the
  enumeration itself, so its 251 call sites stay, and an element written through the indexer cannot be
  seen on an array without a Proxy, so `listSet` stays. Writing `Add` and `Clear` back inline (`push`,
  `splice(0)`) and letting a list's first walk install the version on that list saves 459 bytes, measured,
  before the installer's own code is paid back, and it gives every walked list an own `push` property, a
  change of shape on the runtime's busiest arrays. About 0.1% of the runtime, for that risk: not taken.
- *The walker in a module only the pages that use LINQ load.* Nine of the runtime's own components use
  it, `Dialog` and `Select` among them, and `seq` recognizes a query for every LINQ helper, so nearly
  every page would load that module. It would save nothing.
- *A walker that walks one way.* Each operator walks pulled, by a generator, for a `foreach`, and pushed,
  a call per element, for `ToList`, `Count`, `First` and the others. A chain of generators cost five to
  nine times what the array methods did, measured when the walker was written, so the pushed half is what
  keeps a query's cost near theirs.

#1620 is measured against `main` at 84e9b1381. Its 1,557 bytes are `utils/calendar.ts` (1,629 gzipped on its
own, the Gregorian arithmetic `datetime.ts` already carried included) and the reader's and the writer's
calls into it. The calendars' data is not in the runtime: a culture's format data carries its own
calendar, measured by the server from .NET's (`CalendarBridge`), so only a page in a Persian or an Um Al
Qura culture pays for that calendar's months: 385 bytes gzipped of fa-IR's data and 516 of ar-SA's. The
Persian calendar's arithmetic in .NET computes each year from the equinox; carried in the runtime, every
page would pay for it.

## Since the record of #1852

`main` grew 3,907 bytes past the base and its deltas from #1852's record to f79bec9da without a change recording
them: each merge stayed inside the ceiling of its day, floor(390,447 × 1.01) = 394,351 before #1884's delta and
floor(395,786 × 1.01) = 399,743 after it, until #1913, whose own 106 bytes met the second (#1922). #1852's merge (187ac4540) measures 390,447, the base and its own delta exactly, so the
rows start there, measured as this page's tables are, at every first-parent merge that touched a source of the bundle.
The method reproduces `main` at f79bec9da byte for byte: 399,693. #1880 and #1901 changed no byte of it.

| Pull request | Merge | Before | After | Gzip | Raw | What it delivered | In proportion |
|---|---|---:|---:|---:|---:|---|---|
| #1871 | b7490b4fb | 390,447 | 390,955 | +508 | +2,212 | a month grid stops at its calendar's range | yes |
| #1879 | 5d6ec6a1c | 390,955 | 391,019 | +64 | +324 | a pager speaks the reader's language | yes |
| #1891 | 4ddb84f60 | 391,019 | 391,611 | +592 | +1,808 | uploads hold many files at once and several instances of an app | yes |
| #1888 | a53d40924 | 391,611 | 391,673 | +62 | +232 | a table pan's click guard leaves with its click or its table | yes |
| #1895 | 2dda360cc | 391,673 | 393,360 | +1,687 | +7,177 | a component builds its child against the box its parent gives it | yes |
| #1884 | 3187a51df | 393,360 | 398,769 | +5,409 | +21,893 | a gesture of the app's own is recognized, in one arena with the SDK's | yes |
| #1896 | f9b004ca6 | 398,769 | 398,836 | +67 | -111 | a hold's, a drag's, a lost press's and a pan's click guards are one owned guard | yes |
| #1902 | 90f1d61fa | 398,836 | 399,183 | +347 | +1,065 | content takes the look its component hands down, and a string is a node | yes |
| #1908 | 96323817f | 399,183 | 399,202 | +19 | +91 | Photon fills an even-odd shape by its rule, as the web does | yes |
| #1917 | 525c9bf3f | 399,202 | 399,693 | +491 | +2,571 | inputs and pickers take a style of their own, and builders for what they repeat | yes |
| **all** | | **390,447** | **399,693** | **+9,246** | **+37,262** | | |

#1884 grew 5,409 bytes and recorded 5,339, so 70 of its bytes are among the 3,907. The rest is the nine other merges'
growth, and the 3,907 are recorded as an entry of their own, `Budgets/served-runtime/main-growth-to-f79bec9da.json`,
rather than inside the delta of the change that met the ceiling, so each delta says what its own change bought.

Two older facts the same measurement shows. #1852's record held growth that was not its own: its 4,530 bytes, measured
against the base, took in the 3,685 that the merges before it had grown past the base, since its own merge grew the
bundle by 845. And 0.2.0-preview.72 (a27703d6a), whose release folded the base of 385,917, already measured 388,072,
2,155 bytes over it.

## The record of #1913

| Pull request | Merge | Before | After | Gzip | Raw | What it delivered | In proportion |
|---|---|---:|---:|---:|---:|---|---|
| #1913 | e4f1de44e | 399,693 | 399,799 | +106 | +301 | a static generic class keeps its statics per closed type | yes |

#1913 is measured against `main` at f79bec9da, which stood 50 bytes under the ceiling of the base and its two
deltas, floor(395,786 × 1.01) = 399,743. Its 106 bytes are `statics` in `utils/closures.ts`, the object it makes
once per closed type of a static generic class, which keeps that type's statics and its type initializer apart
from every other closed type's, as .NET does (#1855). They are the helper's least shape: a mark of the closed type
on that object, which nothing reads, was dropped to reach them. It records its own 106 bytes as its delta. The 3,907
bytes `main` had grown past the base and its deltas without crossing the ceiling are other pull requests' growth,
recorded as the entry of their own above.

## The deltas 0.2.0-preview.73 folded

The base went from 385,917 to 399,799 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-gesture-of-the-apps-own-is-recognized` | #1884 | +5,339 | An app's own gesture recognizers (#1563): the arena and its router written once in C# and run transpiled, the recognizer and its factories, RawGestureDetector's lowering, and the document's arena controller with the SDK's gestures as members |
| `feat-text-runs-right-to-left-and-the-web-mirrors` | #1852 | +4,530 | Text direction on the web (#1568): TextDirection and Directionality in the vocabulary, the direction a component reads from its context, start and end written as logical CSS by the browser's lowering, and a culture switch that sets the document's dir. |
| `fix-a-generic-classs-statics-are-kept-per-closure` | #1913 | +106 | A static generic class's statics per closed type (#1855): the runtime's statics, one object per closed type made from the class on first use, with its own type initializer state, measured over main at f79bec9da. |
| `main-growth-to-f79bec9da` | #1923 | +3,907 | The growth main made past the base and its deltas without recording it, by first-parent merge from #1852's record (187ac4540) to f79bec9da, each measured as docs/SERVED-RUNTIME-GROWTH.md builds its tables: #1871 508, #1879 64, #1891 592, #1888 62, #1895 1,687, #1884 70 (of its 5,409, past the 5,339 it recorded), #1896 67, #1902 347, #1908 19, #1917 491. |

## The deltas 0.2.0-preview.74 folded

The base went from 399,799 to 404,333 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-texture-tiles-behind-a-surface` | #1950 | +3,203 | A box paints a list of patterns (#1937): the pattern classes and their refusals, the tile's SVG writer and data URL table, the seven background lists and the mode and contrast variants, and the More legs the twin's colour tokens now carry. |
| `feat-icons-gestures-and-keys-follow-the-direction` | #1921 | +390 | The browser reads the direction where an element sits (readsRightToLeft): a horizontal drag, a sortable list, the arrow keys of an adjustable and a grid, and a horizontal scroll offset follow it, and a glyph that matches the direction turns (#1569) |
| `feat-navigation-takes-a-style-and-builders` | #2000 | +449 | a navigation component takes a style of its own and builders for its parts |
| `fix-a-date-pickers-calendar-stays-in-the-viewport` | #1944 | +355 | An anchored panel stays inside the viewport on the web (#1933): the runtime measures the panel CSS placed after each pass, on reach and on resize, and moves it by its translate, 8dp from the edge. |
| `fix-a-select-is-named-by-its-label` | #1936 | +119 | a Select's label: drawn above the field and the combobox's name on every target (#1838) |
| `fix-a-select-label-of-spaces-names-nothing` | #1994 | +20 | a Select's blank label names nothing, and UI.select hands labelHidden on (#1988) |
| `fix-a-twin-passes-the-runtimes-strict-tsc` | #2007 | -2 | a twin passes the runtime's strict tsc, and an unread parameter already led by an underscore keeps its one (#1991, #1992) |

## The deltas 0.2.0-preview.75 folded

The base went from 404,333 to 410,272 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `build-the-sdk-writes-csharp-15-on-dotnet-10` | #2028 | -1 | the code keymap leaves a default out with a labeled continue instead of a flag (#2018) |
| `feat-a-component-lays-out-its-children-in-csharp` | #2046 | +2,148 | A component lays out its children with a delegate written in C#, which the browser runs after its layout (#1556) |
| `feat-a-part-names-or-describes-its-nameable` | #2041 | +1,153 | the parts that name and describe a dialog, a group or a field, on every target (#1916) |
| `feat-a-server-action-validates-its-arguments` | #2036 | +578 | A Server Action refused by its arguments throws ServerValidationException, and a form puts its messages on its fields (#1984) |
| `feat-a-subtree-fades-along-a-gradient` | #2042 | +1,153 | the twin of the opacity mask: OpacityMask with OpacityGradient, LinearOpacityGradient, RadialOpacityGradient, OpacityStop and RadialExtent, which an app names to fade a subtree along a gradient (#1938), and the lowering that writes its mask-image |
| `feat-buttons-selection-and-progress-take-a-style-of-their-own` | #1999 | +207 | eleven components of the buttons, selection controls and progress family take a style of their own, and a radio group takes an option builder |
| `fix-a-calendar-header-fits-its-column-and-starts-where-the-app-says` | #2029 | +386 | A calendar's short day names in the culture data (shortestDayNames), a leaving modal layer dropping its trap markers so the focus goes back to its opener, and the date picker's sheet arm (#2019, #2020) |
| `fix-a-cast-of-an-enum-typed-any-passes-strict-tsc` | #2039 | +22 | A calendar reads its week start as (int)day again, a number no day has falling back to the culture's week, where it was a switch over the seven days (#2025) |
| `fix-a-theme-colour-is-rewritten-once-in-a-composite-value` | #2049 | +65 | The atomizer's map reads a composite value once, start to end, so a theme colour's fallback is never rewritten again into another role's variable (#2009) |
| `fix-an-app-tokens-higher-contrast-colours-reach-the-web` | #2013 | +228 | An app token's More pair behind the contrast toggles: tokenValue, the atomizer's map (whole values first, colours with a More pair first) and the canvas painter's Standard pair (#1951) |

## The deltas 0.2.0-preview.75 folded

The base went from 410,272 to 410,386 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `fix-the-browser-vocabulary-carries-the-custom-layouts` | #2059 | +114 | the custom layouts' factories and node kinds, which #1556 recorded but whose generated twins reached main from main's side of a merge, and the three wrappers the browser's layerCore did not see through (#2056) |

## The deltas 0.2.0-preview.76 folded

The base went from 410,386 to 421,453 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-framed-page-speaks-to-its-host` | #2079 | +1,525 | A WebFrame and the page in it talk: the frame's channel, its envelope, the browser's IFrameHost, and the refusal of a frame that talks without its origin (#2078) |
| `feat-a-mask-engine-answers-what-dotnet-answers` | #2075 | +7,080 | the mask engine held to .NET's MaskedTextProvider, its editing and history, and a text entry's formatter (#1966) |
| `feat-a-picker-is-named-by-its-drawn-title` | #2064 | +1,144 | a combobox is named by the part beside it, so a picker and a select are named by their drawn title (#2061) |
| `feat-buttons-selection-and-progress-take-the-developers-content` | #2076 | +202 | buttons, chips, checkboxes and radio groups take the developer's own content (#1607): the content look of five controls, a chip's avatar and the words crossing as nodes |
| `feat-inputs-and-pickers-take-the-developers-content` | #2063 | +820 | the fields name and describe their entry through the title and caption parts, take a semantic label, refuse a hidden title without one, and read a text through its plain content; the naming parts claim a self-named control against the naming parts alone (#1609) |
| `feat-lists-and-tables-take-a-style-of-their-own` | #2084 | +296 | lists and tables take a style of their own (#1614): nine components read their family's slot under their own, a list lays its style over its rows, and a table's headings and cells take builders |

## The deltas 0.2.0-preview.76 folded

The base went from 421,453 to 421,473 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-lists-and-tables-take-the-developers-content` | #2089 | +20 | lists take the developer's own content (#1615): a row's title and subtitle, an accordion's header and a revealed action are nodes drawn in the look their component states |

## The deltas 0.2.0-preview.77 folded

The base went from 421,473 to 421,762 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-dialogs-menus-and-notices-take-a-style-of-their-own` | #2071 | +289 | thirteen components of the dialogs, menus and notices family take a style of their own, and a menu takes an item builder |

## The deltas 0.2.0-preview.78 folded

The base went from 421,762 to 421,881 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-number-field-can-take-a-sign` | #2107 | +42 | two signed kinds of entry, their keyboard on the web, and the money and number inputs asking for them below zero (#2077) |
| `fix-an-uploads-refusal-speaks-the-pages-language` | #2106 | +77 | An upload's refusal in the page's culture: SdkStrings.uploadRefused with the formats and size helpers it shares with the hint, an upload's refusal kind, and the creation's address naming the page's culture (#2026) |

## The deltas 0.2.0-preview.79 folded

The base went from 421,881 to 424,700 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-block-lands-where-it-is-dropped` | #2121 | +2,810 | DropZone and DragItem (#2117): the zone controller that carries a block over a grid by pointer, finger and keyboard, the zone lowering, the transpiled ZonePlacement, and keeping a carried item dimmed across the app's builds |
| `fix-a-field-that-takes-a-negative-always-opens-the-minus` | #2116 | +9 | autocorrect off on every value field, and the inputs' sign read from a minimum of zero or more (#2115) |

## The deltas 0.2.0-preview.80 folded

The base went from 424,700 to 426,283 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-part-takes-a-name-as-flutters-semantics` | #2162 | +108 | a part named by its author (#1935): the Semantics twin, its lowering to an img host named by its label, and a merge that reads a part named by its author as one part |
| `feat-a-sliver-protocol-runs-a-scroll-view` | #2154 | +1,360 | a scroll view composed of slivers: the sliver protocol, CustomScrollView and SliverList, on which ListView is rebuilt (#2065) |
| `feat-dialogs-and-notices-take-the-developers-content` | #2104 | +177 | dialogs, notices, the empty state, the avatar and the tooltip draw the developer's own node in boxes that state the look their text had, a dialog's title is the part that names it, and a tooltip's description follows the words of its lowered panel (#1613) |
| `feat-navigation-takes-the-developers-content` | #2157 | -160 | Navigation takes the developer's own content (#1611): the bar, the rail and the app bar stop building their own glyph and title text and stop refusing a fourth action, which costs less than the heading merge's phrasing check and level guard add |
| `fix-an-atomic-class-is-never-a-gate` | #2134 | +121 | An atomic class is never named as an adaptive gate's, and the runtime reads a gate's name only as the writers spell one, so a style whose hash starts vc, vm or vx no longer breaks hydration or hides its element (#2133). |
| `fix-the-shortcut-factory-reaches-every-knob` | #2155 | -23 | Saved: the components that set a shortcut's focus scope or enabled pass them as constructor arguments, where each call built a config object (#2074). |

## Measured again after #2196 (#2240)

Since #2260 the runtime a page loads first is not one file. It is the CORE: `runtime.js` and the chunks it imports
statically, the `closure` that `runtime.modules.json` lists beside it, seven files at `b0bda507e`. Every number below
that names "the runtime" is that closure. Before #2260 it is the one `runtime.js`.

### How it was measured

On 2026-12-12, on macOS (arm64), from the tree of `b0bda507e` (the merge of #2271). Each commit's runtime was built as
that commit's own Server built it:

- before #2260, the one `runtime.js`, by the embedded bun (1.4.3, which no commit of the range changed) with the
  arguments of that commit's `BundleRuntime` target: `--minify-syntax --minify-whitespace`, plus
  `--minify-identifiers --keep-names` from #2199 on;
- from #2260 on, the set that commit's own eqc builds (`eqc runtime-set`, eqc built from that commit in Release),
  whose core is the `closure` its `runtime.modules.json` lists. `ChangeGrowth.BundleAt` builds a commit's runtime the
  same way.

Each file of a core was then measured alone and the sizes summed, since the server answers each file on its own: its
raw bytes, `gzip -9 -n` (Apple gzip 487.40.2) and `brotli -q 11` (brotli 1.2.0). The method reproduces the release:
the `runtime.js` that 0.2.0-preview.80 published (the package's `tools/runtime/runtime.js`) and the one rebuilt from
its commit, `f10e964e5`, are the same 1,735,683 bytes, and they measure 425,369 gzip and 336,697 Brotli, the numbers
#2194 recorded. The budget measures the same core with .NET's `GZipStream` at `SmallestSize`
(`ServedRuntimeBudgetTests`), so its bytes differ from `gzip -9` by a few hundred: this table is for comparing the
steps, and the budget is the guard.

### The runtime at each step

Each step is measured at its merge on `main` and at the commit before it, so its own change is the difference
between the two rows. What moved the runtime between two steps is the other merges of the range.

| Commit | What it is | Files | Raw | gzip -9 | Brotli -11 |
|---|---|---:|---:|---:|---:|
| `f10e964e5` | 0.2.0-preview.80, as published | 1 | 1,735,683 | 425,369 | 336,697 |
| `de7ea0afd` | before #2199 | 1 | 1,736,844 | 425,531 | 336,899 |
| `17f6821ec` | #2199: every local named short, every class and function keeping its name | 1 | 1,300,896 | 363,988 | 292,751 |
| `c446e76e9` | before #2205 (#2187's lifecycle and #2206's typed cells came between) | 1 | 1,321,590 | 370,015 | 297,410 |
| `284025933` | #2205: a lowering strategy per node kind | 1 | 1,324,662 | 371,352 | 298,124 |
| `f8b2ad129` | before #2236 (#2231's formulas came between) | 1 | 1,334,929 | 373,680 | 300,046 |
| `14e1e7fb3` | #2236: one concept written once | 1 | 1,333,962 | 371,587 | 299,713 |
| `b17a1d79e` | #2242, #2196's first slice: a stateless static class crosses as functions | 1 | 1,335,898 | 372,376 | 300,676 |
| `6902143ae` | before #2260 | 1 | 1,336,469 | 372,604 | 300,985 |
| `784b53c9c` | #2260, the second slice: the runtime is a set, and the code editor's family leaves the core | 4 | 1,311,335 | 365,471 | 301,800 |
| `413918e2c` | #2270, the third slice: the component library leaves the core | 7 | 574,475 | 179,679 | 155,025 |
| `b0bda507e` | #2271, the fourth slice: the document preloads its graph | 7 | 574,475 | 179,689 | 155,027 |

Each step's own change: #2199 −61,543 gzip (−44,148 Brotli), #2205 +1,337 (+714), #2236 −2,093 (−333), #2242 +789
(+963), #2260 −7,133 (+815: four files compressed apart lose more to Brotli than the 25,134 raw bytes it took out),
#2270 −185,792 (−146,775), and #2271 none: it changes the document, not the runtime. The 10 gzip bytes between
`413918e2c` and `b0bda507e` are #2267's, which renamed the core's chunks without changing a raw byte.

From 0.2.0-preview.80 to `b0bda507e`, the runtime a page loads first went from 1,735,683 to 574,475 bytes raw
(−66.9%), from 425,369 to 179,689 gzip (−57.8%) and from 336,697 to 155,027 Brotli (−54.0%).

### What a page downloads

`scripts/measure-page-downloads.py http://127.0.0.1:<port> --check-preloads --json <file>` against
`samples/DefaultUIDashboard`, built in Release and run with `dotnet run --no-build --no-launch-profile` and
`ASPNETCORE_ENVIRONMENT=Production` (without `--no-launch-profile`, `dotnet run` takes the launch profile's
Development). The script follows the static import graph the browser follows and fetches each module once per
encoding, so its sizes are the bytes the server answers, and the core is part of every first load. The before is
`147d61f9a`, `main` before #2196, measured by #2242 the same way
([its design](../openspec/changes/archive/2026-12-11-sdk-components-1-a-stateless-static-class-crosses-as-functions/design.md)).
Navigation is what the page adds when the browser arrives from `/`.

| Route | First load before: raw, gzip, Brotli, modules | First load at `b0bda507e` | Navigation from `/` before | Navigation at `b0bda507e` |
|---|---|---|---|---|
| `/` | 1,362,548 · 551,102 · 454,790 · 4 | 721,708 · 323,601 · 272,339 · 65 | 0 | 0 |
| `/code` | 1,356,450 · 549,662 · 453,370 · 4 | 947,311 · 402,433 · 336,328 · 50 | 22,324 · 8,787 · 8,025 · 1 | 327,588 · 129,260 · 107,957 · 20 |
| `/sheet` | 1,336,543 · 542,112 · 446,401 · 4 | 1,049,362 · 437,683 · 366,268 · 52 | 2,417 · 1,237 · 1,056 · 1 | 429,920 · 164,730 · 138,113 · 23 |
| `/markdown` | 1,338,641 · 543,571 · 447,567 · 4 | 713,621 · 316,956 · 266,395 · 64 | 4,515 · 2,696 · 2,222 · 1 | 89,145 · 40,880 · 35,468 · 29 |
| `/azulejo` | 1,357,038 · 548,063 · 451,772 · 6 | 641,198 · 279,171 · 233,733 · 30 | 22,912 · 7,188 · 6,427 · 3 | 21,756 · 6,218 · 5,578 · 1 |

A first load is lighter on every route, by 41% gzip on `/` and `/markdown`, 49% on `/azulejo`, 27% on `/code` and
19% on `/sheet`, the page that builds the spreadsheet and the formula editor's engine. Navigation costs more where a
page reaches what `/` does not, because `/` no longer downloads the whole library ahead of it; a visit that lands on
`/` and then opens `/sheet` downloads 488,331 bytes gzip in all, less than `/` alone before #2196 (551,102). All 32
routes preload exactly their first load's modules (`--check-preloads`).

The tables #2196's four slices wrote in that design agree with this measurement. On 30 of the 32 routes every raw
size is the same byte for byte, and gzip and Brotli move by at most 13 and 24 bytes, the server compressing renamed
chunks. `/sheet` (+7,939 raw, two more modules) and `/table` (+2,130 raw) are larger because #2267 (`b0bb7040c`)
merged after the fourth slice was measured on its branch: it grew the sheet engine's module from 67,111 to 68,934
bytes, added four of its modules, and changed the formula bar, the name box, the status bar and the spreadsheet, which
both routes reach.

### Blazor's first script, measured the same day

A Blazor Web App with Server interactivity (`dotnet new blazor --interactivity Server`, published with
`dotnet publish -c Release`), built with the SDK this repository's `global.json` selects: `10.0.101` rolled forward to
10.0.301 on this machine, whose `Microsoft.AspNetCore.App.Internal.Assets` is 10.0.9. Measured as the runtime above:

| File | Raw | gzip -9 | Brotli -11 |
|---|---:|---:|---:|
| `blazor.web.js` (10.0.9) | 200,538 | 54,980 | 47,537 |
| `blazor.server.js` (10.0.9) | 165,098 | 44,131 | 38,548 |

#2194 recorded 246,229, 67,142 and 58,019 for `blazor.web.js` on 2026-12-10. That is the file of .NET 11.0.0
(`Microsoft.AspNetCore.App.Internal.Assets` 11.0.0, measured again today: the same three numbers), which an SDK outside
`global.json`'s pin selects; the .NET 10 the repository pins ships the smaller file above. These are the sizes of one
script each. What a whole page costs against Blazor, the bytes to interactive and the first working click, is the
benchmark's (`benchmarks/`), not this page's.

### The Native AOT row and the app lifecycle, on `main`

Read from CI's run of `b0bda507e` on `main` (run 48907303377, green):

- **Native AOT, Windows** (`aot-windows`): `samples/PhotonDesktop` published with
  `dotnet publish -r win-x64 -c Release -p:PublishAot=true`, through `eQuantic.UI.Sdk.Native` and the Win32 shell
  (`eQuantic.UI.Native.Shell.Windows`). `scripts/check-aot-warnings.cs` counted 0 `IL2xxx`/`IL3xxx` warnings in the
  publish's log, against a baseline (`scripts/aot-warnings.baseline.txt`) that holds no entry. The image then ran:
  it presented 120 frames through the Reference backend (the runner has no Vulkan driver), built 124 accessibility
  elements and exited 0 in 12 s (`scripts/check-aot-image.cs`).
- **The app lifecycle** (#1566, #2232), one relay whose walk `AppLifecycleRelayTests` holds on every runner, and each
  target reporting into it:

| Target | What it reads | What CI runs on `main` |
|---|---|---|
| Web | the page's visibility, focus, freeze and the back-forward cache | `app-lifecycle.spec.ts` (`test-runtime`), `AppLifecycleFixtureTests` (the twin answers as the C# relay) |
| Windows | `WM_SHOWWINDOW`, `WM_SIZE`, `WM_ACTIVATE`, `WM_DESTROY` | `WindowLifecycleTests`, 7 cases, one a real window minimized and restored (`test (windows-latest, rest)`) |
| macOS | the application's activation, hiding and termination, the window's miniaturizing and occlusion | `MacWindowLifecycleTests`, and `MacRealWindowLifecycleTests`: a real window miniaturized, hidden and put behind another app, and a real app quit (`test (macos-latest)`) |
| iOS | the scene's connect, activation, resign, background, foreground and disconnect | `AppleSceneLifecycleTests` on every runner; a simulator run is not in CI (verified by hand on an iOS 27 simulator, #2232) |
| Android | the activity's start, resume, pause, stop and destroy | the relay only; the activity's callbacks are not run in CI (verified by hand on an Android 15 emulator, #1566) |
| Server rendering | nothing: the markup is rendered as the app in front, `Resumed`, and the browser reads the real state when it hydrates | no test of its own (`AbsentCapabilities.AppLifecycle`) |

## The deltas 0.3.0-preview.1 folded

The base went from 426,283 to 180,487 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-cell-holds-the-value-it-means` | #2206 | +6,011 | A spreadsheet cell's typed value and its reader, the calculator seam, the fill handle's series and AutoComplete (#987) |
| `feat-a-code-surface-says-what-it-holds` | #2183 | +150 | #1078: a code surface's invalid state and description twin, and the name box's message for a Go To that names nothing |
| `feat-a-component-hears-the-app-lifecycle` | #2187 | +587 | IAppLifecycle on the web (#1566): the relay's walk and WebAppLifecycle, which reads the page's visibility, focus, freeze and back-forward cache |
| `feat-a-sheet-calculates-its-formulas` | #2231 | +2,274 | The sheet's calculator seam: an entry a calculator stores and shows in the culture's form, one recalculation per step, the cells a change reaches, a cycle named on the status bar, and a fill that copies a formula; the culture's list separator read as .NET reads it (#2207, #2208) |
| `feat-a-stateless-static-class-crosses-as-functions` | #2242 | +770 | every function of a stateless static class is a module of its own: a barrel line and a function header each (#2196), which the module set of the next change takes out of the core |
| `feat-references-follow-the-grid` | #2267 | -192 | The sheet's repeated code folded into one implementation each: one shift of rows or columns, one write that records its undo, one listening to the controller and one entry field for the bars (#2239) |
| `feat-the-library-leaves-the-core` | #2270 | -186,231 | Saved: the component library leaves the core: the barrel of the twins is gone and the runtime re-exports none of them but the classes that extend Element, so every component, engine and deferred owner module is a module of the set a page loads where it reaches it (#2196) |
| `feat-the-sdk-ships-a-module-set-and-the-code-family-loads-as-reached` | #2260 | -7,428 | the code editor's engine and the components built on it leave the barrel, and the runtime is measured as the core's closure, the entry and the chunks it imports, each gzipped as the server answers it: the barrel still reaches the part of the family the sheet engine and the markdown renderer use, which the next change takes out of the core |
| `perf-the-served-runtime-names-its-locals-short` | #2199 | -60,888 | Saved: every local of the bundle renamed short, with every class and function keeping its name (#2195) |
| `refactor-an-input-and-a-picker-share-what-they-repeat` | #2245 | +266 | a number field's typing rules are one NumberEntry, a type of its own in the bundle, where each component carried its copy, and the int field widens to the entry's long |
| `refactor-one-concept-is-written-once` | #2236 | -2,173 | the runtime's entry and its internal aggregator list the exports once, a node's config type is its wire shape's, and the sortable list and the drop zone carry an item by one module |
| `refactor-the-web-realizer-lowers-each-node-through-its-own-strategy` | #2205 | +1,058 | a strategy per node kind, the deferred kinds riding their node class (#2197) |

## What the core is made of (#2297)

`dotnet run scripts/runtime-core-split.cs` splits the core by area, from the metafile `BundleRuntime` keeps beside the
set, after a build of `src/eQuantic.UI.Server`. For each area it prints the raw bytes and what the core would weigh
less, compressed, without that area. Measured on 2026-12-14 at 1779a59f6:

- The core is 579,133 bytes raw. The Server sent it at 207,876 bytes, compressed on the fly at Brotli's fastest level
  (quality 1). At Brotli 11 it is 156,623 bytes, and since #2338 the Server sends that copy, compressed once by the build.
- The .NET semantics (in `utils/`, with the culture and calendar data in `shared/`) are 41.1% of the core's module bytes
  (233,901): dates, numbers and culture 95,188, collections and LINQ 50,619, strings 18,911 and the rest 69,183. Every
  page downloads them because `$eq`, the runtime's exports and the hydration import them all (#2339).
- The lowering is 63,146 bytes, the vocabulary, values and nodes 36,305, and the theme and design system 30,864.
- The device realizations and server events are 31,627 bytes, registered at boot (#2340). The table's viewport and the
  other surfaces are 16,536 bytes, reached through the renderer (#2341). Since #2341 they are in no page that draws none:
  each registers what it does after a write when its node's module loads. Since #2340 the core holds no device either: eqc
  writes the browser's class where a page asks for a capability, and the page's module imports it.

## The deltas 0.3.0-preview.2 folded

The base went from 180,487 to 190,506 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-build-reads-a-value-that-animates` | #2358 | +332 | #1559: the lowering's entry for an AnimatedBuilder and the walk that lowers its child again in place, the fills and caps it passes through and the ticker's clock; its simulations and module are module-set entries |
| `feat-a-component-holds-its-focus` | #2392 | +1,914 | the modal traps handing a layer's Tab to the one focus walk, which the core asks for when the first layer opens, and the focus nodes the aggregator re-exports; the walk, its twins and the Focus nodes load where a page builds one (#1897) |
| `feat-a-component-moves-the-focus-in-a-direction` | #2663 | +71 | a FocusScope's edge for a move by direction, written by its lowering, and KeyChord's right and left arrows in the vocabulary; the search itself is the focus manager's, which loads where a page builds a Focus (#1898) |
| `feat-a-drag-never-stops-at-the-screens-edge` | #2399 | +6 | A drag never stops at the screen's edge (#1664): every pointer event carries its delta, read once per DOM event for the listener controller and the gesture arena, and a listener that holds the pointer asks the browser's lock past the slop, gives it back at the press's end and hears the browser leaving it as a cancel |
| `feat-a-formula-is-written-with-help` | #2320 | +997 | A formula written with help (#2210, #989): the sheet surface lowers its completion list and its hint with the code surface lowering, moved into one function both call, an anchored code door completes from its list, and the browser derives the formula reference tones from the theme series as Photon does, so a theme built there draws the same tones |
| `feat-a-grid-is-a-sliver-of-a-scroll-view` | #2617 | +97 | A scroll view reports its viewport as a Size, watching both extents, and settles when a scrollbar that takes space comes and goes with it (#2066) |
| `feat-a-header-pins-or-collapses-over-its-scroll-view` | #2426 | +1,877 | Headers that pin or collapse over their scroll view (#1558): the twins of SliverPersistentHeader, SliverMainAxisGroup, SliverAppBar, FlexibleSpaceBar and the sliver context, and the collapse fraction a pinned header publishes for BoxStyle.Collapsed. |
| `feat-a-loop-pulses-and-fades-in-turn` | #2636 | +426 | #713: a loop scales and fades, on a curve, back and forth and in turn, and a loop or a mask takes its child's bounds |
| `feat-a-place-opens-in-the-persons-map` | #2381 | +33 | A place opens in the person's map (#916): a page that takes IMaps constructs in the browser, where it is registered as unavailable, so the page shows its own link to a map |
| `feat-a-theme-carries-values-of-its-own` | #2564 | +847 | A theme carries values of its own (#2464): the ThemeValues twin, which holds a record or the payload the server wrote and revives it once with the record twin, AppThemeExtensions.value with its message, and a slot type style read whole; and a ColorToken that answers MoreLight, MoreDark, DiffersAtMore, Resolve and its record printer as C# does, revived through its constructor and written to the wire as EqJson writes it |
| `feat-a-token-steps-up-at-each-contrast-level` | #2620 | +339 | A colour token states a pair at each contrast level (#2480): the ColorToken twin's Medium pair (mediumLight, mediumDark, differsAtMedium, withMedium), resolve over three levels, equals and getHashCode over the six legs it answers, the one function that builds a token from six legs, and the printed form and the wire shape with the new members, with the theme bridge reading six colours |
| `feat-buttons-fields-and-revealed-actions-take-the-developers-glyph` | #2276 | +4 | the glyph slots of a button, a field and a revealed action take any node (#2091), each in a box that states its look |
| `feat-every-factory-takes-a-key` | #2598 | +95 | every factory's key tail in the UI twins, Spacer.fixed's key, and the reconciler's moveKept, which keeps the focus of a keyed element it moves (#2500) |
| `feat-list-detail-titles-take-the-developers-content` | #2647 | -1 | a list-detail's titles are builders (#2086): the core's code keeps its size before compression, and what moves is the hashes it names the library's modules by and the names the minifier gives |
| `feat-panels-and-overlays-take-every-knob-through-their-factory` | #2347 | +124 | an anchored panel and an overlay take every knob as a constructor argument, in the C# order (#2140, #2141) |
| `feat-pickers-steppers-and-gestures-take-every-knob-through-their-factory` | #2662 | +90 | a draggable, an adjustable, a stepper and the pickers take every knob as a constructor argument, in the C# order (#2144, #2149) |
| `feat-regex-crosses-to-the-web` | #2627 | +52 | The regex twin as a module of its own, which only a page using a pattern downloads, and a pattern .NET cannot parse is caught as an ArgumentException |
| `feat-spacing-is-a-theme-token` | #2656 | +797 | Space, SpaceScale, LayoutMetrics and ResolvedInsets as twins of the new spacing vocabulary, the theme's scale on the wire and the lowering's space scope (#2448): the resolution every later slice of the feature draws through |
| `feat-text-media-and-status-take-every-knob-through-their-factory` | #2405 | +80 | a text and an image take every knob as a constructor argument, in the C# order (#2147) |
| `feat-the-persons-settings-reach-every-frame` | #2550 | +195 | The person's request for less motion as one frame answer (#499): every component's context and the runtime's motion read one module that asks the browser once and follows its change event, where five private reads asked it each on their own, and the boot settles the page to it after hydration. |
| `feat-the-text-fields-take-every-knob-through-their-factory` | #2348 | +116 | A text entry's knobs as constructor arguments: the runtime's TextEntry takes its fourteen knobs and assigns each, where it took a config (#2142) |
| `fix-a-carried-item-keeps-the-keyboard` | #2505 | -5 | A carried item keeps the keyboard however the app builds it again at the places its zone reports |
| `fix-a-centered-row-starts-where-it-can-be-reached` | #2723 | +12 | a centred line that overflows starts where it can be reached, and an avatar's letters end at its circle's edge |
| `fix-a-component-derives-from-an-abstract-component-of-its-own` | #2503 | +4 | SheetView, the base the spreadsheet's grid and bars share their lifecycle through, now that a component's twin carries an abstract component of its own (#2246) |
| `fix-a-face-check-completes-its-request` | #2408 | +9 | A face's check reads its HEAD answer to its end, so the browser completes the request (#2385) |
| `fix-a-flexible-grid-column-holds-its-share` | #2597 | +3 | A flexible grid column is minmax(0, Nfr) on the web, as Photon holds its share |
| `fix-a-long-code-line-keeps-its-runs-whole` | #2644 | -16 | #2589: a code line is as wide as its text and the padding its row gives it, so Photon cuts none of its runs |
| `fix-a-number-set-on-a-transpiled-size-holds-a-size` | #2486 | +2 | SizeValue.fromFloat and TileLength.fromFloat, the statics a number's conversion to a size is called as wherever code eqc writes holds it (#2425) |
| `fix-a-pressable-around-a-control-is-that-control` | #2487 | +280 | A pressable around a control lends that control its name and press instead of standing beside it as a second control |
| `fix-a-subtree-theme-names-its-own-faces` | #2315 | +407 | A section's theme sets the faces of the text under it in the browser (#2300): the face scope a Theme, or a bridge drawn in a theme of its own, writes on its child's own element, the two face variables atomized, the faces a measurement resolves where it is asked and hands a plain owner, the document's theme kept apart from a bridge's, and the records a scope decision reaches marked from the innermost out |
| `fix-an-anchored-panel-takes-its-own-press` | #2323 | +67 | An anchored panel takes its own press (#2322, #989): a press on a panel's padding or a hint's text moves no keyboard on the web, as on Photon, and the sheet is told a press begins before the keyboard moves, so the formula bar's hint comes back only for the press that took the keyboard from it |
| `fix-an-unboxing-to-the-wrong-type-throws` | #2496 | +325 | An unboxing refuses a value outside a box that cannot be the target's, and unboxTo unboxes a struct of the app's by its twin, where both passed the value on (#2488) |
| `fix-what-axe-finds-in-the-sdks-own-controls` | #2546 | +162 | The SDK's own controls pass what axe asks: a scroll view with nothing to focus takes a tab stop, what a code surface draws takes none, and a changed word keeps its ink |
| `perf-a-culture-travels-as-a-cached-file` | #2352 | +31 | the boot reads a named culture's format from the file the shell links, so the document no longer carries it |
| `perf-a-gesture-paints-in-the-frame-it-happens` | #2290 | +183 | a gesture's render in the task that asked for it, its guards against a render loop, and the style atomizer's lookup per theme (#2284) |
| `perf-a-pages-document-carries-only-what-it-needs` | #2295 | +6 | What every pressable and every layout box declares alike is a class of its kind (eq-press, eq-box), whose rule the theme's stylesheet states once, instead of declarations in their lowering (#2283). |
| `test-every-twin-holds-a-size-handed-as-a-number` | #2485 | +33 | A box capped at a number is the fixed size C# makes of it, a zero included, in the browser as on the server |
| `test-the-keyed-list-guard-counts-the-engines-matches` | #2476 | +25 | The element engine counts every comparison it makes in the owner (BuildOwner.comparisons), so the keyed-list guard reads a count instead of a clock (#2072) |

## The deltas 0.3.0-preview.3 folded

The base went from 190,506 to 189,312 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-component-reads-the-apps-mode` | #2639 | +517 | #2613: the mode a component is drawn in, with its own readers: the module that holds the choice and the answer of the browser, a controller that hands the mode back to the system, and the switch settling after hydration |
| `feat-a-focus-scope-traps-the-focus-and-gives-it-back` | #2877 | -1,028 | one manager decides where a modal layer starts and what it gives the focus back to, and the overlay's lowering is a module a page with an overlay brings |
| `feat-a-part-takes-its-whole-look-from-one-value` | #2851 | +2,395 | #2568: a part's whole look as one value in the browser: the PartStyle, PartDiff, VariantStyles and ThemeColor twins, a colour laid over another, the merge of a slot's looks over the SDK's own, and the readers that bring each back from the theme's JSON, where Button chose its colours by a switch over the variant |
| `feat-a-table-wider-than-its-room-scrolls-sideways` | #2979 | +120 | a DataTable wider than its room scrolls sideways, and a flexible grid track takes a least width (#2722) |
| `feat-an-icon-is-drawn-at-any-size` | #2996 | -303 | An icon, a spinner and a box's icon size take any size above zero, and what is no size is refused with one message (#2571). |
| `feat-buttons-and-toggles-take-every-knob-through-their-factory` | #2778 | +84 | #2143: the buttons, the toggles, a pressable and a link take every knob by position, and their factories hand each one on |
| `feat-lists-and-trees-take-every-knob` | #2781 | +25 | a navigable takes its label, its role, its header row, its active cell and its typed search as constructor arguments, in the C# order, and the components that build one pass them so (#2145) |
| `feat-the-catalogue-grows-and-speaks-the-culture` | #2764 | -17 | Compiled code reaches the guard Random.Shared.Next(maxValue) is written with, which refuses a negative one as .NET does (#2211, #989): 30 bytes more of text, which gzip writes in fewer, for the chunks' names moved with it |
| `feat-the-code-editor-completes-csharp-from-its-project` | #2978 | -12 | Nothing of the core: a completion entry is written once its provider says what it writes, in the module a page with a code editor brings (#2933), and the core keeps its 628,145 bytes of text, whose short names and chunks' names moved, which gzip writes in fewer |
| `feat-the-code-editor-explains-csharp-and-leads-to-it` | #3030 | +13 | A signature provider's characters carry its name, so one class answers the completion and the signatures of a language in a page (#3016). |
| `feat-the-code-editor-finds-by-pattern-and-replaces` | #2649 | +74 | The code editor finds by regular expression, case and whole word, counts its matches, and replaces one or all, and a shortcut can belong to one keyboard tradition alone |
| `feat-type-grows-per-role-on-the-themes-curve` | #2780 | +2,599 | the type scale in the browser: TypeScaling, TypeStop and TypeScale twins in single precision with their refusals, the one resolution (scaledSize, scaledLineHeight, scaledTracking), the css writer for the three forms (type-css) and the frame that reads the text size once (utils/type-scale), where the old twin was one clamp and a half-dp step |
| `fix-a-carrys-first-step-is-heard` | #2977 | -36 | #2841: the reconciler finds the place of a new child in one line, the node after the ones it still has to place, where it counted from the element's end in three |
| `fix-a-chord-with-option-names-the-key` | #2793 | +501 | A chord with Option names the key (#2629): a press on an Apple keyboard is read by the character it types and then by the key Option changed it from, in the shortcut listener and in the text door |
| `fix-a-component-drawn-again-alone-keeps-its-sections-direction` | #2909 | +496 | a component drawn alone inside a section keeps what its ancestors wrote by reading it, and a layer that closes and a carried copy keep the section they came from (#2309, #2821) |
| `fix-a-components-initializers-read-its-parameters` | #2872 | +122 | #2772: a derived type's first values reach its base's constructor before that constructor's body runs, and a value the server sends is written through a parameter an instance shares with a function its constructor made; the library's constructors no longer store a parameter their body writes, which gives part of it back |
| `fix-a-frame-moves-by-its-own-step` | #2957 | -24 | #2862: what the browser measures reaches C# as a single at every seam |
| `fix-a-gesture-that-won-follows-no-link` | #2975 | +51 | #2756 and #2825: a link is a press of the gesture arena, the guard on a lost press's click hears it before the router and tells the pointer's from the keyboard's and a middle button's, and a run that links takes the pointer |
| `fix-a-heading-that-says-nothing-is-no-heading` | #2750 | +141 | a heading decided after its parts are read: a title that says nothing is no heading, and one that holds a link, a named group or a part named over a control is named by it (#2060) |
| `fix-a-language-skips-its-own-white-space` | #3049 | +18 | #3035: the code editor's JSON, XML and Python each skip their own language's white space, and no longer what C# skips |
| `fix-a-layer-with-a-motion-takes-the-focus` | #2950 | +4 | a modal layer takes the focus in a tab that draws no frame, by the one wait its fields take theirs with |
| `fix-a-loaded-component-keeps-the-object-it-was-handed` | #3019 | +776 | a component that loads keeps the very object its page handed it, and takes a list of its own of what the server loaded (#2942, #2943) |
| `fix-a-package-of-the-family-is-asked-for-its-twin` | #2890 | +2 | #2552: a class builder converts to its text in the browser, where the conversion answered the source of the runtime's class |
| `fix-a-picture-or-a-link-can-be-grabbed` | #2976 | +95 | a card grabbed by a picture or a link inside it is carried, and a press around one control is as wide as that control |
| `fix-a-pictured-focus-rings-the-control-that-has-it` | #2746 | +31 | a pictured focus rings the control a real one lands on |
| `fix-a-pressable-out-of-the-keyboard-hides-no-stop` | #2745 | +20 | a pressable that may not take the keyboard lends itself to its one button, which stays a stop |
| `fix-a-raster-source-never-names-a-shared-class` | #2827 | +520 | #1947: the registry reads each served rule whole and names a class by the declaration it was minted for, with a fixed probe for a name another declaration holds, one walk for each hash however many declarations share it, the classes the theme writes by hand never handed out, and a gradient registry owns the ids of the document's paint servers the same way |
| `fix-a-rectangular-array-holds-every-element` | #2760 | +566 | #2651: the class a rectangular array is held as (int[,] and every higher rank): the length of each dimension beside the elements, an element read and written by its indexes with each checked against its own dimension, Length, Rank, GetLength, the walk, Array.Clear, its two factories, and the hydration rule that rebuilds one from the JSON it crosses as; #2666 and #2693: Array.Clear and Array.Resize of an array of one dimension as .NET has them |
| `fix-a-refused-key-is-worded-as-dotnet-words-it` | #3053 | -220 | #3037: ToDictionary refuses a key through the dictionary's own add, without its second copy of the check and the message, and the two sorted factories are one; a dictionary told how its key is written costs less than what left |
| `fix-a-screen-has-one-level-one-heading` | #2944 | +109 | the two bars take the level of the heading their title is, and a list-detail puts the title of the open item one level under the title of its list, so a wide window has one level-1 heading, and a heading whose level changes keeps the elements in it, and the focus a person had there (#2675) |
| `fix-a-scroll-views-offset-is-where-it-starts` | #2785 | +93 | #2641: a scroll view's offset is where it starts on the web too: every view's position adopts its element and keeps where the view stands, across the elements that replace each other |
| `fix-a-server-action-takes-the-requests-token` | #3031 | +90 | a token cancels a Server Action from the page (#3013) |
| `fix-a-sheet-at-excels-size` | #2972 | +30 | #2268, #2269: no byte of the core's text changes. The spreadsheet's engine refuses an insert that would push a cell off the sheet and copies what a selection holds, and the names of the chunks the core imports moved with it |
| `fix-a-sheet-speaks-and-is-not-read` | #2858 | +35 | no code of the core, whose files keep their length: the new names of the chunks it lists, now that a sheet's moves and a carry's steps are said through a region that empties (#1444) |
| `fix-a-slots-colour-keeps-its-contrast-pairs` | #2727 | -104 | a slot's colour keeps every pair it states |
| `fix-a-tab-stop-is-read-as-the-browser-reads-it` | #2782 | +297 | one rule for what Tab stops on, in place of the two copies the runtime held, reading a tabindex, a contenteditable, a disabled control and a disabled fieldset as the browser does (#2124) |
| `fix-a-table-cell-is-cut-at-its-column` | #2768 | +1,818 | A box that cuts what it holds cuts no panel opened inside it (#2681): the runtime measures the boxes around an open panel, gives one that would be cut a fixed place at its anchor and inside the window, above the anchor where there is no room under it, moves it in the frame its anchor moves or its own size changes and puts it back when it closes, whatever shows it, a motion included, so a menu or a list in a table's cell is whole now that the cell is cut at its column's edge, and a box the browser scrolled for a focused control or a selection goes back to its start and shows whole a control the keyboard reaches |
| `fix-a-value-boxed-through-an-interface-keeps-its-type` | #2645 | +310 | #2499: HasFlag and CompareTo of a member held as Enum or as an interface, with the two refusals .NET gives, the number a box is ordered by, and a box read by a conversion to decimal and by a typed Equals |
| `fix-a-value-declared-with-nothing-starts-at-its-zero` | #3005 | +5 | a by-reference argument, a struct's own copy and a value declared with nothing as C# has them, in the library's own twins (#2652, #2653, #2686, #2960) |
| `fix-a-value-types-twin-answers-as-its-type` | #2864 | +1,036 | #2202, #2359: the 31 members a vocabulary type's twin lacked, EdgeInsets.Horizontal and Transform2D.IsIdentity among them, and .NET's exception, parameter, value and words where a twin refused with JavaScript's |
| `fix-a-whole-power-is-the-nearest-number` | #2783 | +683 | a whole power and a multiply-add rounded once, wherever their operands stand, and a scale by a power of two that holds past 1023, in the core's math table (#2671, #2712, #2822); #2826: Math.Pow(x, -0.5) rounded once, where Safari and Firefox round twice |
| `fix-a-write-lands-in-the-storage-csharp-names` | #3017 | +55 | The runtime's own write of an array's element and its check of a position (`arraySet`, `arrayIndex`), and the shared twins that write an array through them, so a write past the end throws as in C# where it grew the array. |
| `fix-an-animated-builders-frame-keeps-its-place` | #2840 | +491 | a frame of an AnimatedBuilder leaves the page as a render of it would: names, lifts, canvases, focus, chords and lifecycle (#2751) |
| `fix-an-exceptions-actual-value-reaches-csharp` | #2705 | -70 | #2676: one function of the guards builds the exception of a refused value, in place of twelve hand-written messages |
| `fix-an-interface-the-author-passes-is-data` | #2879 | +5 | #2070: the router builds a page the way the container builds it, through what eqc wrote on its twin, so a page is handed the values the app registers, and PhotonTheme is a class an app may register |
| `fix-an-open-panel-stands-over-the-page` | #3060 | +2,366 | #2806, #2696 and #2738: an open panel is drawn in the top layer, over the page and under the dialogs it is not in, follows its anchor in every frame, and stands on the side with room, cut to that room and scrolled |
| `fix-reduce-motion-stills-a-transition` | #2719 | +31 | #2673: Reduce Motion reaches every transition the SDK writes |
| `fix-tab-in-firefox-stops-where-firefox-does` | #2951 | -3 | Tab stops at the boxes that scroll where the browser's own Tab does, in Chromium and in Firefox, and enters a frame past what the walk skips: one place holds controls out of the browser's walk where two did (#2823) |
| `fix-the-browser-writes-what-the-server-writes` | #2994 | +355 | #2819, #2844, #2803, #2100: a pressable around a field answers a click, Enter and Space and no other key, and the browser writes what the server writes for an empty text, the words an element says itself, a camera, an expanded choice and words the server left |
| `fix-what-a-page-holds-is-built-in-the-browser` | #3020 | +718 | A class of the app's own that a page holds is made by its constructor and given what the wire carries through its setters, so it has its methods and the lists they add to, and a drawing's shapes come back each on its own class (#2922, #2902, #2891). |
| `fix-what-the-server-loaded-stays-with-its-component` | #2702 | +1,014 | #2677: what the server loaded stays with its component: the element that took an entry keeps it, a component handed what another was loaded with takes the data of that one, and an argument stays the one the parent gave |
| `perf-a-page-brings-the-capabilities-it-asks-for` | #3040 | -18,088 | Saved: a page downloads the table's viewport and the other surfaces only when it draws one (#2341), and a camera, a passkey, an upload or the server's stream of events only when it asks for it (#2340) |

## The deltas 0.3.0-preview.4 folded

The base went from 189,312 to 214,848 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-a-box-is-a-sliver-measured-where-it-stands` | #2721 | +296 | A box is a sliver measured where it stands: a node reports the size its child is laid out at, and a scroll view takes a correction of its offset (#2067) |
| `feat-a-described-field-takes-several-lines` | #3198 | +17 | a described field holds several lines |
| `feat-a-field-takes-its-focus-from-a-node` | #3056 | +5 | a text field, a code editor and a sheet take their focus from a node, and the server's page says where it starts |
| `feat-a-fill-is-a-brush` | #3048 | +4,061 | #2528: the browser's twins of the closed brush set (stops, lines, the gradients, layers) with their hydration maps, the lowering of each kind to its own background layers (a picture for a line between two points, a state's own custom properties) and ThemeBrush, in place of the lowering of a gradient, a glow and a pattern list |
| `feat-a-handler-brings-a-node-into-view` | #3356 | +706 | #676: a handler brings a node into view. The key's twin and the ask it leaves its owner, the marker a keyed node carries, and the wait for the renders to end. The walk itself is a module of its own, fetched at the first ask |
| `feat-a-pages-code-editor-asks-its-server-for-csharp` | #3341 | +77 | The capability a page asks for its server's code with, ICodeServer: the core names the module that carries its questions, which a page loads when it asks |
| `feat-a-pens-pressure-and-tilt-reach-the-app` | #3269 | +6 | What a pen reads of itself on every pointer event: its pressure, how it leans and its twist (#1669). |
| `feat-a-state-reaches-every-part-of-its-control` | #3187 | +1,686 | A state of a box states its corners and its own size, and a part's look states them (#2569); a control of several nodes is one control, a disabled one shows no states, and a button's icon has a look of its own (#2602). |
| `feat-a-trackpads-gesture-reaches-the-app` | #3273 | +41 | Two fingers on a trackpad, told from a wheel and read as one gesture that carries, scales and turns, and a pinch over a table that zooms the page (#1662). |
| `feat-an-element-flies-between-routes` | #3107 | +1,035 | Hero: an element that flies between two screens, on a path, with a shuttle and a placeholder of the developer's (#1561) |
| `feat-an-image-takes-the-width-it-is-given` | #3106 | +1,181 | An image takes the width it is given: the ImageSource twin, the box table and its refusals in Image, and the declarations the browser lowering writes for a filling or derived side (#682). |
| `feat-app-chrome-takes-every-knob-through-its-factory` | #3140 | -25 | #2148: a navigation rail's, a language switch's, a status bar's and a web frame's knobs are constructor parameters |
| `feat-shadows-borders-and-sizes-as-their-authors-state-them` | #3297 | +5,424 | #2482, #712, #2570 and #3010: a list of shadows with two offsets, spread and inner, a border with a line and a width for each side, a size that states its whole look, and a control whose parts follow the text it holds |
| `feat-the-code-editor-colours-by-meaning` | #2800 | +93 | The code editor draws a name in the colour of what it means, as a language service says, and keeps it while the answer is on its way, with a colour of its own for a parameter in every theme |
| `feat-the-code-editor-highlights-and-renames` | #2777 | +48 | The code editor washes the other places of the name at the caret, written ones apart, and renames it from F2 with what a language service answers, as one undo step |
| `feat-the-code-editor-offers-actions-and-formats` | #2796 | +202 | The code editor offers what can be done at the caret, by a light bulb and a list from the keyboard, writes what is chosen as one undo step, and formats the document or the selection with the caret, the folds and the view kept. A click on a disabled button that may not take the keyboard is stopped, as a browser stops one on a disabled button |
| `feat-the-code-editor-ships-the-languages-with-braces` | #3162 | -5 | Nothing on a page with no code: the eight languages are in the code editor's own module, and every file of the core keeps its size. The chunks' hashes changed, and gzip packs the new names in 5 bytes less |
| `feat-the-code-editor-shows-inlay-hints` | #3197 | +29 | The code editor says inside a line what the code leaves unsaid, a parameter's name and an inferred type, as a language service answers them |
| `fix-a-boxs-least-height-reaches-what-fills-it` | #3192 | +335 | a box that only bounds its height is a grid of one row for the child that fills it, so the child is as tall as the box (#3108) |
| `fix-a-component-holds-the-service-it-is-passed` | #3158 | +36 | #2868: a layout is built around the page as its twin says, where a wider constructor of it takes a service |
| `fix-a-component-loads-before-it-is-built` | #3189 | -58 | a component that loads is built once, so no position is handed a fresh instance while the rounds run |
| `fix-a-disabled-control-shows-no-hover-under-a-header` | #3300 | -11 | #3296: a hover pictured inside a disabled control is left out under a scrolled and a collapsing header, where the focus and the press were |
| `fix-a-flexibles-child-fills-its-share` | #2711 | +900 | #2590: a Flexible's child fills its share on both axes, on the web as on Photon |
| `fix-a-handler-is-one-delegate` | #3362 | +437 | #2984, #3323, #3329: a delegate of several handlers is one function for its list, taken away as the run it is, and one of a method no twin carries is one for its target and signature. The tables that find them again, in the core, which every event is composed through |
| `fix-a-key-costs-the-same-in-a-long-file` | #3118 | +30 | The text of a fractional length kept once it is worked out, so that a render of the same page rounds none again, and the regions of a file that folds carried only by an edit that moves a line (#3115, #3116). |
| `fix-a-keyed-child-keeps-what-its-key-keeps` | #3181 | +137 | A keyed child keeps its element across a reorder where a grid, a stack or a custom layout wraps it, each of the siblings that repeat a key is matched to one, and a grid's cells keep their ids when a row or a cell draws again by itself or a cell holds a grid |
| `fix-a-link-to-a-part-of-the-page-keeps-the-page` | #3185 | +375 | #3145: a move within the page keeps the page. The router holds the address of the page on screen and the navigation under way, writes the scroll on the entry a link to a part leaves, and publishes a route and a title as their page is drawn |
| `fix-a-long-file-opens-on-the-lines-in-view` | #3113 | +40 | A view that comes on screen away from where its lines were built draws the ones it shows (#2808): a scroll view says where it stands as it comes on screen, as Photon's does on every frame |
| `fix-a-note-shows-whole-past-its-editors-edge` | #3196 | +102 | What a code editor and a sheet offer and explain is drawn over the page, on the side of its line where the window has room, and leaves with its line, and a surface drawn scaled takes a press where it lands |
| `fix-a-null-handed-to-a-params-parameter-is-null` | #3284 | +123 | #2852: the class builder's twin has every method its C# has, and string.Format takes an array handed whole and refuses a null one by its name, and two families of faces are equal over any two lists of the same files |
| `fix-a-page-over-a-librarys-screen` | #3348 | +132 | A side bar pinned beside the content keeps no room above a bookmark: the chrome that counts is the one over a bookmark's column, which the runtime asks of where each is drawn (#3347) |
| `fix-a-pinned-header-paints-over-what-follows-it` | #2765 | +304 | A pinned header is over the headers its siblings pin: the runtime counts what each header stands under (#2337) |
| `fix-a-platforms-member-the-app-answers-is-read-once` | #3094 | +26 | #3058: a count is read once, as .NET reads it, and an ICollection<T>'s alone where a set, a queue, a stack or a dictionary is built from it, an empty one's included |
| `fix-a-press-goes-past-what-a-layer-does-not-draw` | #3080 | -50 | a press beside what a stack's layer draws reaches what is under it, and one on a word, an icon, a picture or a canvas stays on it (#2865, #2871) |
| `fix-a-range-guard-holds-the-value-as-its-type` | #3168 | -1 | What a range guard refuses is held as the object .NET holds: a float and an enum's member with their type, a list compared by reference (#3051) |
| `fix-a-ring-with-no-room-is-drawn-inside` | #2926 | +1,571 | #2807: a control that fills a box that clips shows its focus ring, drawn inside it, which the page can know only by measuring what clips the control when the focus arrives, and one whose child draws no box shows its ring |
| `fix-a-run-of-wide-characters-is-one-text` | #3161 | -4 | #2932, #3114: nothing of the core, whose code is the same: the code block's own module, which the core does not load, changes the chunk names the bundler writes |
| `fix-a-scroll-view-keeps-its-place` | #3340 | +554 | #2853, #2854: where what the page scrolled stood, read before a write and given back after it (dom/kept-scroll.ts), and what a scroll view is owed until the surfaces in it are drawn |
| `fix-a-sections-theme-sets-the-colours-a-target-picks` | #2970 | +833 | a section whose theme changes the colours says them on its child's own element, and a component drawn alone inside it keeps them (#2310, #2311) |
| `fix-a-tables-cells-are-as-tall-as-their-row` | #3111 | -10 | a DataTable's cells take the least height of their row, so what they draw stands in its middle (#2824) |
| `fix-a-text-entry-of-several-lines-draws-them` | #3368 | +13 | An entry of several lines tells Enter, which writes one, from the chord that submits (#2925). |
| `fix-a-turned-view-goes-to-its-node` | #3358 | +18 | #3357: a view drawn turned or mirrored goes to the node it is asked for. What a page pays is the names the core hands its modules, and the arithmetic is in the one fetched at the first ask |
| `fix-a-type-is-never-read-from-a-class-name` | #3112 | +37 | Equality through an interface and the hash of a value ask the type, never the name of its class, which the published set shortens, and a message names a component as C# does (#3065) |
| `fix-an-action-gives-nothing-back-by-reference` | #3180 | +12 | #3110: hydrate.ts makes a pair of the two items it crossed as (`{ pair: [key, value] }`), each rebuilt as a value of its type, as a tuple's are |
| `fix-an-in-view-counts-a-child-larger-than-its-surface` | #3355 | +502 | #3351: an InView whose child is larger than what it scrolls in counts once it fills that part of it, and is asked again when a size it is measured by changes |
| `fix-an-in-view-that-mounts-off-screen-says-nothing` | #3366 | +289 | #3353: an InView says nothing until its child is on screen, keeps its last report while the child becomes another element, watches the first box drawn inside it, and refuses a Threshold that is no part |
| `fix-an-operator-with-no-translation-is-refused` | #3333 | +237 | a value a cast reads out of a JsonNode is asked its kind, and throws as .NET does for one of another kind, and the time from one time of day to another is a span, across midnight too, where it was NaN |
| `fix-an-ordering-reads-its-key-once` | #3318 | +1,460 | an ordering reads its key once an element, in .NET's order and over a source copied once, a minimum and a maximum by a key do too, and a key orders as its type does or by the comparer it is handed |
| `fix-the-go-to-opens-only-where-its-field-is-drawn` | #3100 | +2 | #2640: nothing of the core, whose code is the same: the go-to's own modules, which the core does not load, change the short names and the chunk names the bundler writes in it |
| `fix-what-was-typed-before-the-page-is-live-counts` | #3360 | +686 | #2874: a page is told what a person typed, ticked or picked in its fields before it was live, and a part the client draws again takes it with the focus. The module that reads and says it, in the core, since every page may be hydrated |
| `perf-a-render-lowers-only-what-changed` | #3251 | +1,432 | A render lowers only the components that changed: the record each one keeps of what it was drawn from, and what a move or a change below it still owes the markup that stands |
| `perf-an-edit-of-many-lines-reads-its-text-once` | #3326 | +8 | The end of an edit's text is read off its line breaks, with no document made of it, and a text is cut into its lines at once (#3325) |
| `refactor-a-value-answers-for-itself` | #3095 | +162 | The formatter, a collection's Add, the guards, a Convert of an object, an unboxing and the hydration of a field with no spec ask a value what it is instead of naming the decimal, the dates and the sorted collections, which is what lets a page be served without them (#3044) |

## The deltas 0.3.0-preview.5 folded

The base went from 214,848 to 219,399 bytes gzipped, every delta recorded since the last release folded into it by `scripts/fold-runtime-budget.sh`, each a change's own growth (#1922).

| Delta | Pull request | Gzip | What it bought |
|---|---|---:|---|
| `feat-accepting-a-completion-writes-its-using` | #3411 | -17 | a completion that writes away from its caret too, the using of a name and the name, in one step |
| `feat-every-tail-knob-is-a-constructor-argument` | #3402 | +40 | every knob a factory takes is its constructor's argument too, and a node's twin takes them in the same places (#2350) |
| `feat-the-code-editor-draws-its-structure` | #3417 | +118 | The guides of the indentation, and each pair of brackets in the colour of its depth |
| `feat-the-component-slots-take-a-space` | #3415 | +618 | a step in every distance of a component's slots (#2469): the slots, the ladders and the twins that compute with one hold a Space |
| `feat-the-layout-takes-a-step-of-the-scale` | #3186 | +470 | a step in every member of the layout vocabulary that takes a distance (#2468): the lowering writes the scale's variable or a calc of it, and the twins, the theme's slots and a page's state hold a Space |
| `fix-a-cancelled-upload-leaves-the-server` | #3389 | -6 | nothing in the core: what a cancelled upload and WaitForEndAsync add travels in the chunk of the pages that upload, and the core names that chunk (#3387, #3388) |
| `fix-a-cast-to-a-reference-type-checks-its-value` | #3324 | +74 | a cast to a reference type asks the value what it is and throws an InvalidCastException, as .NET does (#3050) |
| `fix-a-copy-asks-the-apps-collection-for-its-count` | #3381 | +344 | a copy of a collection of the app's own asks it for its Count, as many times as .NET does |
| `fix-a-loop-walks-the-enumerator-it-binds` | #3418 | +286 | an async iterator that runs again for each loop that walks it, and the walk that calls the enumerator C# binds (#2889, #3373) |
| `fix-a-member-c-sharp-calls-for-you-is-called` | #3375 | +77 | #3294: an await of a type of the app's waits for the awaiter its GetAwaiter answers. A module of the core of its own, utils/awaiter.ts, which asks IsCompleted, hands the rest of the method on and answers GetResult. |
| `fix-a-merged-container-keeps-its-role` | #3413 | +1,182 | a container inside a merge heard once, its label in the merged name, what a LabelPart names keeping its name when a merge read the part's words, and a merge that says each word once, a dialog written inside it left out (#2856, #2905) |
| `fix-a-press-inside-a-press-is-the-innermost-one` | #3398 | +664 | #2747: a press is the innermost control's under it, a control inside a link keeps it from being followed, and a pressable around one link runs before the link is followed |
| `fix-a-text-with-no-value-adds-nothing` | #3416 | +13 | a string nothing proves to hold a text is added as nothing where it holds none (#2894) |
| `fix-a-type-test-asks-the-value-what-it-is` | #3295 | +114 | each class of the runtime's that stands for one of .NET's says its .NET name, and a type test asks for it (#3163) |
| `fix-a-value-is-the-text-dotnet-writes` | #3370 | +296 | #2883, #2987, #2992, #3176: a value held as an object, a dynamic, an interface or a T writes the text .NET writes for it. The table beside the values that holds what each was told, asked by the text writer, the text of a collection nobody told, and the members alone of a record's text |
| `fix-a-word-wider-than-its-box-breaks` | #3397 | +430 | a word wider than its box breaks inside it, in one rule of the theme's sheet, a horizontal scroll view's content stands in a room as wide as it takes, one more element, the rules of that sheet say how wide a picture that fills is there, and the declarations they select by own their names (#2912, #2938) |
| `perf-a-long-line-draws-the-columns-in-view` | #3403 | +10 | a line of code drawn as one text, and of a long one the columns in view, which saves an element a word |
| `perf-a-loop-over-numbers-runs-fast` | #3384 | -156 | Saved: a class of the library declares a field with the constant it starts at, and a statement keeps what it reads twice in a constant, with no function made for it (#3249) |
| `perf-a-plain-text-needs-no-formatter` | #3254 | -6 | A value with no format is written by a module that reaches neither the number pictures nor the currencies, and Math.Round by one of its own, so what a page writes no longer asks for the formatter (#3045) |
