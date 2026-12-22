# Tasks

## 1. The call as C# reads it

- [ ] 1.1 A call whose method is in parentheses is the call without them (#2682). Verify: `ACallWithItsMethodInParentheses_IsTheCallWithoutThem`
- [ ] 1.2 An out named `_` is the variable of that name where there is one, and what a generic call hands back knows its closed type (#2683). Verify: `WhatACallHandsBack_IsWhatItsOutsAre`
- [ ] 1.3 A member read and written through `base` is this object's, and a record's own `Deconstruct` as a group on it is refused (#2684). Verify: `AMemberReadThroughBase_IsTheObjectsOwn`, `ARecordsOwnDeconstruct_AsAGroup_IsRefused`
- [ ] 1.4 A record struct's own `Deconstruct` reads the variable when each part is assigned (#2685). Verify: `ARecordStructsParts_AreReadWhereItIsKept`

## 2. The copy of a value (#2686)

- [ ] 2.1 The copy is taken when the write is due, and the value is evaluated ahead of it only where it can reach what is written into. Verify: `AValue_IsCopiedWhenItIsWritten`, `TheValueIsEvaluatedAheadOfTheCopy_OnlyWhereItCanReachIt`
- [ ] 2.2 A `ref` parameter is the caller's variable. Verify: `ARefParameter_IsTheCallersVariable`, `TheReceiverOfARefExtension_IsWrittenInPlace`

## 3. The block of a `switch` (#2687)

- [ ] 3.1 What more than one section names is declared in front of them, typed in TypeScript. Verify: `ALocalOfASwitchBlock_IsEverySections`, `ALocalTheSectionsOfASwitchShare_IsDeclaredInFrontOfThem`

## 4. A glyph named alone (#2688)

- [ ] 4.1 It is written as its construction, and one the app may assign is read. Verify: `AGlyphNamedAlone_IsTheGlyphItsClassNames`, `AGlyphTheAppAssigns_AndOneOfTheClassAround_AreRead`

## 5. Proof

- [ ] 5.1 Each test above fails on main's transpiler, and with the wrong version of its fix
- [ ] 5.2 The component pins and the runtime's twins move only where a rule above moves them
- [ ] 5.3 Every test project passes
- [ ] 5.4 The wiki's pages say it, in every language, and the ledger has its entry
