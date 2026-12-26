## 1. The controller asks who draws the field

- [x] 1.1 `CodeGoTo.HasField`, set by `CodeEditor`
- [x] 1.2 `GoToLine` and `GoToSymbol` answer false without it, and `CanExecute` says the same
- [x] 1.3 Several places go to the first without it, held for F4, and nothing found keeps no message
- [x] 1.4 A diff, and a sheet whose cell is being edited, is drawn again when an answer moves the caret

## 2. Proof

- [x] 2.1 `TheGoToChords_AreTheEditors_OnlyWhereItsFieldIsDrawn` and `ADiff_IsTypedInAfterAGoToChord`
  fail over the old engine, in both keyboard traditions
- [x] 2.2 `WhileTyping_TheCodeEnginesGoToChords_OpenNothingUnseen`, a cell and the name box, fails over the old engine
- [x] 2.3 `WhereNoFieldIsDrawn_TheFirstOfSeveralPlaces_IsGoneTo_AndF4WalksTheOthers`,
  `WhereNoFieldIsDrawn_ReferencesAreWalkedFromTheFirst`, `WhereNoFieldIsDrawn_ADeclarationGoesToItsFirstUse` and `NothingFound_HoldsEscape_OnlyWhereItIsSaid` fail over the old
  engine
- [x] 2.4 The twin's sessions run one in four with no field, on both sides
- [x] 2.5 A diff in a browser: the chord, then what is typed
- [x] 2.6 `OnPhoton_AnAnswerThatArrivesLater_DrawsADiffAgain` and `code-diff.spec.ts` fail over a diff that does not hear
  its go-to, and `AnAnswerThatArrivesLater_DrawsTheSheetAgain_WhereItMovedTheCaret` over a sheet that does not

## 3. Around the change

- [x] 3.1 The public API, the served runtime's budget and the pages' records
- [x] 3.2 The wiki in five languages and Upgrading in both, on the wiki's branch
- [x] 3.3 The ledger, and the company site searched for what the change alters
