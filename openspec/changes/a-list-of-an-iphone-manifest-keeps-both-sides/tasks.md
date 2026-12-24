## 1. The lists are joined

- [x] 1.1 `ManifestLists` joins the three lists of the compiled manifest and the declared ones. Verify: `ManifestListsTests`, which fails with the app's entries left out, with the declared ones left out, with an entry written twice, and with a dictionary of capabilities left as it is
- [x] 1.2 `EqJoinManifestLists` runs between Apple's compilation and the hand-over, and the joined file is merged after the compiled manifest. Verify: `IosManifestTargetsTests` and `EveryProgramTheSdksStartTests`
- [x] 1.3 The SDK's own lists are in `PhotonDefaults.plist`, which overwrites nothing. Verify: `PhotonAppPlistTests` and `NativeSdkEvaluationTests`

## 2. Against Apple's own packaging

- [x] 2.1 The Wallet built with an `Info.plist` of its own holds both sides of each list, on the SDK as it was and with the fix, and with the most plausible wrong ones: the declared list merged last, and the SDK's lists still over the app's
- [x] 2.2 `scripts/check-ios-launch.sh` builds that app, reads its lists and opens a link on the declared scheme on the simulator. Verify: it fails on the SDK as it was
- [x] 2.3 The entry leaves the app's file and the next build has the declared scheme alone, with no clean build between.
  Verify: the file is edited in place, and the entry stays without `EqWatchAppManifest`
- [x] 2.4 Android and the Mac are measured with an app that has a manifest of its own, and what was found is on #2658

## 3. A capability nobody is asked about (#2689)

- [x] 3.1 `CapabilityDeclarations` reads a call by its parameters, and the builder takes the network's state with no reason.
  Verify: `CapabilityPermissionTests`, which fails on the code as it was, with a declaration read by its count of
  arguments, and with any empty reason let through
- [x] 3.2 A capability is read by its constant value, and one the build cannot read, or a blank reason, is refused where it
  is declared (#2708). Verify: `CapabilityPermissionTests` and `ACapabilityWithNoApiTests` fail with the member known by its
  spelling, with a declaration the build cannot read dropped, and with an empty reason alone refused
- [ ] 3.3 An Android app that declares it has the permission in its merged manifest, and has none without the call

## 4. Documentation

- [x] 4.1 The wiki's Photon page says what an app's own `Info.plist` adds to what its C# declares, in every language, under the release's mark, and Upgrading has its entry
- [x] 4.2 The wiki's Capabilities page says how the network's state is declared, and its example of a reason is one the
  build reads, in every language
- [x] 4.3 One entry for the ledger citing #2658, #2689 and #2708, as a file of its own under `docs/ledger/`
