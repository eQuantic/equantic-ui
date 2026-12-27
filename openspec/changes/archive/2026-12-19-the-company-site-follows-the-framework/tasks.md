# Tasks

## 1. The agreement

- [x] 1.1 "Documentation and the ledger" in `CLAUDE.md` and `AGENTS.md`, the same text: what the company site is, where its repository sits, which of its pages describe the framework, the search a pull request makes and what its body says, the false sentence corrected at once, and what waits for the site's bump
- [x] 1.2 Version Management names the site's bump after a release
- [x] 1.3 The pull request template carries the search as a checklist item, and `openspec/config.yaml`'s tasks rule names the site
- [x] 1.4 Every claim the rule makes is measured against what it names, on `eQuantic/equantic-web`'s `origin/main` (`d013e15`):
  - the pages and their keys (`UiPage`, `Menu_UiFrameworks`, `Docs_Install_FrontendLead`, `Tut_PathUiDesc`, `Code_CounterDesc`, `AuthProd_ScreensLead`);
  - the counter on `/code-samples`, built with `new`;
  - the pin in `global.json` and `Directory.Build.props`;
  - `UiCopyTests`;
  - the repository's visibility, private.
- [x] 1.5 `WorkflowSectionTests`, `LedgerTests` and `DocsIndexTests` pass, and `./scripts/check-openspec.sh` validates

## 2. The record

- [x] 2.1 One entry under `docs/ledger/`, citing #2539
- [x] 2.2 Archive the change with `openspec archive the-company-site-follows-the-framework --yes`
