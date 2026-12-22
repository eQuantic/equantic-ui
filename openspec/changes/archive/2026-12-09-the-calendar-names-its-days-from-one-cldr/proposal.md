## Why

Closes #2032, a Bug under #202 (date pickers). #2019 headed a calendar's columns with .NET's
`DateTimeFormatInfo.ShortestDayNames`, so that pt-PT's whole-word abbreviations fit a 44 dp column. That table is the
HOST's: .NET answers it with CLDR's short width on macOS and Linux ("dom. seg. ter.", "Su Mo Tu") and with its narrow
width on Windows ("D S T Q Q S S", "S M T W T F S"), measured on the runners of #2029. The browser reads the server's
table, so the same app showed single, ambiguous letters when served from Windows and short names when served from
Linux, and a Photon app on Windows did the same.

## What Changes

- **The SDK carries the table.** `CldrDayNames`, in `eQuantic.UI.Primitives`, holds CLDR 49.0.0's short day names
  (the gregorian calendar's format context, the one .NET's ICU path reads), written by `scripts/generate-day-names.cs`
  from the `cldr-dates-full` and `cldr-core` packages pinned by version and sha512 integrity. A locale is listed where
  its names differ from its parent's, and a name .NET uses without the script its region implies (zh-TW, filed by CLDR
  as zh-Hant-TW) is listed where the parent lookup would land on the wrong script.
- **`CalendarNames.DayNamesShort` reads it on every host**, through the new `CalendarNames.DayNamesShortFor(CultureInfo)`,
  which looks a culture up by its name and then by the name with its last subtag removed. The invariant culture, and a
  culture CLDR does not name, keep .NET's own names; the invariant culture's are .NET's constants on every host.
- **The format data the server sends carries the same names** (`CultureFormatBridge`), so the browser's header follows.
- The host-split test attribute (`GlobalizationFact`) and the Windows case go; one case reads the same header on every
  host.

For a developer nothing is written. A calendar served from Windows, and a Photon calendar on Windows, now read "Su Mo
Tu" and "dom. seg. ter." where they read single letters.

Parts reached: `eQuantic.UI.Primitives` (`CalendarNames`, the generated `CldrDayNames`), `eQuantic.UI.Web`
(`CultureFormatBridge`), the runtime's comments. The public surface grows by one member,
`CalendarNames.DayNamesShortFor(CultureInfo)`; the developer surface does not move. Nothing is broken.

Principles followed: the structural fix over the patch (the SDK states the width it means instead of inheriting the
host's), and one writer per generated file, pinned and reproducible.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `month-grid`: the header's short day names are CLDR's short width from the table the SDK carries, the same on every
  host.

## Impact

- `scripts/generate-day-names.cs` (new) and `src/eQuantic.UI.Primitives/Text/CldrDayNames.cs` (generated).
- `src/eQuantic.UI.Primitives/Text/CalendarNames.cs`, `src/eQuantic.UI.Web/CultureFormatBridge.cs`.
- Tests: `CalendarNamesFixtureTests`, `CalendarTests`, `ComponentParityFixtureTests`,
  `ACalendarFitsItsColumnsAndAPhoneTests`; `GlobalizationFact` removed.
- The wiki's Localization page in five languages and its Upgrading page in two.
