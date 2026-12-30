# Tasks

## 1. The web's order (#2337)

- [x] 1.1 `pinned-layers.ts` counts what each header stands under after a pass, and takes the count off an element that
  needs none. The theme's sheet lowers a header by it
- [x] 1.2 Proof on mounted pages: a bar over the sections before and after it, nested sections, two headers of one parent,
  a bar a component builds, one in a wrapper that draws no box, a header inside a header, a floating one, and
  a page that changes. Eight wrong implementations of the first form, a `z-index` written by the runtime, were each caught
- [x] 1.3 In chromium and in firefox, the topmost element across the toolbar's band at the push-off offset is the bar, and
  the case fails without the change
- [x] 1.4 A menu open inside a section's header is over the bar and the header stays under it, in chromium and in firefox,
  and the case fails with a rule that lifts the header
- [x] 1.5 A tooltip of a section's header is over the bar while it shows, and the bar is what is there once Escape hides it,
  in chromium and in firefox

## 2. Photon's order (#2748)

- [x] 2.1 A header held by a component, by two, by a wrapper that draws no box and by both is painted over the rows and
  takes its press. The case fails with the walk as it was, and with one that looks through components alone

## 3. The first window (#2690)

- [x] 3.1 A view of a fixed height hands its slivers that height before the report, taller and shorter than the guess, and
  one that states none hands the guess, on the web and on Photon. Both fail without the change
- [x] 3.2 The transpiled twin and the served documents' budgets are written again

## 4. Documentation

- [x] 4.1 The wiki's lists page in every language
- [x] 4.2 One entry under `docs/ledger/`

## 5. Gate

- [x] 5.1 The whole suites, and the review rounds
