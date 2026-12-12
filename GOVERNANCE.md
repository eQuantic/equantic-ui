# Governance

eQuantic.UI is maintained by one person: Edgar Mesquita
([@edgarmesquita](https://github.com/edgarmesquita)). This page says how decisions
are made today, so nobody has to guess. It will change as the project grows, and
changes land here first.

## Roles

- **Maintainer.** Edgar. Final say on scope, architecture, releases and what
  merges. Publishes the NuGet packages and cuts releases.
- **Contributors.** Anyone who opens an issue or a pull request. No formal
  membership, no committee. Sustained, high-quality contribution is how someone
  earns more responsibility; there is no application form. An issue is taken by
  assigning it to yourself, and one labelled `good first issue` is kept for
  someone's first contribution. [CONTRIBUTING.md](CONTRIBUTING.md) says how to
  work, and the [Code of Conduct](CODE_OF_CONDUCT.md) how to behave.
- **Sponsors.** People and companies who fund the work through
  [GitHub Sponsors](https://github.com/sponsors/edgarmesquita). Sponsorship buys
  time and priority in triage. It does not buy features, votes or a roadmap seat.

## How decisions are made

- **In the open.** Design discussion happens in issues and
  [discussions](https://github.com/eQuantic/equantic-ui/discussions). A decision
  that is not written down there did not happen.
- **Measured, not remembered.** Claims about size, speed or behaviour ship with
  the measurement that proves them, including where the project loses. The
  benchmark rules were published before the numbers.
- **One change at a time.** Behaviour changes go through an OpenSpec change in
  the same pull request, so the spec on `main` always matches the code.
- **The maintainer merges.** Every pull request is reviewed before merge,
  including the maintainer's own. CI has to be green; a red check blocks merge.

## How the code is written

- Most of the code, tests and documentation are written by AI coding agents
  (Claude Code), working under the maintainer's direction. The maintainer
  decides what is built, reviews what is proposed, and decides what merges.
- The agents follow the repository's own rules, in [CLAUDE.md](CLAUDE.md) and
  [AGENTS.md](AGENTS.md): every change starts from an issue, proves itself with
  tests that fail without it, and goes through the same review and CI as any
  other pull request.
- Reviews are made by automated reviewers (GitHub Copilot, or Claude Code's own
  review when Copilot cannot run), and the maintainer merges.

## Releases

- The project is in preview. Releases are prereleases on NuGet and GitHub,
  cut when the work is ready, not on a fixed calendar.
- Breaking changes are called out in the release notes and the
  [Upgrading](https://github.com/eQuantic/equantic-ui/wiki/Upgrading) page.
- Security fixes land in the next preview. See [SECURITY.md](SECURITY.md).

## Money

- Sponsorship goes to the maintainer as an individual and funds time on the
  1.0 web release and the native track.
- No feature is promised in exchange for sponsorship, at any tier.

## Continuity

- The code is MIT. If the maintainer stops, anyone can fork and continue; that
  is the point of the licence.
- No release key is stored. The release workflows of this repository publish to
  nuget.org through trusted publishing, and the packages belong to the eQuantic
  organisation on nuget.org, which the maintainer controls. Adding a second
  person with release access is an open item, tracked in the open like
  everything else.

## Changing this page

Open an issue or a pull request. The maintainer decides, in the open, with the
reason written down.
