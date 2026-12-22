- **2026-12-22 · The merge queue asks macOS for less.** From 2026-12-19 to 2026-12-22, 17 of the 20 merge-group runs
  that failed did so for the Mac they ran on. Nine lost the runner of `samples` in the cross-target goldens step, about
  50 minutes in and with no log, and nine had a macOS job no runner took. The goldens step now runs on Linux, in
  `test (ubuntu-latest, rest)`, where a pull request's own run holds it too, and the macOS runtime packages, which are
  committed zips, pack on Linux under the check's name. A group asks for three macOS jobs rather than four
  ([#2412](https://github.com/eQuantic/equantic-ui/issues/2412)).
