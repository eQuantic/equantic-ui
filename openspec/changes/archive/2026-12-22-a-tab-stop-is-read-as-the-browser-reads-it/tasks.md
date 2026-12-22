## 1. One rule for a Tab stop

- [x] 1.1 Ask Chromium and Firefox about each case and write the table, `tab-stops.fixture.json`
- [x] 1.2 `shared/tab-stops.ts`, read by `dom/focusables.ts`, `lowering/focus.ts` and `lowering/focusables.ts`
- [x] 1.3 `Focusables.IsTabStop`, read by the lowering of `Focus` and by what decides a scroll view's stop
- [x] 1.4 `tab-stops.spec.ts` in the runtime's suite fails over the old copies (24 of 32) and passes over the rule
- [x] 1.5 `ATabStopIsReadAsTheBrowserReadsItTests` fails over the old rule on the server and passes over the new one
- [x] 1.6 `tests/e2e/tests/tab-stops.spec.ts` passes in Chromium and in Firefox

## 2. Photon shows where a surface types

- [x] 2.1 `PhotonHost.ScrollIntoView` reveals a surface's caret or active cell
- [x] 2.2 `PhotonHost.RevealRect` goes up through every scroll view, on screen or not, the innermost first
- [x] 2.3 `ASurfaceTallerThanItsView_IsShownWhereItTypes`, `AnEditorThatScrollsItself_InAPageThatScrolls_IsShownWhereItTypes`
  and `AControlInAStripBelowTheFold_IsBroughtIntoView_AcrossAndDown` fail over the old reveal and pass over the new one
- [x] 2.4 `ASheetScrolledAwayFromItsActiveCell_IsBroughtIntoView_AndThePageStopsThere` and
  `TabsPressedBeforeTheNextFrame_EachScrollFromWhereTheLastOneLeftTheView` fail over the first version of the reveal and
  pass over this one

## 3. Around the change

- [x] 3.1 The served runtime's budget
- [x] 3.2 The ledger, and the company site searched for what the change alters
