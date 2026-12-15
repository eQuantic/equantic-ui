- **2026-12-15 · Two wiki branches that each add an Upgrading entry under one release merge without a conflict**:
  the wiki's `.gitattributes` marks every copy of Upgrading `merge=union`, and the merge queue's checkout merges in
  git's `diff3` style, which keeps each entry whole where the default style shares the blank line two entries end
  with. Replayed over the wiki's history, 164 merges had conflicted on those pages, 96 of them within one release,
  and there the union wrote what the person wrote 76 times. Every other union result is named by the new
  `WikiUpgradingPagesTests`, a heading or an opening line kept twice, or is text the person wrote while resolving.
  The wiki branches of #2347 and #2405, which conflicted, merge with both entries whole. An entry written under a
  release that ships without its pull request still stands in that release's section, union or not, which is its
  own issue. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`),
  [#2401](https://github.com/eQuantic/equantic-ui/issues/2401).
