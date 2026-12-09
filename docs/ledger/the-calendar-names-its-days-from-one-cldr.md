- **2026-12-09 · A calendar names its days from one CLDR, the same on every host**: a Bug under #202
  ([#2032](https://github.com/eQuantic/equantic-ui/issues/2032)). #2019 headed a calendar's columns with .NET's
  `ShortestDayNames`, which is the host's table: CLDR's short width on macOS and Linux and its narrow width on Windows,
  so an app served from Windows, and a Photon app there, headed its days with single letters ("S M T W T F S", "D S T
  Q Q S S") where Linux read "Su Mo Tu" and "dom. seg. ter.". The SDK now carries CLDR 49.0.0's short day names
  (`CldrDayNames`, 307 locales, the gregorian format context .NET's ICU path reads), written by
  `scripts/generate-day-names.cs` from npm's `cldr-dates-full` and `cldr-core` pinned by version and sha512, and
  `CalendarNames.DayNamesShortFor(CultureInfo)`, the one new member, looks a culture up by its name and its parents;
  zh-TW, which CLDR files as zh-Hant-TW, is listed by its likely script. The server's format data sends the same names,
  so the browser follows, and the host-split test attribute and its Windows case are gone. Proved on Windows: with the
  host's names six header cases fail, and without the zh-TW entry its case fails. Proposed and archived through
  OpenSpec (`openspec/specs/month-grid`).
