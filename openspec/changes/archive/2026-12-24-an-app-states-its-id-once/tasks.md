# Tasks

- [x] 1. Settle the id in one file, and give .NET's name the same value
- [x] 2. A default both systems take, and a warning (EQ4015) in a build that is not Debug
- [x] 3. Refuse two different ids, compared as written (EQ4014), and name `EqBundleId` in EQ3009
- [x] 4. Tests: each platform with the id stated under either name and with none, in the project and in each file MSBuild
  reads after it, the table of default ids, the refusal and the warning. Verify: each fails with the fix taken out
- [x] 5. The template's app, moved to `net10.0-android` and to `net10.0-ios` with no other line, builds in CI
- [x] 6. The wiki's Photon page says where the id comes from, Diagnostics has EQ4014 and EQ4015, and Upgrading the changed defaults, in
  every language each is written in
