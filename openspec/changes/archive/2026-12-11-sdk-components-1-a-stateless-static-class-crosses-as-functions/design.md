## Context

Today a page loads `@equantic/runtime` through the shell's import map
(`/_equantic/runtime.js?v=<BuildId>`). The boot then imports the page's module and the layout's
(`/_equantic/<Page>.js?v=<version>`) and hydrates. eqc writes the page's import of every type the
runtime provides as `import { … } from "@equantic/runtime"` (`TypeScriptEmitter`, the
`RuntimeProvidedTypes` branch, decided by `RuntimeProvidedTypeScanner`). The runtime has every such
name because:

- `src/eQuantic.UI.Runtime/src/index.ts` ends in `export * from './shared/components'`, and
- `shared/runtime-exports.ts`, which every embedded twin imports from, does the same.

`shared/components/` holds 286 transpiled twins. `SharedComponentTranspilationTests` writes them as
eqc's output with the import source rewritten from `@equantic/runtime` to `../runtime-exports`, and
writes the barrel `index.ts`. The Server's `BundleRuntime` bundles `boot.ts` into `runtime.js` and
`boot.dev.ts` into `runtime.dev.js`, two whole bundles with no splitting.

An app's own modules are bundled by eqc's bun worker with `--splitting` and `external:
["@equantic/runtime"]`. A page's module imports app modules and the chunks they share.

The declarative surface is the `UI` static class (`src/eQuantic.UI.Components/UI.cs`, 119 factories).
Its twin `shared/components/UI.ts` is one class whose module imports 210 names, the library included.
An app's generated `AppUI` has the same shape for the app's own components.

### Measured before (this tree, 147d61f9a, Release, `ASPNETCORE_ENVIRONMENT=Production`)

`scripts/measure-page-downloads.py http://127.0.0.1:<port> --modules` against
`samples/DefaultUIDashboard`. It follows the static import graph the browser follows and fetches each
module once per encoding, so the sizes are the bytes the server answers. All 32 routes:

| route | first load raw | gzip | br | modules | navigation from `/` raw | gzip | br | modules |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `/` (PaymentsPage) | 1,362,548 | 551,102 | 454,790 | 4 | 0 | 0 | 0 | 0 |
| `/code` (CodeScreen) | 1,356,450 | 549,662 | 453,370 | 4 | 22,324 | 8,787 | 8,025 | 1 |
| `/sheet` (SheetScreen) | 1,336,543 | 542,112 | 446,401 | 4 | 2,417 | 1,237 | 1,056 | 1 |
| `/declarative` | 1,335,065 | 541,489 | 445,892 | 4 | 939 | 614 | 547 | 1 |
| `/markdown` | 1,338,641 | 543,571 | 447,567 | 4 | 4,515 | 2,696 | 2,222 | 1 |
| `/azulejo` (largest) | 1,357,038 | 548,063 | 451,772 | 6 | 22,912 | 7,188 | 6,427 | 3 |
| `/404` (smallest) | 1,335,000 | 541,467 | 445,850 | 4 | 874 | 592 | 505 | 1 |

Every page's first load is 1,335,000 to 1,362,548 bytes raw. 1,324,662 of them, 97% to 99%, are
`runtime.js`: 536,853 served gzip and 441,921 served Brotli. Navigation adds 0.9 to 23 KB, because
the library was already downloaded at the first load.

`runtime.js` broken down by its metafile (`bun build boot.ts --metafile`, with the Server's own
arguments), by bytes in the output:

| source | bytes | share |
|---|---:|---:|
| transpiled twins (`shared/components`) | 716,164 | 54.5% |
| — `eQuantic.UI.Components` (119 modules) | 306,110 | 23.1% |
| — `eQuantic.UI.Code` (88) | 230,515 | 17.4% |
| — `eQuantic.UI.Sheet` (20) | 69,177 | 5.2% |
| — `eQuantic.UI.Primitives`, transpiled (26) | 44,413 | 3.4% |
| — `eQuantic.UI.Masking` (6) | 24,811 | 1.9% |
| — `eQuantic.UI.Spreadsheets` (8) | 24,575 | 1.9% |
| — `eQuantic.UI.Charts` (10) | 16,563 | 1.3% |
| `utils` | 231,731 | 17.6% |
| hand-written vocabulary (`shared`) | 180,909 | 13.8% |
| `shared/lowering` | 89,954 | 6.8% |
| `dom`, `core`, `router`, `boot.ts`, `eq.ts` | 94,491 | 7.2% |


### Measured after the second change (the module set, this tree, Release, Production)

| route | first load raw | gzip | br | modules | navigation from `/` raw | gzip | br | modules |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `/` (PaymentsPage) | 1,373,909 → 1,348,751 | 553,141 → 546,717 | 455,423 → 449,426 | 3 → 6 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| `/code` | 1,367,698 → 1,407,097 | 551,640 → 572,967 | 453,925 → 471,731 | 3 → 16 | 22,324 → 86,881 | 8,787 → 36,538 | 8,025 → 31,828 | 1 → 11 |
| `/diff` | 1,350,517 → 1,370,134 | 545,000 → 557,265 | 447,778 → 457,718 | 3 → 11 | 5,143 → 49,918 | 2,147 → 20,836 | 1,878 → 17,815 | 1 → 6 |
| `/sheet` | 1,424,833 → 1,399,675 | 567,691 → 561,267 | 469,071 → 463,074 | 3 → 6 | 79,459 → 79,459 | 24,838 → 24,838 | 23,171 → 23,171 | 1 → 1 |
| `/markdown` | 1,349,889 → 1,324,731 | 545,549 → 539,125 | 448,122 → 442,125 | 3 → 6 | 4,515 → 4,515 | 2,696 → 2,696 | 2,222 → 2,222 | 1 → 1 |
| `/declarative` | 1,346,352 → 1,321,194 | 543,483 → 537,059 | 446,470 → 440,473 | 3 → 6 | 978 → 978 | 630 → 630 | 570 → 570 | 1 → 1 |
| `/azulejo` | 1,367,019 → 1,341,861 | 549,048 → 542,624 | 451,482 → 445,485 | 3 → 6 | 21,645 → 21,645 | 6,195 → 6,195 | 5,582 → 5,582 | 1 → 1 |

The core is now an entry and three chunks (`runtime.js` and `runtime-<hash>.js`), 1,310,922 bytes raw by the metafile against 1,335,898 before. The barrel still reaches the 219 KB of the code family that the sheet engine and the markdown renderer use, so a page that never builds a code editor still carries them; `/code` and `/diff` load the editor, the diff and the engine's remainder as modules on navigation, and the other pages load none of those entries. The third change takes the rest of the library, and that part, out of the core.

### Measured after the third change (the library leaves the core, Release, Production)

Every route of the dashboard, each cell `before → after the second change → after the third`: the before is
147d61f9a (`main` before the first change, the table above), the second change is its branch at b6b9f0028, and the
third is its branch with the second change's fa83c018a merged. `scripts/measure-page-downloads.py --modules`, each
tree built in Release and served in Production; Brotli is in the JSON and moves as gzip does.

| route | first load raw | gzip | modules | navigation from `/` raw | gzip | modules |
|---|---:|---:|---:|---:|---:|---:|
| `/` | 1,362,548 → 1,349,346 → 721,883 | 551,102 → 547,017 → 323,724 | 4 → 6 → 65 | 0 → 0 → 0 | 0 → 0 → 0 | 0 → 0 → 0 |
| `/404` | 1,335,000 → 1,321,685 → 624,721 | 541,467 → 537,321 → 276,324 | 4 → 6 → 36 | 874 → 874 → 1,004 | 592 → 592 → 671 | 1 → 1 → 1 |
| `/azulejo` | 1,357,038 → 1,342,456 → 641,374 | 548,063 → 542,924 → 279,305 | 6 → 6 → 30 | 22,912 → 21,645 → 21,844 | 7,188 → 6,195 → 6,287 | 3 → 1 → 1 |
| `/board` | 1,338,527 → 1,325,262 → 643,899 | 543,009 → 538,883 → 285,432 | 4 → 6 → 35 | 4,401 → 4,451 → 5,333 | 2,134 → 2,154 → 2,693 | 1 → 1 → 2 |
| `/charts` | 1,337,659 → 1,324,415 → 679,297 | 542,663 → 538,529 → 304,779 | 4 → 6 → 56 | 3,533 → 3,604 → 24,265 | 1,788 → 1,800 → 12,616 | 1 → 1 → 12 |
| `/clock` | 1,338,509 → 1,325,249 → 624,225 | 543,407 → 539,284 → 275,745 | 5 → 7 → 31 | 4,383 → 4,438 → 4,695 | 2,532 → 2,555 → 2,727 | 2 → 2 → 2 |
| `/code` | 1,356,450 → 1,407,692 → 947,484 | 549,662 → 573,265 → 402,577 | 4 → 16 → 50 | 22,324 → 86,881 → 327,673 | 8,787 → 36,536 → 129,338 | 1 → 11 → 20 |
| `/colors` | 1,335,990 → 1,322,712 → 621,554 | 541,977 → 537,851 → 274,221 | 4 → 6 → 30 | 1,864 → 1,901 → 2,024 | 1,102 → 1,122 → 1,203 | 1 → 1 → 1 |
| `/declarative` | 1,335,065 → 1,321,789 → 624,865 | 541,489 → 537,359 → 276,373 | 4 → 6 → 36 | 939 → 978 → 1,148 | 614 → 630 → 720 | 1 → 1 → 1 |
| `/desk` | 1,344,977 → 1,331,713 → 630,651 | 544,882 → 540,768 → 277,214 | 5 → 7 → 31 | 10,851 → 10,902 → 11,121 | 4,007 → 4,039 → 4,196 | 2 → 2 → 2 |
| `/diff` | 1,339,263 → 1,370,729 → 904,795 | 543,022 → 557,562 → 384,625 | 4 → 11 → 47 | 5,137 → 49,918 → 281,578 | 2,147 → 20,833 → 109,263 | 1 → 6 → 13 |
| `/files` | 1,343,820 → 1,330,586 → 684,472 | 545,160 → 541,058 → 304,954 | 4 → 6 → 45 | 9,694 → 9,775 → 45,906 | 4,285 → 4,329 → 22,215 | 1 → 1 → 12 |
| `/form` | 1,343,480 → 1,330,265 → 664,200 | 544,605 → 540,484 → 296,047 | 5 → 7 → 52 | 9,354 → 9,454 → 31,516 | 3,730 → 3,755 → 15,363 | 2 → 2 → 13 |
| `/frames` | 1,336,044 → 1,322,761 → 628,268 | 542,110 → 537,973 → 278,553 | 4 → 6 → 37 | 1,918 → 1,950 → 4,551 | 1,235 → 1,244 → 2,900 | 1 → 1 → 2 |
| `/frames/inside` | 1,335,799 → 1,322,516 → 625,587 | 542,011 → 537,874 → 276,890 | 4 → 6 → 36 | 1,673 → 1,705 → 1,870 | 1,136 → 1,145 → 1,237 | 1 → 1 → 1 |
| `/gestures` | 1,338,916 → 1,325,685 → 649,300 | 543,179 → 539,078 → 289,412 | 4 → 6 → 48 | 4,790 → 4,874 → 25,583 | 2,304 → 2,349 → 13,759 | 1 → 1 → 13 |
| `/header` | 1,336,550 → 1,323,319 → 622,162 | 542,015 → 537,906 → 274,277 | 4 → 6 → 30 | 2,424 → 2,508 → 2,632 | 1,140 → 1,177 → 1,259 | 1 → 1 → 1 |
| `/i18n` | 1,337,951 → 1,357,844 → 909,665 | 542,705 → 552,466 → 389,575 | 4 → 11 → 59 | 3,825 → 37,033 → 269,727 | 1,830 → 15,737 → 104,686 | 1 → 6 → 17 |
| `/identity` | 1,335,245 → 1,321,960 → 620,805 | 541,592 → 537,457 → 273,827 | 4 → 6 → 30 | 1,119 → 1,149 → 1,275 | 717 → 728 → 809 | 1 → 1 → 1 |
| `/layout` | 1,338,649 → 1,325,418 → 626,862 | 542,896 → 538,780 → 276,834 | 4 → 6 → 32 | 4,523 → 4,607 → 7,332 | 2,021 → 2,051 → 3,816 | 1 → 1 → 3 |
| `/live` | 1,337,854 → 1,324,561 → 623,402 | 542,909 → 538,771 → 275,142 | 4 → 6 → 30 | 3,728 → 3,750 → 3,872 | 2,034 → 2,042 → 2,124 | 1 → 1 → 1 |
| `/map` | 1,335,920 → 1,322,605 → 621,408 | 541,954 → 537,808 → 274,165 | 4 → 6 → 30 | 1,794 → 1,794 → 1,878 | 1,079 → 1,079 → 1,147 | 1 → 1 → 1 |
| `/markdown` | 1,338,641 → 1,325,326 → 713,798 | 543,571 → 539,425 → 317,095 | 4 → 6 → 64 | 4,515 → 4,515 → 89,234 | 2,696 → 2,696 → 40,951 | 1 → 1 → 29 |
| `/passkeys` | 1,339,774 → 1,326,488 → 629,560 | 543,275 → 539,145 → 278,155 | 4 → 6 → 36 | 5,648 → 5,677 → 5,843 | 2,400 → 2,416 → 2,502 | 1 → 1 → 1 |
| `/recovery-codes` | 1,336,792 → 1,323,506 → 626,584 | 542,351 → 538,222 → 277,232 | 4 → 6 → 36 | 2,666 → 2,695 → 2,867 | 1,476 → 1,493 → 1,579 | 1 → 1 → 1 |
| `/rows` | 1,335,845 → 1,322,530 → 629,539 | 541,766 → 537,620 → 278,389 | 4 → 6 → 36 | 1,719 → 1,719 → 10,009 | 891 → 891 → 5,371 | 1 → 1 → 7 |
| `/server-data` | 1,335,729 → 1,322,406 → 621,290 | 542,019 → 537,604 → 273,973 | 5 → 6 → 30 | 1,603 → 1,595 → 1,760 | 1,144 → 875 → 955 | 2 → 1 → 1 |
| `/sheet` | 1,336,543 → 1,400,270 → 1,041,597 | 542,112 → 561,567 → 434,255 | 4 → 6 → 50 | 2,417 → 79,459 → 422,067 | 1,237 → 24,838 → 161,237 | 1 → 1 → 21 |
| `/table` | 1,336,071 → 1,322,756 → 920,011 | 541,819 → 537,673 → 388,641 | 4 → 6 → 41 | 1,945 → 1,945 → 300,481 | 944 → 944 → 115,623 | 1 → 1 → 12 |
| `/ticker` | 1,335,604 → 1,322,330 → 621,307 | 542,044 → 537,910 → 274,371 | 5 → 7 → 31 | 1,478 → 1,519 → 1,777 | 1,169 → 1,181 → 1,353 | 2 → 2 → 2 |
| `/uploads` | 1,336,020 → 1,322,741 → 633,125 | 541,958 → 537,827 → 280,561 | 4 → 6 → 37 | 1,894 → 1,930 → 7,675 | 1,083 → 1,098 → 3,949 | 1 → 1 → 2 |
| `/week` | 1,340,074 → 1,326,860 → 651,418 | 543,471 → 539,375 → 288,745 | 4 → 6 → 35 | 5,948 → 6,049 → 15,688 | 2,596 → 2,646 → 7,283 | 1 → 1 → 3 |

The core (`runtime.js` and the chunks it imports statically, read from `runtime.modules.json`'s closure) is 1,324,662
bytes raw and 371,352 gzip -9 before, 1,311,335 and 365,471 after the second change, and 574,475 and 179,679 after the
third, in 7 files. Every route's first load is lighter than before and than after the second change: by 41% to 49% gzip,
and by 20% to 29% on the five pages that build an engine (`/sheet`, `/code`, `/i18n`, `/table`, `/diff`).

Navigation from `/` costs more than before on the pages that reach what `/` does not, because the home page no longer
downloads the whole library ahead of them. The metafile names what they fetch: `/sheet` 422,067 bytes raw, of which
198,365 are `eQuantic.UI.Code` (the formula editor's engine, which `eQuantic.UI.Sheet` imports), 76,903 the sheet engine
and 39,516 the components; `/table` 300,481, the same two engines, since `TableView` takes its spans from the sheet
engine's entry, which is one module per assembly; `/code` 327,673, 228,172 of them the code engine; `/markdown` 89,234,
47,838 of components and 32,168 of the code engine's highlighting. A visit that lands on `/` and then goes to any route
still downloads less in all than the first load of `/` alone before the first change: 323,724 to 484,961 bytes gzip
against 551,102, `/sheet` the largest. Splitting an engine assembly into finer entries is not this change's.

### Measured after the fourth change (the document preloads its graph, Release, Production)

Every route of the dashboard, each cell `after the third change → after the fourth`: the third is the table above, the
fourth is its branch at d5bebdc7c with slice 3's branch (on `main` since slice 2's squash) merged in. Same script, same
build, served in Production; Brotli is the fourth's alone, as the third's table kept it in the JSON. The last column is
the number of `modulepreload` links the document carries, and `--check-preloads` found every route's links equal to its
first load's modules, URL for URL (32 of 32 routes, in Production and in Development, where the dev runtime's closure
replaces the core's).

| route | first load raw | gzip | br | modules | navigation from `/` raw | gzip | br | modules | links |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `/` | 721,883 → 721,708 | 323,724 → 323,590 | 272,318 | 65 → 65 | 0 → 0 | 0 → 0 | 0 | 0 → 0 | 65 |
| `/404` | 624,721 → 624,544 | 276,324 → 276,190 | 231,079 | 36 → 36 | 1,004 → 915 | 671 → 603 | 525 | 1 → 1 | 36 |
| `/azulejo` | 641,374 → 641,198 | 279,305 → 279,170 | 233,746 | 30 → 30 | 21,844 → 21,756 | 6,287 → 6,218 | 5,578 | 1 → 1 | 30 |
| `/board` | 643,899 → 643,725 | 285,432 → 285,298 | 238,650 | 35 → 35 | 5,333 → 5,247 | 2,693 → 2,625 | 2,250 | 2 → 2 | 35 |
| `/charts` | 679,297 → 679,122 | 304,779 → 304,645 | 255,550 | 56 → 56 | 24,265 → 24,178 | 12,616 → 12,548 | 10,914 | 12 → 12 | 56 |
| `/clock` | 624,225 → 623,954 | 275,745 → 275,524 | 230,345 | 31 → 31 | 4,695 → 4,512 | 2,727 → 2,572 | 2,177 | 2 → 2 | 31 |
| `/code` | 947,484 → 947,311 | 402,577 → 402,446 | 336,335 | 50 → 50 | 327,673 → 327,588 | 129,338 → 129,273 | 107,949 | 20 → 20 | 50 |
| `/colors` | 621,554 → 621,380 | 274,221 → 274,087 | 229,144 | 30 → 30 | 2,024 → 1,938 | 1,203 → 1,135 | 976 | 1 → 1 | 30 |
| `/declarative` | 624,865 → 624,685 | 276,373 → 276,239 | 231,135 | 36 → 36 | 1,148 → 1,056 | 720 → 652 | 581 | 1 → 1 | 36 |
| `/desk` | 630,651 → 630,381 | 277,214 → 276,997 | 231,643 | 31 → 31 | 11,121 → 10,939 | 4,196 → 4,045 | 3,475 | 2 → 2 | 31 |
| `/diff` | 904,795 → 904,622 | 384,625 → 384,491 | 320,489 | 47 → 47 | 281,578 → 281,493 | 109,263 → 109,195 | 90,210 | 13 → 13 | 47 |
| `/files` | 684,472 → 684,298 | 304,954 → 304,822 | 255,445 | 45 → 45 | 45,906 → 45,820 | 22,215 → 22,149 | 19,045 | 12 → 12 | 45 |
| `/form` | 664,200 → 663,930 | 296,047 → 295,827 | 247,985 | 52 → 52 | 31,516 → 31,334 | 15,363 → 15,209 | 13,134 | 13 → 13 | 52 |
| `/frames` | 628,268 → 628,093 | 278,553 → 278,419 | 232,920 | 37 → 37 | 4,551 → 4,464 | 2,900 → 2,832 | 2,366 | 2 → 2 | 37 |
| `/frames/inside` | 625,587 → 625,412 | 276,890 → 276,756 | 231,548 | 36 → 36 | 1,870 → 1,783 | 1,237 → 1,169 | 994 | 1 → 1 | 36 |
| `/gestures` | 649,300 → 649,123 | 289,412 → 289,278 | 242,387 | 48 → 48 | 25,583 → 25,494 | 13,759 → 13,691 | 11,833 | 13 → 13 | 48 |
| `/header` | 622,162 → 621,987 | 274,277 → 274,143 | 229,191 | 30 → 30 | 2,632 → 2,545 | 1,259 → 1,191 | 1,023 | 1 → 1 | 30 |
| `/i18n` | 909,665 → 909,492 | 389,575 → 389,441 | 324,912 | 59 → 59 | 269,727 → 269,642 | 104,686 → 104,618 | 86,526 | 17 → 17 | 59 |
| `/identity` | 620,805 → 620,628 | 273,827 → 273,693 | 228,815 | 30 → 30 | 1,275 → 1,186 | 809 → 741 | 647 | 1 → 1 | 30 |
| `/layout` | 626,862 → 626,687 | 276,834 → 276,701 | 231,410 | 32 → 32 | 7,332 → 7,245 | 3,816 → 3,749 | 3,242 | 3 → 3 | 32 |
| `/live` | 623,402 → 623,229 | 275,142 → 275,008 | 229,875 | 30 → 30 | 3,872 → 3,787 | 2,124 → 2,056 | 1,707 | 1 → 1 | 30 |
| `/map` | 621,408 → 621,236 | 274,165 → 274,031 | 229,102 | 30 → 30 | 1,878 → 1,794 | 1,147 → 1,079 | 934 | 1 → 1 | 30 |
| `/markdown` | 713,798 → 713,621 | 317,095 → 316,965 | 266,371 | 64 → 64 | 89,234 → 89,145 | 40,951 → 40,887 | 35,428 | 29 → 29 | 64 |
| `/passkeys` | 629,560 → 629,384 | 278,155 → 278,022 | 232,606 | 36 → 36 | 5,843 → 5,755 | 2,502 → 2,435 | 2,052 | 1 → 1 | 36 |
| `/recovery-codes` | 626,584 → 626,402 | 277,232 → 277,098 | 231,862 | 36 → 36 | 2,867 → 2,773 | 1,579 → 1,511 | 1,308 | 1 → 1 | 36 |
| `/rows` | 629,539 → 629,366 | 278,389 → 278,255 | 232,839 | 36 → 36 | 10,009 → 9,924 | 5,371 → 5,303 | 4,671 | 7 → 7 | 36 |
| `/server-data` | 621,290 → 621,111 | 273,973 → 273,843 | 228,936 | 30 → 30 | 1,760 → 1,669 | 955 → 891 | 768 | 1 → 1 | 30 |
| `/sheet` | 1,041,597 → 1,041,423 | 434,255 → 434,127 | 363,135 | 50 → 50 | 422,067 → 421,981 | 161,237 → 161,175 | 134,967 | 21 → 21 | 50 |
| `/table` | 920,011 → 919,837 | 388,641 → 388,507 | 322,502 | 41 → 41 | 300,481 → 300,395 | 115,623 → 115,555 | 94,334 | 12 → 12 | 41 |
| `/ticker` | 621,307 → 621,035 | 274,371 → 274,151 | 229,200 | 31 → 31 | 1,777 → 1,593 | 1,353 → 1,199 | 1,032 | 2 → 2 | 31 |
| `/uploads` | 633,125 → 632,949 | 280,561 → 280,427 | 234,648 | 37 → 37 | 7,675 → 7,587 | 3,949 → 3,881 | 3,297 | 2 → 2 | 37 |
| `/week` | 651,418 → 651,245 | 288,745 → 288,613 | 241,509 | 35 → 35 | 15,688 → 15,603 | 7,283 → 7,217 | 6,206 | 3 → 3 | 35 |

The modules a page downloads did not change: every count is the same, and every route's bytes are 170 to 275 fewer, all of
them in the app's own modules (the navigation columns move by the same 85 to 185 bytes), which `main` merged in since the
third was measured rewrote; the runtime's set is the same files (its hash, 9df08952d8537483, is the third's). What changed
is when the browser asks for them: the document names the whole graph in its head, so a first load requests every module at
once instead of one import at a time. The browser's resource timing on `/code` (`tests/e2e/tests/document-preloads.spec.ts`):
its 50 modules are each fetched once, every one requested before the page's own module had arrived, and the same document
with its links taken out requests the page's imports only once that module has arrived.

### Measured experiments (scratch tree, the embedded bun 1.4.3, the Server's minify arguments)

The scratch tree copied the runtime's source and made four edits. It rewrote each twin's
`import { … } from "../runtime-exports"` so a sibling twin comes from `./<Sibling>`. It removed both
`export *` of the library. It pointed `runtime-exports.ts`'s two barrel imports (the element engine,
the validation refusal) at their files. It then built three ways:

| build | files | core closure raw | core gzip -9 |
|---|---:|---:|---:|
| `boot.ts` alone (the core) | 1 | 643,299 | 198,166 |
| split, one entry per twin (286) | 515 (228 chunks) | 647,643 | 200,479 |
| split, one entry per component type, one per engine assembly (142) | 265 (123 chunks) | 647,143 | 200,922 |

What stays in the core with the barrel gone: 21 transpiled modules, 40,781 bytes. They are the
element engine (`BuildOwner`, `NodeElement`, `ComponentElement`, `Element`, `ChildSlots`, `NodeSlots`,
`InheritedElement`, `ElementIds`), the gesture arena (`GestureRouter`, `GestureArena*`,
`GestureRecognizer*`), sort placement (`SortPlacement`, `ZonePlacement`, `SortWords`), the validation
refusal (`FieldError`, `ServerValidationException`) and `CodeLanguageRules`. Hand-written core modules
import each of them.

What a type adds beyond the core, in the two split builds:

| entry | per twin: files, raw, gzip | per family: files, raw, gzip |
|---|---|---|
| `CodeEditor` | 78, 289,357, 73,014 | 17, 279,145, 68,823 |
| `CodeDiff` | 79, 274,477, 70,250 | 13, 263,517, 64,306 |
| `Markdown` | 47, 103,207, 28,226 | 33, 100,950, 26,574 |
| `BarChart` | 15, 44,557, 11,566 | 15, 44,337, 11,440 |
| `DataTable` | 6, 24,326, 6,081 | 6, 24,106, 6,030 |
| `Button` | 3, 4,005, 1,434 | 3, 3,785, 1,367 |
| `Card` | 2, 1,260, 598 | 2, 1,040, 542 |
| **`UI` (the factory class)** | 107, 275,022, 75,244 | 93, 272,693, 72,845 |

The dev entry in the same split build shares the core's chunks. It adds 30,308 bytes, and the
production closure holds no module of `src/dev` (read from the metafile).

Projected per page, after all slices (per-family build, with `UI` split into functions). Each page
reaches the library modules it imports and the factories it calls. This is a projection from the
metafile and the sample's intermediate TypeScript, not a served measurement: the after numbers are
taken with the same script once the slices land.

| page | library beyond core: files, raw, gzip | navigation from `/`: files, raw, gzip |
|---|---|---|
| `/` PaymentsPage | 55, 78,028, 19,382 | (home) |
| `/code` | 38, 325,072, 80,247 | 18, 296,062, 73,580 |
| `/sheet` | 37, 338,454, 84,148 | 17, 309,444, 77,009 |
| `/declarative` | 22, 31,537, 7,820 | 0 |
| `/markdown` | 53, 117,454, 31,113 | 29, 84,796, 23,390 |
| `/charts` | 35, 61,680, 15,804 | 9, 18,085, 5,240 |

So the home page would load about 647,143 + 78,028 = 725,171 bytes of runtime and library, against
1,324,662 today. The code editor's engine arrives only with a page that builds one.

### Measured: the app already transpiles the library, differently

eqc writes TypeScript twins of the SDK's components into every app's intermediate folder
(`samples/DefaultUIDashboard/obj/eQuantic/ts/Button.ts`, …, 76 files beside the app's own). No module
imports them. They are not the bytes the runtime embeds. With imports set aside, `Switch.ts` differs
from the pinned `shared/components/Switch.ts`: the app's copy writes
`width - knob - Math.fround(inset * 2)` where the pinned one writes
`Math.fround(Math.fround(width - knob) - Math.fround(inset * 2))`. `NavigationRail`, `Spreadsheet`,
`StatusBar` and `TreeView` differ too. That copy comes from a compilation that sees less, and Decision 1
rests on it.

## Goals / Non-Goals

**Goals:**

- A page downloads, on first load and on navigation, the core and the modules its graph reaches.
- The core is decided by what the boot reaches, held by tests that fail.
- No page loses a component in a first load, a navigation, a hydration or a hot reload.
- The developer writes nothing, and the shipped modules are the pinned, executed twins.

**Non-Goals:**

- Shrinking the core further (`utils`, the vocabulary, the core lowering). The budget comes down to
  the core measured here, and later work lowers it.
- A deferred import a developer writes (Flutter's `deferred as`). The static graph already says what a
  page reaches.
- Photon. Nothing changes there (Decision 5).

## Flutter's answer, and which tree

This is a question about none of Flutter's three trees (`Widget`, `Element`, `RenderObject`). It is
about how the CODE of the classes behind them reaches the device. Flutter on the web (dart2js) writes
one `main.dart.js`, and splits it only where the developer writes a deferred import
(`import 'x.dart' deferred as x;` and `await x.loadLibrary()`): a library is split by hand, and the
call is asynchronous. `docs/FLUTTER-PARITY.md`'s lowering row (#2197) already records the outcome
Flutter gets for render objects, "the lowering of a node arrives with the module of the node's class".
It says that outcome waits on this issue.

We do better than Flutter's answer, and without its cost. ES modules already give a static graph, so
the split falls where the page's code reaches a type. The developer writes no deferred import and no
`await`. The parity row moves from "until then the runtime's barrel imports them all" to the outcome,
in the same pull request as the third change.

## Decisions

### 1. A component module is one per component type, and one per engine assembly, built once by the Server

The module set is built ONCE, in the Server's `BundleRuntime`, as one bun build with `--splitting`.
Its entries are:

- `boot.ts`, which writes `runtime.js`, the core;
- `boot.dev.ts`, which writes `runtime.dev.js`;
- one entry per twin of the component libraries (`eQuantic.UI.Components`, `.Charts`, `.Spreadsheets`);
- one entry per engine assembly (`eQuantic.UI.Code`, `.Sheet`, `.Masking`), a generated module that
  re-exports that assembly's twins;
- one entry per owner module the lowering table declares deferred (`deferredTo(owner)` in
  `shared/lowering/strategies.ts`), such as the code surface's node class. This is what the parity row
  expects to leave the core.

The families come from the C# the twins come from, never from a list. An engine is a vocabulary
namespace other than `eQuantic.UI.Primitives` (`RuntimeProvidedTypeScanner.VocabularyNamespaces`).
The test that writes the twins knows each one's assembly, and it writes the entry list
(`shared/components/modules.generated.json`) where it writes the barrel today. The barrel goes.

Each entry's file is named by the type or the family (`CodeEditor.js`, `eQuantic.UI.Code.js`). Each
shared chunk is `chunks/<name>-<hash>.js`, bun's own naming.

**Per twin, rejected.** It reaches the same bytes as per family (CodeEditor: 289,357 against
279,145), and costs 78 files against 17 for one page that shows a code editor. The engine's 88 twins
are reached together by every component that uses the engine.

**Per family for everything, rejected.** A page that shows a `Button` would download the 306,110
bytes of `eQuantic.UI.Components`.

**Bundled per app, rejected.** The app's bun would bundle the library with the pages, so the chunks
would follow the app's pages rather than the library's entries, which means fewer files. Rejected for
four reasons, all measured or read in this tree:

1. The library twins an app's build writes are another translation (the `Switch.ts` measurement
   above). Bundling them would ship bytes no conformance suite has executed. Bundling the PINNED twins
   per app instead means shipping them as loose modules, with every hand-written module they import
   exported from the core as public runtime surface.
2. bun would then work through about 300 more modules on every build and every save of the served
   eqc. Measured: bun bundled the sample's 22 entry points in 30 to 44 ms (`ModuleBundler`'s
   remarks). The core alone is 248 modules in 17 ms, so this cost is small but paid on every save.
3. A chunk an app's build renames on a save carries an owner module under a new URL, which is exactly
   #2197's hazard (Decision 4). The Server's set never changes while an app runs.
4. The Server's set is the same file for every app on the same SDK, served immutable under its hash.

**Cost accepted:** the set's chunks follow the library's entries, not an app's pages: 123 chunks in
the set. A page downloads only the ones its graph reaches (38 files for the code page in the
projection), and Decision 3 fetches them in parallel.

**How eqc writes the import.** `BundleRuntime` writes `runtime.modules.json` from bun's metafile:
each name an entry exports, mapped to that entry, plus the core's exports. The Server package ships it
at `tools/runtime/`, and a source-tree build finds it in the Server's `wwwroot/`, as `runtime.js` is
found today. eqc reads it where it decides a runtime-provided import today:

- a name the core exports is imported from `@equantic/runtime`;
- any other is imported from `@equantic/runtime/<Entry>`;
- a runtime-provided name the manifest does not hold is a build error (an `EQ` diagnostic), never a
  guessed specifier.

Specifiers are web-only plumbing that no developer reads or writes, so "would this word exist if the
web did not" does not apply to them. They name no vocabulary.

**How the set is served.** The import map gains one prefix entry:
`"@equantic/runtime/": "/_equantic/runtime/<set hash>/"`. `<set hash>` is a hash of the set's files,
written into the manifest by `BundleRuntime`. The core entry stays
`"@equantic/runtime": "/_equantic/runtime/<set hash>/runtime.js"` (or `runtime.dev.js` where the dev
loop is served), so the core and its chunks share one folder and one URL each. The Server embeds the
set and answers `/_equantic/runtime/<set hash>/**` immutable, compressed as `served-assets` requires.
`?v=<BuildId>` on the runtime goes, because the folder carries the identity.

### 2. The core is what the boot reaches, held by tests that fail

The rule: **the core is the static import closure of `boot.ts`**, read from the metafile of the build
that writes it. No list says what is core. The structural cut is that `index.ts` and
`runtime-exports.ts` stop re-exporting the library, and that a twin imports a sibling from the
sibling's file. A core module that needs a twin imports it from its file, as `dom/sortable.ts` and
`shared/element-roots.ts` already do. What is left in the core is then there because a hand-written
module of the core imports it.

Three guards in `tests/eQuantic.UI.Server.Tests`, reading the metafile `BundleRuntime` keeps beside
the bundle:

- **`ServedRuntimeCoreTests.EveryTwinInTheCoreIsImportedByTheCore`**: every transpiled twin in the
  core's closure is imported by a hand-written module of the core. The failure names the twin and its
  importers.
- **`ServedRuntimeCoreTests.NoModuleIsInTwoOutputs`**: no input of the build lands in two output
  files, so a module has one copy and one state.
- **The served-runtime budget** (`Budgets/served-runtime.json`) measures the core's closure (the
  entry and its static chunks) rather than one file. It comes down to the core measured when the third
  change lands, about 200 KB gzip at `SmallestSize` against 426,283 today, and it only comes down.

Rejected: a hand-kept list of core types. It is the same failure as the roster in
`runtime-exports.ts` that fell thirteen components behind (its own comment says so).

### 3. Hydration finds a component because the page's graph imports it, and the document preloads that graph

Measured in the runtime: no core module finds a class by name. `$typeId` is the identity a
component instance carries (`core/component-identity.ts`), compared and never looked up. Hydration
builds the page's tree from the page's class, and every class that tree builds is a static import of
the page's module graph. The boot awaits the page's and the layout's module before it hydrates
(`loadPageModule`). So a page cannot hydrate before its component modules have loaded, and hydration
needs no new lookup.

What does change is the waterfall: HTML, then `runtime.js`, then the page's module, then its
component modules, then their chunks. So the document preloads the page's graph:

- eqc's bundle worker already gets each output's static imports from bun. eqc writes
  `wwwroot/_equantic/modules.graph.json` with, for each page and layout module, the closure of its
  static imports, in the app's set and in the runtime's set (through the manifest).
- The server writes one `<link rel="modulepreload" href="…" nonce="…">` per module of the page's and
  the layout's closure, and per chunk of the core, before the boot script.

Rejected: SSR naming the components it rendered in the markup, and the boot importing them before
hydrating. That is a second, dynamic record of what the static graph already holds. It could
disagree with the graph, and it would add an `await` per component.

### 4. One URL per owner module, and a second registration still throws

#2197's note: an owner module evaluated again under a new URL builds a new strategy object, and
`registerLowering` throws for it. **Choice: an owner module is always imported under one URL.** Every
module of the runtime's set, owner modules included, is served under the set's hash. That hash is
fixed by the SDK's build and never by the app's, so no app rebuild, hot reload or navigation can name
an owner module under a second URL within a document. A hot reload reloads the document
(`location.reload`), which starts a fresh module map anyway.

`registerLowering` keeps throwing for a different strategy of the same kind. Rejected: "a registration
from the same owner replaces the earlier one". It would hide two copies of a module, and two copies
are two of its state (`ModuleBundler`'s remarks give the same reason for splitting), such as a code
surface's clipboard or its watched modifiers. The instrument that fails stays.

The test (the second change): an end-to-end test hot-reloads the sample's `/code` page. It edits `CodeScreen`'s
C#, waits for the reload, and asserts four things: the edit is on screen; the page hydrated
(`__EQ_HYDRATION__.hydrated`); no error was thrown (no "already has a lowering"); and the code
surface's module was fetched under the same URL before and after (the resource timing entries).

### 5. Photon: nothing changes

The native track runs the C# components as .NET in the shells, and never loads `runtime.js` or a
twin. The factory change (Decision 6) is a change to eqc's JavaScript and leaves the C# `UI` class as
it is. No shell, no native test and no native sample is touched.

### 6. A static class that holds no state crosses as functions, and a call imports the one it calls

The `UI` twin is one class whose module imports 93 library modules. A page that calls any factory
reaches all of them. In the sample, 21 page modules and 3 app chunks import `UI`, and one of those
chunks (`AzulejoScreen-m7vswwtq.js`) is in every page's first load, so all 32 pages reach it. Until
this decision ships, no page can skip a component, so it ships first (Decision 8).

**Rule (settled, in eqc, decided by the semantic model):** a static class with no static field, no
static auto-property and no static constructor crosses as one module per method. Each module exports
a function named `<Class>$<method>`, as a nested type is named `<Owner>$<Nested>`. A call to such a
method imports that function from its module. The rule reaches every static class the build writes:
the SDK's (`UI`, `ChartsUI`), a referenced project's, and the app's own, the generated `AppUI`
included. bun then splits an app's functions by page as it splits any module, and drops what no page
calls. A static class with any of the three crosses as one class, as before.

Where the function rides: until the module set exists (the second change), the runtime's barrel
exports the SDK's functions as it exports `UI` today. From the second change on, the module set places
each function in the entry of the type the method returns. `UI.Button`'s function rides in `Button`'s
entry, and a factory returning a core type (`Column`, `Text`) rides in the core.

Rejected:

- **Inlining a factory's body at the call.** It is general inlining, with argument order, defaults and
  single evaluation to own, and two factories (`Gap`, `DotBadge`) return another type's static call.
- **Lowering a factory to the constructor it mirrors.** Nine of the 119 factories are not a bare
  `new`: the containers add `children`, `TableViewport` and `RawGestureDetector` set an init tail,
  `Gap` and `DotBadge` forward. It would also need a marker for which classes are factory surfaces.
- **Limiting the rule to factory surfaces.** It would need that marker. The same rule serves an app's
  own helper classes, and the Conformance suite proves the calls either way.
- **Keeping `UI` whole.** Measured above: 272,693 bytes for every page that writes `Column(…)`.

### 7. Packaging: the developer writes nothing

The Server package ships the set under `tools/runtime/` (the folder, `runtime.js`, `runtime.dev.js`,
the chunks and `runtime.modules.json`) and embeds the same files for serving. The SDK's
`CopyEQuanticRuntime` copies the set's folder beside the app's modules, as it copies `runtime.js`
today, for the tools that load them outside a server. The VS Code extension's preview
(`extensions/vscode/src/project.ts` and `extension.ts`) reads `wwwroot/_equantic/runtime.js`, the
Server's `wwwroot/runtime.js` or its own bundled `runtime/runtime.js`. It follows the import-map
prefix to the set's folder, and the extension packs the whole set. That is a task of the second change.
No `PackageReference`, property, setting or template parameter is added, so
`developer-surface.baseline.txt` does not move. `eqc` takes the manifest's path in its response file
(`--runtime-modules`), and the SDK writes that argument, not the developer.

### 8. Slices: one OpenSpec change and one pull request each, in this order

| # | change | what | points | proof |
|---|---|---|---:|---|
| 1 | `sdk-components-1-a-stateless-static-class-crosses-as-functions` (this one, with this design) | Stateless static classes cross as functions (`UI`, `ChartsUI`, `AppUI`, an app's own) | 5 | the component pins and the Conformance suite on both sides; every sample page served; the app's own chunks measured |
| 2 | `sdk-components-2-the-module-set-and-the-code-family` | The module set, the manifest, the serving, the dev runtime in one build, eqc's routing, the extension's preview, and the code family out of the core (`eQuantic.UI.Code`, the components built on it, the code surface's owner module) | 8 | the sample's `/code` and `/diff` first load and navigation in a browser; the hot reload of `/code`; the Conformance suite; the measuring script |
| 3 | `sdk-components-3-the-library-leaves-the-core` | The rest of the library and the other deferred owner modules out of the core; the core guards; the budget lowered; the parity row | 5 | every sample's pages, first load, navigation and hydration (`__EQ_HYDRATION__`); the budget |
| 4 | `sdk-components-4-the-document-preloads-its-graph` | The document preloads the page's graph; the after table | 3 | the measuring script before and after; a browser's resource timing shows the page's modules fetched in one round; CSP holds |

Each pull request archives its own change before it merges, so `openspec/specs` on `main` matches the
code on `main` after each one. Once this change is archived, its design lives at
`openspec/changes/archive/<date>-sdk-components-1-a-stateless-static-class-crosses-as-functions/design.md`,
and the other three point there.

The second change keeps the barrel for everything but the code family. The core then still reaches
the code family's modules that the rest of the library reaches, and bun keeps those in a chunk of the
core. Measured: 219,938 of the family's 301,270 bytes are still reached by the rest of the library,
because `Markdown` imports `CodeBlock`, and the sheet engine (`SheetController`, `SheetNameBox`) and
`EntryLines` import `CodeEditorController`. The second change proves the mechanism on pages that no
longer reach `UI`'s whole library, and the third takes the bytes. The sheet engine reaching the code
editor's controller is also why the `/sheet` page's projection carries most of the code engine.

## Decision 6, as the first change shipped it

- **A constant is not a field.** A `const` crosses as a module constant (`Class$name`) and does not keep a class whole.
  A static property of any kind (computed ones included), an event, a static constructor, an operator, a C# 14
  extension block, a type parameter (the class or an owner) and a static field each keep the class whole.
- **The classes the rule reaches**, counted on this tree: the SDK's 25 (`UI`, `ChartsUI`, `SpreadsheetsUI`,
  `MarkdownParser`, `MermaidLayout`, `BarChartLayout`, `ValueScale`, `ControlMetrics`, `MenuPanel`, `CodeHoverCard`,
  `CodeGoToView`, `CodeSignatureCard`, `CodeCompletionView`, `CodeDiffer`, `CodePatch`, `SheetKeymap`,
  `SheetReference`, `TsvCodec`, `Rules`, `SortPlacement`, `SortWords`, `ZonePlacement`, `ChildSlots`, `UiThread`,
  `ProviderRequest`), two of the samples' own (one in `SharedLibrary`, one in `PhotonDesktop`; thirteen stay whole) and
  the generated `AppUI` of each app. `CodeKeymap` stays whole: a private static field keeps it so, which only the
  assembly itself shows an app.
- **Source and assembly answer alike.** A reference shows public members only, so the rule reads the assembly's own
  metadata for a class that is not source (`StaticFunctions`), and `AStaticClassCrossesTheSameWhereItIsWrittenAndWhereAnAppReadsItTests`
  holds every public static class of the SDK to one answer both ways.
- **A host with no project compilation keeps every class whole** (the playground's one-file mode, a resolver with no
  compilation): the parser, the resolver and a call each read their own file's model there and could answer apart.
  The SDK's own factories are the exception, since the runtime ships them as functions whatever the host.

## Risks / Trade-offs

- **More requests.** A first load goes from 4 modules to about 40 to 60 (projection). HTTP/2
  multiplexes them, and the fourth change fetches them in one round. The measuring script reports the
  count, so a regression shows.
- **A twin in two outputs.** If the cut misses a barrel import, a twin can land both in the core and
  in a component chunk, which means two states. `NoModuleIsInTwoOutputs` fails on it.
- **A runtime-provided name missing from the manifest** fails the app's build. The manifest is written
  from the same metafile as the bundle, so they cannot disagree, and the error names the type.
- **Pin churn of the first change.** Every app static class the rule reaches changes its twin's shape.
  The first change's task 1.1 lists them before any is written.
- **CSP.** A `modulepreload` link is fetched under `script-src`. The links carry the page's nonce.
  (Not measured: the fourth change proves it against the strict policy the sample serves.)
- **Hot reload with a changed SDK**: a framework developer who edits the runtime gets a new set hash,
  and the next reload gets a new document. A page is never handed two sets.

## Migration Plan

Each change is its own pull request, in the order of Decision 8. An app built against any of them
works, because the barrel exports whatever has not moved yet. There is no developer migration line: no
app writes these imports or these calls in JavaScript. Rollback is a revert of one change, since
nothing persists.

## Open Questions

- **A `const` in a static class.** Roslyn models a constant as a static field (`IFieldSymbol.IsConst`),
  and C# bakes its value into every reader, so it holds no state. The settled rule says "no static
  field". The first change's task 1.1 counts the static classes a constant alone keeps whole, and the
  engineer records in Decision 6 whether a constant counts.
