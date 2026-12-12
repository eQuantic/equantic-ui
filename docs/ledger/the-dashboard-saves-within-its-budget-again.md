- **2026-12-11 · Main's samples job green again after #2231.** The dashboard's `/sheet` had referenced the formula
  package, and a package eqc compiles from its sources costs every save of any page its compile (#2224): the fastest
  warm save of the dashboard read 2044 ms, then 4367 ms, on the macOS runner, against a budget of 1500. The dashboard
  stops referencing the package until #2224 lands, its `/sheet` holding values as before, and a warm save reads
  311 ms again; the Studio's gallery keeps calculating ([#2249](https://github.com/eQuantic/equantic-ui/issues/2249)).
