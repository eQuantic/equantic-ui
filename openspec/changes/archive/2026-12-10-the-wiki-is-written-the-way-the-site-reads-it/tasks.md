# Tasks

## 1. The agreement

- [x] 1.1 "Documentation and the ledger" in `CLAUDE.md` and `AGENTS.md`, the same text: the version mark, the Changelog entry, the sidebar's journey and a guide page that says what the current release does, citing the cases found between wiki `15884f4` and `bc2ac38`
- [x] 1.2 Version Management names the release's Changelog entry beside Upgrading
- [x] 1.3 The pull request template's documentation item and `openspec/config.yaml` name the mark
- [x] 1.4 Every claim the rules make measured against what it names: the evidence on the wiki's master (`300d594`, `97d4a54`, the release branches of .76 and .80, the Changelog's newest entry), the site's guards on `eQuantic/equantic-ui-web`'s main (`DocsSnippetTests`, `ChangelogPageTests`, the "More" section of `FileDocumentationSource`) and the release the site is built from (`global.json`)
- [x] 1.5 `WorkflowSectionTests`, `LedgerTests` and `DocsIndexTests` pass

## 2. The record

- [x] 2.1 One entry under `docs/ledger/`, citing #2181
- [x] 2.2 Archive the change with `openspec archive the-wiki-is-written-the-way-the-site-reads-it --yes`
