- **2026-12-12 · A page's document carries only what that page has**: a Bug under #2194
  ([#2283](https://github.com/eQuantic/equantic-ui/issues/2283)). For the same page the document was four to seven
  times Blazor Server's, and a document is never compressed. The shell's frame, the theme's faces and its stylesheet
  are now one file per theme mode, and a theme the runtime does not carry is a script, both linked from
  `/_equantic/shell/<hash>` and cached `immutable`; Photon's theme and the invariant culture's format, which the runtime
  holds, are not sent; the template's comments stay in the template; the nonce is written only under a policy; and a
  pressable's reset of the browser's button is the class `eq-press` rather than seven atomic classes. Measured on the
  benchmark's app: `/form` from 56,721 to 25,279 bytes, `/` from 138,492 to 99,650, `/grid` from 1,609,146 to
  1,427,492, whose rest is the markup's atomic classes. Every route of the dashboard has its document's size
  recorded, and `DocumentBudgetTests` fails when one grows past it. Proposed and archived through OpenSpec
  (`openspec/specs/served-document`).
