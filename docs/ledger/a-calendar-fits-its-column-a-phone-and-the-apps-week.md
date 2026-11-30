- **2026-11-29 · A calendar fits its column, a phone, and the app's week**: a calendar's header reads the culture's
  short day names, .NET's `ShortestDayNames`, in every culture: pt-PT's abbreviated names were whole words cut to
  "domi…" in a 44 dp column, and en-US now reads "Su", fr-FR "di", de-DE "So.". The server sends the table with the
  culture's format data and the browser reads it verbatim; a culture switched while its data could not be fetched
  reads `Intl`'s abbreviated names, pinned and documented. `Calendar`, `DatePicker` and `DateTimePicker` take
  `firstDayOfWeek`, and a `DatePicker` opens its calendar in a `BottomSheet` in a compact window, on the web and on
  Photon. A modal layer leaving with its exit motion on the web stops being a trap as it starts leaving, so a sheet,
  a dialog or a drawer closed with Esc gives the focus back to its opener instead of the page's body ([#2019](https://github.com/eQuantic/equantic-ui/issues/2019),
  [#2020](https://github.com/eQuantic/equantic-ui/issues/2020), under
  [#202](https://github.com/eQuantic/equantic-ui/issues/202)). Proposed and archived through OpenSpec
  (`openspec/specs/month-grid`).
