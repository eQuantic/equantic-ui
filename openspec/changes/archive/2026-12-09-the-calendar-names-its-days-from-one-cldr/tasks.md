## 1. The table

- [x] 1.1 `scripts/generate-day-names.cs`: downloads `cldr-dates-full` and `cldr-core` 49.0.0, refuses a tarball whose
  sha512 is not the pin, and writes `CldrDayNames` (each locale whose short names differ from its parent's, and the
  language-region names whose likely script the parent lookup would miss).
- [x] 1.2 Check: run twice, it writes the file byte for byte; the table answers the names the issue measured on Linux.

## 2. The readers

- [x] 2.1 `CalendarNames.DayNamesShortFor(CultureInfo)` looks the culture up by name and by its parents, hands out a
  read-only copy, and keeps .NET's names for the invariant culture and an unknown one; `DayNamesShort` reads it for the
  active culture; `CultureFormatBridge` sends it.
- [x] 2.2 Check: `CalendarNamesFixtureTests.TheHeaderNamesItsDaysOneWay_OnEveryHost` on Windows; with the host's
  `ShortestDayNames` six cases fail, and without the zh-TW entry the zh-TW case fails.

## 3. Records

- [x] 3.1 The host-split `GlobalizationFact` and its Windows case go; the calendar tests read the carried table; the
  runtime's comments; the ledger entry; the wiki's Localization page in five languages and Upgrading in two, on the
  wiki branch of the same name.
- [x] 3.2 Check: the calendar suites of `eQuantic.UI.Web.Tests` and `eQuantic.UI.Native.Engine.Tests`, the docs
  guards, `check-openspec.sh`.
