- **2026-12-21 · `public-api.sh update` builds the projects a change touched, once a round**: it rebuilt all 45 projects
  that declare an API, twice a round, and `-t:Rebuild` rebuilds a project's references too, so a change to one project
  cost at least 836 project builds with the host's build lock held all along. It now reads the projects whose files the
  change touched, or that link one it touched, in one build of a solution filter that gives RS0016 and RS0017 together,
  as warnings, so a project whose surface moved no longer hides the ones that reference it. A run that stops marks its
  projects as changed, so their next build still fails. A file every project imports widens it to every project, and so
  does `--all`. Closes [#2615](https://github.com/eQuantic/equantic-ui/issues/2615).
