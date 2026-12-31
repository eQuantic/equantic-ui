- **2026-12-31 · A page with no date downloads no date type**: the last slice of #2339
  ([#3047](https://github.com/eQuantic/equantic-ui/issues/3047)). Once each semantic was a name, the core still held every
  date type, their formatter and their readers, because `CultureCalendar`, which only a drawn calendar asks, hands over days
  and was exported with the vocabulary. It is a module of the set now, imported by the page that draws a calendar. A test
  builds four pages over the served set and reads what each downloads: a count brings neither the dates nor the decimal, a
  date brings the dates, a price the decimal, and one that is there and should not be is named with what imports it. With the
  slice before it, the core went from 215,091 to 168,822 bytes gzip, and the dashboard sample's `/` from 300,780 to 276,582
  (`docs/SERVED-RUNTIME-GROWTH.md`).
