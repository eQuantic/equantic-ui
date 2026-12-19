- **2026-12-15 · A name read from content takes the name a part's author gave it**: a control with no label of its
  own, and a dialog's title and description parts, are named by the words they hold, and both readers this repository
  checks against read only text there ([#2096](https://github.com/eQuantic/equantic-ui/issues/2096)). A button holding
  a labelled icon was nameless and one holding a named part read the text the part hides, on Photon and in the web
  harness alike, so the parity suites passed over it; Photon alone misread a dialog named by such a part, and let a
  text a reader passes over into a button's name, which the issue took as already right on both targets. Photon's
  `TextWithin` and the harness's `TextOf` now take a labelled `Icon`, `Image`, `Vector` or `Drawing` and a named
  `Semantics` or `Group` by their name and nothing they hold, as a browser takes a child's `aria-label` or an image's `alt`, and
  Photon leaves out what an `ExcludeSemantics` hides. Proposed and archived through OpenSpec
  (`openspec/specs/screen-reader-parity`).
