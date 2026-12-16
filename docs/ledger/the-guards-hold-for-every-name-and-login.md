- **2026-12-13 · The working agreement's guards hold for every name, every login and every retry**: a
  Bug under #160 ([#2325](https://github.com/eQuantic/equantic-ui/issues/2325)). The commit guard now
  refuses an assistant's co-authorship line whose name holds an n, which `[^\n]` in a POSIX bracket
  let through; the owner's approvals compare whole logins and pin the head they checked; and
  `new-issue.py` asks for an issue once, so a timed-out request cannot make two. Found by the
  secondary review of eQuantic/equantic-os#25, which ported these guards from here.
