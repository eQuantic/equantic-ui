- **2026-12-10 · The working agreement says how a wiki page is written for the documentation site**: a Task under
  #160 ([#2181](https://github.com/eQuantic/equantic-ui/issues/2181)). The site at ui.equantic.tech reads the wiki's
  version marks, its Changelog and its sidebar, and the agreement named none of them, so the sessions that write the
  wiki at each release kept the shape they knew: Components' "A style of your own for lists, cards and tables" reached
  the wiki with no mark and failed the site's snippet guard on a site built from 0.2.0-preview.75, it and the sections
  for the inputs (.73) and the navigation (.74) opened with an italic summary where the mark belongs, Uploads' "Drawing
  your own" was rewritten in place for .78's `UploadRefusal` with no mark, and the releases from .76 to .80 wrote
  Upgrading alone while the Changelog stopped at .75, because Version Management names Upgrading and no Changelog.
  "Documentation and the ledger", in `CLAUDE.md` and `AGENTS.md` alike, now says that what a release brings carries the
  mark of the release it ships in, which no italic summary replaces, and a later change is a marked subsection that
  leaves the older text as it was, that a tagged release adds its entry to the English Changelog with the summary of
  its annotated tag, that the sidebar keeps the reader's journey, and that a guide page says what the current release
  does. Version Management, the pull request template and `openspec/config.yaml` follow. Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
