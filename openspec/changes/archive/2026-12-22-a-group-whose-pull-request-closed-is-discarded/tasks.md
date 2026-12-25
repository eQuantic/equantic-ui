# Tasks

- [x] 1.1 The sweep reads the state of the pull request a group's ref names, and cancels the run of a group whose pull request
      is closed and whose commit is not on main. Verify: a self-test case that fails without the rule and with the rule that
      ignores the group's commit
- [x] 1.2 A lookup of the pull request that fails leaves the run and fails the sweep. Verify: a self-test case
- [x] 1.3 Check against the real thing: a dry run of the sweep over run 51081727850, whose ref still exists, names it as
      discarded
