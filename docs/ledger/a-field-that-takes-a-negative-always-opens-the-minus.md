- **2026-12-06 · A field that takes a negative value always opens the minus, and a value field is never autocorrected
  on the web**: a Bug under #190 ([#2115](https://github.com/eQuantic/equantic-ui/issues/2115)), found in the review of
  #2077. `NumberInput` and `MoneyInput` took a sign only below a negative `min`, yet with no `min` they hand on a
  negative value, and one bounded only by a negative `max` takes nothing else, so on an iPhone both opened a pad that
  could not type what they accept. They now keep the pad only when their `min` is zero or more. **The keyboard of a
  field with no `min` changes**: a phone opens one with the minus, the web the text keyboard; a field that is never
  negative says `min: 0`. And the web now writes `autocorrect="off"` beside `spellcheck` and `autocapitalize` for every
  kind but `Text`, so Safari stops autocorrecting a value and offering words over its keyboard, as Photon already did.
