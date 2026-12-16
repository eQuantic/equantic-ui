- **2026-12-16 · A merge queue's run reads the wiki pages of the pull requests queued ahead of it**: `scripts/checkout-wiki.sh`
  read a group's pull requests from the commits between the event's base and head, and when an entry sits behind one
  the queue has not merged, that base is the other's queue commit. The pull request ahead was then in no list, since it
  was outside the range and still open, and #2422's run read the wiki without #2421's pages: five
  `WikiUpgradingPagesTests` failed and the queue dropped a sound pull request. The range now starts at the target
  branch's tip, so it holds every pull request ahead and then the group's own, in the queue's order, and the event's
  base is read by nothing. A case of the self-test fails on the script as it was and on a fix that reads every open
  pull request's branch. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`),
  [#2442](https://github.com/eQuantic/equantic-ui/issues/2442).
