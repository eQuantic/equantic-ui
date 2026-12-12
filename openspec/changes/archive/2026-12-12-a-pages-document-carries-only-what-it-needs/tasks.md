# Tasks

## 1. Measure first

- [x] 1.1 Publish the benchmark's eQuantic.UI app, the dashboard sample and the benchmark's Blazor Server app in Release,
      serve them in Production, fetch `/`, `/grid`, `/form` and four dashboard routes, split each document into its
      parts, and write the table into #2283 before any change

## 2. What every page carries alike is linked

- [x] 2.1 `ShellResources`: the frame rules, the faces and the theme's stylesheet per mode, and a non-Photon theme's data,
      named by the hash of their text and answered from `/_equantic/shell/<file>` immutable and compressed
- [x] 2.2 The shell's template links them; `DocumentShellTests`, `FontServingTests` and `AppFrameCssTests` read them
      where the page links them; a theme other than Photon crosses as a linked script that runs before the boot
- [x] 2.3 The invariant culture's format left out of `__EQ_CULTURE__`

## 3. Nothing the DOM does not need

- [x] 3.1 Template comments (`{{!-- … --}}`) dropped by `HtmlTemplateEngine`; the shell's template written with them
- [x] 3.2 The nonce written only under a policy; `ShellNonceTests` under one, and a case with none
- [x] 3.3 `eq-press` on every pressable, in the web realizer and its TypeScript twin, with its rule in the theme's
      stylesheet; the parity fixtures regenerated with the diff read

- [x] 3.4 `eq-box` on every Box, Row and Column, in the web realizer and its TypeScript twin, with its rule first of
      the theme's class rules; the parity fixture regenerated with only that swap in it

## 4. The guard

- [x] 4.1 `DocumentBudgetTests`: every route of the dashboard held to its record, one file per route,
      `EQ_UPDATE_DOCUMENT_BUDGET=1`

## 5. Prove it

- [x] 5.1 The suites: Compiler, Conformance (`EQ_REQUIRE_JS=1`), Web, Server and TestRuntime
- [x] 5.2 The e2e hydration specs (`every-route.spec.ts`, `hot-reload-code.spec.ts`) in Chromium
- [x] 5.3 Measure again with the same split, and write the after table into #2283

## 6. Documentation

- [x] 6.1 The wiki pages that describe the document, in English, Portuguese, Spanish, French and German, on a wiki
      branch named like this one; a ledger entry under `docs/ledger/` citing #2283
