# Tasks

## 1. What stays

- [x] 1.1 The manifest leaves out what holds a hand of the host. Verify: `HostHandTests.AHand_IsNotInThePagesData` fails on main's generator and with a rule that knows the navigator alone
- [x] 1.2 Data still crosses. Verify: `HostHandTests.Data_IsInThePagesData` fails with a rule that keeps every class of the SDK's
- [x] 1.3 Every class of the contract that keeps something in private stays, and every one that keeps nothing crosses but for a list with its reasons. Verify: `HostHandTests.AClassOfTheContractThatKeepsSomethingInPrivate_NeverCrosses` and `AClassOfTheContractThatKeepsNothingInPrivate_Crosses` read each assembly whole
- [x] 1.4 A record always given one stays, and one that may hold none or that computes it crosses. Verify: the same two tests fail with a rule that reads no member, with one that reads the ones that may be null, a tuple's included, and with one that reads the computed ones. A type that holds itself with a longer argument each time ends the walk: without the bound the test's process dies, and `HydrationSpecEmissionTests.ARecordThatHoldsItselfWithALongerArgument_HasASpecThatEnds` holds eqc to the same
- [x] 1.5 The browser starts with its own. Verify: `HydrationCrossingTests.WhatIsNoData_StaysWithTheSideThatMadeIt` and `HydrationAssertTests.APageThatKeepsItsNavigator_Hydrates` fail on main, and `AFormFilledFromWhatThePageLoaded_HoldsItOnBothSides` runs the wiki's example

## 2. What the server fills in

- [x] 2.1 EQ2117 names the place. Verify: `HostHandTests.AHandTheServerFillsIn_FailsTheBuild` fails without the check and with one that reads assignments alone
- [x] 2.2 A read is accepted. Verify: `HostHandTests.AReadOfOne_IsNoMistake`
- [x] 2.3 A hand under another name, in an override of a base's prefetch and in a private method only the server's code calls is followed, and one the browser calls too is not. Verify: `HostHandTests.AHandTheServerFillsIn_FailsTheBuild`, `APrefetchThatOverridesTheBases_IsTheServersToo`, `WhatOnlyTheServersCodeCalls_IsTheServersToo`, `WhatAServerActionCallsToo_IsTheServersToo` and `WhatTheBrowserCallsToo_IsNoMistake`
- [x] 2.4 A service a page is given is the server's to use. Verify: `HostHandTests.AServiceOfTheSdksThatThePageIsGiven_IsTheServersToUse`

- [x] 2.5 A list, a dictionary, a query's answer and a lambda lead to the hands they hold, and what the code makes for itself is its own. Verify: the rows of `AHandTheServerFillsIn_FailsTheBuild` and `AReadOfOne_IsNoMistake`, each failing with a version of the rule that gets it wrong

## 3. Docs

- [x] 3.1 `IServerPrefetch`'s documentation, `docs/DIAGNOSTICS.md`, the diagnostics baseline and the wiki's Diagnostics, ServerIntegration and Upgrading pages say it, in every language they are written in
- [x] 3.2 The ledger entry under `docs/ledger/`, citing #2771
