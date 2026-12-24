# Tasks

## 1. What stays

- [ ] 1.1 The manifest leaves out what holds a hand of the host. Verify: `HostHandTests.AHand_IsNotInThePagesData` fails on main's generator and with a rule that knows the navigator alone
- [ ] 1.2 Data still crosses. Verify: `HostHandTests.Data_IsInThePagesData` fails with a rule that keeps every class of the SDK's
- [ ] 1.3 Every class of the SDK's that keeps something in private stays. Verify: `HostHandTests.AClassOfTheSdksThatKeepsSomethingInPrivate_NeverCrosses` reads them by reflection
- [ ] 1.4 A record that always holds one stays, and one that may hold none crosses. Verify: the same two tests fail with a rule that reads no member and with one that reads the ones that may be null
- [ ] 1.5 The browser starts with its own. Verify: `HydrationCrossingTests.WhatIsNoData_StaysWithTheSideThatMadeIt` and `HydrationAssertTests.APageThatKeepsItsNavigator_Hydrates` fail on main

## 2. What the server fills in

- [ ] 2.1 EQ2117 names the place. Verify: `HostHandTests.AHandTheServerFillsIn_FailsTheBuild` fails without the check and with one that reads assignments alone
- [ ] 2.2 A read is accepted. Verify: `HostHandTests.AReadOfOne_IsNoMistake`
- [ ] 2.3 A service a page is given is the server's to use. Verify: `HostHandTests.AServiceOfTheSdksThatThePageIsGiven_IsTheServersToUse`

## 3. Docs

- [ ] 3.1 `docs/DIAGNOSTICS.md`, the diagnostics baseline and the wiki's Diagnostics, ServerIntegration and Upgrading pages say it, in every language they are written in
- [ ] 3.2 The ledger entry under `docs/ledger/`, citing #2771
