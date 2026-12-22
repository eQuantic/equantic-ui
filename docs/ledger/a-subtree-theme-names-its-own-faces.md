- **2026-12-12 · A section wrapped in its own theme reads in that theme's faces, on the web and on Photon**: a Bug
  under #2069 ([#2300](https://github.com/eQuantic/equantic-ui/issues/2300)). An app that places
  `new Theme(brand, child)` over a section, with a `brand` whose `TextFamily` and `MonoFamily` differ from the app's,
  saw the section's text in the app's faces on the web, and the issue took Photon to draw the section's. The first
  failing test on Photon showed it did not either: it measured and painted every text of the section in the host's
  theme, and an app's `MonoFamily` was measured by a component (a code block's gutter, the editor's caret) in the
  platform's face while the same text was drawn in the app's. The email already honoured the section's faces and
  only gained a test. Now the text, the code and every component built inside the section read in the section's
  faces on the web, on Photon and in an email, nearest theme first; on the web the faces are written on the
  section's own element with no element added, by the server and by the runtime alike, so they survive hydration
  and a component re-rendered alone; a family that ships files is declared by the page that uses it, in the head of
  the served page and in the document by the runtime; a component measures in the face it draws in; and a section
  that names the app's own faces writes nothing. A bridge drawn in a theme of its own
  (`new VisualNodeComponent(node, brand)`) is a themed subtree on the web, as it is on Photon: where its theme's
  faces differ from the page's, its root carries them and its text is set and measured in them, and a bridge with
  no theme of its own is drawn in the page's theme. The merge of a role, a node and a theme takes the faces apart from
  the role (`EffectiveTypeStyle.Resolve`, breaking in preview). A section's role sizes and default colours still
  follow the app's theme, and a component re-rendered alone loses a section's `dir`, which is
  [#2309](https://github.com/eQuantic/equantic-ui/issues/2309). Proposed and archived through OpenSpec
  (`openspec/specs/typography`).
